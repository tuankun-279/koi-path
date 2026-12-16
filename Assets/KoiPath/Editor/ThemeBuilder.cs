using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using KoiPath.Game;
using UnityEditor;
using UnityEngine;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Builds Art/Themes/Theme_Light.asset from the locked Glass Koi tokens (light only: the owner dropped the dark theme)
    /// (Reference/ui/glass-koi/ui-tokens.css), so the colours live in one place. Rerun after a token change.
    /// </summary>
    public static class ThemeBuilder
    {
        public const string TokensPath = "Reference/ui/glass-koi/ui-tokens.css";

        /// <summary>CSS custom property -> theme role.</summary>
        public static readonly Dictionary<string, UiRole> RoleOf = new Dictionary<string, UiRole>
        {
            { "bg", UiRole.Background }, { "bg-top", UiRole.BackgroundTop }, { "bg-bottom", UiRole.BackgroundBottom },
            { "card", UiRole.Surface }, { "text", UiRole.Text }, { "text-muted", UiRole.TextMuted },
            { "accent", UiRole.Accent }, { "accent-soft", UiRole.AccentSoft }, { "danger", UiRole.Negative }, { "ok", UiRole.Positive },
            { "primary", UiRole.Primary }, { "primary-hi", UiRole.PrimaryHi }, { "on-primary", UiRole.OnPrimary },
            { "primary-sh", UiRole.PrimaryShadow }, { "btn-rim", UiRole.ButtonRim }, { "sheen", UiRole.Sheen },
            { "lilac-a", UiRole.LilacTop }, { "lilac-b", UiRole.LilacBottom }, { "lilac-line", UiRole.LilacLine }, { "on-lilac", UiRole.OnLilac },
            { "heart", UiRole.Heart }, { "heart-hi", UiRole.HeartHi }, { "vial-line", UiRole.PearlLine }, { "vial-bg", UiRole.PearlBack },
            { "group-1", UiRole.Group1 }, { "group-2", UiRole.Group2 }, { "group-3", UiRole.Group3 }, { "group-4", UiRole.Group4 },
            { "group-5", UiRole.Group5 }, { "group-6", UiRole.Group6 }, { "group-7", UiRole.Group7 },
            { "water-top", UiRole.WaterTop }, { "water-bot", UiRole.WaterBottom }, { "tank-line", UiRole.TankLine },
            { "tile-a", UiRole.TileTop }, { "tile-b", UiRole.TileBottom }, { "tile-line", UiRole.TileLine },
            { "rim-a", UiRole.RimTop }, { "rim-b", UiRole.RimBottom }, { "rim-line", UiRole.RimLine }, { "rim-in", UiRole.RimInner },
            { "board-in", UiRole.BoardInner },
            { "glass-a", UiRole.GlassTop }, { "glass-b", UiRole.GlassBottom }, { "glass-line", UiRole.GlassLine }, { "glass-hi", UiRole.GlassHi },
            { "canal-a", UiRole.CanalTop }, { "canal-b", UiRole.CanalBottom }, { "canal-wall", UiRole.CanalWall }, { "stripe", UiRole.Stripe },
            { "shadow", UiRole.Shadow }, { "scrim", UiRole.Overlay }, { "spot", UiRole.Spot },
            { "badge-bg", UiRole.BadgeBack }, { "badge-text", UiRole.BadgeText }, { "fish-shadow", UiRole.FishShadow },
            { "ripple", UiRole.Ripple }, { "ripple-edge", UiRole.RippleEdge }, { "tube", UiRole.Tube },
            { "turn", UiRole.Turn }, { "turn-hi", UiRole.TurnHi }, { "on-turn", UiRole.OnTurn },
        };

        /// <summary>
        /// Owner changes to locked token values, applied on top of the frozen reference file (which stays untouched).
        /// </summary>
        public static readonly Dictionary<string, string> OwnerOverrides = new Dictionary<string, string>
        {
            // 2026-12-06 owner: tone down the light caustics on the pond floor; the locked value was .5
            { "caustic-op", "0.3" },
            // 2026-12-16 owner: the Turntable tool as bright as Undo, in another colour
            { "turn", "#35c9c4" }, { "turn-hi", "#a5f5ea" }, { "on-turn", "#07333d" },
        };

        [MenuItem("Tools/KoiPath/Art/Build Themes")]
        public static void BuildMenu()
        {
            Build();
            Debug.Log("[KoiPath] Themes built from " + TokensPath);
        }

        public static GameTheme Build()
        {
            string css = File.ReadAllText(TokensPath);
            var light = Parse(Block(css, ":root"));
            foreach (var kv in OwnerOverrides) light[kv.Key] = kv.Value;
            Directory.CreateDirectory(ArtPaths.Themes);
            return Write("Theme_Light", light, false);
        }

        static string Block(string css, string selectorStart)
        {
            int i = css.IndexOf(selectorStart, System.StringComparison.Ordinal);
            if (i < 0) throw new IOException("Selector not found in tokens: " + selectorStart);
            int open = css.IndexOf('{', i), close = css.IndexOf('}', open);
            return css.Substring(open + 1, close - open - 1);
        }

        static Dictionary<string, string> Parse(string block)
        {
            var d = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(block, @"--([\w-]+)\s*:\s*([^;]+);"))
                d[m.Groups[1].Value] = m.Groups[2].Value.Trim();
            return d;
        }

        static GameTheme Write(string name, Dictionary<string, string> tokens, bool dark)
        {
            string path = ArtPaths.Themes + "/" + name + ".asset";
            var t = AssetDatabase.LoadAssetAtPath<GameTheme>(path);
            bool isNew = t == null;
            if (isNew) t = ScriptableObject.CreateInstance<GameTheme>();
            t.Dark = dark;
            t.Ui.Clear();
            foreach (var kv in RoleOf)
                if (tokens.TryGetValue(kv.Key, out var v)) t.Ui.Add(new RoleColor(kv.Value, ParseColor(v)));
            t.Ui.Add(new RoleColor(UiRole.OnAccent, Color.white));
            t.Ui.Add(new RoleColor(UiRole.Border, t.Get(UiRole.GlassLine)));
            t.CausticOpacity = Float(tokens, "caustic-op");
            t.PebbleOpacity = Float(tokens, "pebble-op");
            t.RayOpacity = Float(tokens, "ray-op");
            t.BurstOpacity = Float(tokens, "burst-op");
            t.GlowOpacity = Float(tokens, "glow-op");
            t.CameraBackground = t.Get(UiRole.Background);
            if (isNew) AssetDatabase.CreateAsset(t, path);
            EditorUtility.SetDirty(t);
            AssetDatabase.SaveAssets();
            return t;
        }

        static float Float(Dictionary<string, string> tokens, string key) =>
            tokens.TryGetValue(key, out var v) ? float.Parse(v, CultureInfo.InvariantCulture) : 0f;

        /// <summary>"#rrggbb" or "rgba(r,g,b,a)".</summary>
        public static Color ParseColor(string v)
        {
            v = v.Trim();
            if (v.StartsWith("#") && ColorUtility.TryParseHtmlString(v, out var c)) return c;
            var m = Regex.Match(v, @"rgba?\(\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)\s*(?:,\s*([\d.]+)\s*)?\)");
            if (!m.Success) throw new System.FormatException("Not a colour: " + v);
            float F(int i) => float.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
            return new Color(F(1) / 255f, F(2) / 255f, F(3) / 255f, m.Groups[4].Success ? F(4) : 1f);
        }
    }
}
