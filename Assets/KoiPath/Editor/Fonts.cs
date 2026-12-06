using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// The Glass Koi fonts as TextMeshPro SDF assets: Baloo 2 ExtraBold (headings, chips, buttons) and Lexend SemiBold
    /// for the small text the mockup sets in Be Vietnam Pro 600 (Be Vietnam Pro is not on the PC yet; Lexend covers
    /// Vietnamese and has the same open, rounded feel). Both SIL Open Font License 1.1 (Art/Fonts/OFL-*.txt).
    /// Dynamic atlases pre-filled with ASCII and every Vietnamese letter. <c>Tools/KoiPath/Art/Build Fonts</c>.
    /// </summary>
    public static class Fonts
    {
        public const string Folder = ArtPaths.Fonts;

        public static TMP_FontAsset Display => Load("Baloo2-ExtraBold SDF");
        public static TMP_FontAsset Body => Load("Lexend-SemiBold SDF");

        const string Vietnamese = "ăâđêôơưàảãáạằẳẵắặầẩẫấậèẻẽéẹềểễếệìỉĩíịòỏõóọồổỗốộờởỡớợùủũúụừửữứựỳỷỹýỵ";

        static TMP_FontAsset Load(string name) =>
            AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Folder + "/" + name + ".asset") ?? TMP_Settings.defaultFontAsset;

        [MenuItem("Tools/KoiPath/Art/Build Fonts")]
        public static void Build()
        {
            foreach (var n in new[] { "Baloo2-ExtraBold", "Lexend-SemiBold" }) Make(n);
            AssetDatabase.SaveAssets();
        }

        static void Make(string file)
        {
            string path = Folder + "/" + file + " SDF.asset";
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) return;
            var font = AssetDatabase.LoadAssetAtPath<Font>(Folder + "/" + file + ".ttf");
            if (font == null) { Debug.LogWarning("[KoiPath] Missing font " + file + ".ttf"); return; }
            var fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            fa.name = file + " SDF";
            AssetDatabase.CreateAsset(fa, path);
            var tex = fa.atlasTextures[0];
            tex.name = fa.name + " Atlas";
            AssetDatabase.AddObjectToAsset(tex, fa);
            fa.material.name = fa.name + " Material";
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            string chars = "";
            for (char c = (char)32; c < 127; c++) chars += c;
            chars += Vietnamese + Vietnamese.ToUpperInvariant() + "·…–—“”‘’×→↻";
            fa.TryAddCharacters(chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.Log("[KoiPath] " + file + " lacks: " + missing);
            if (TMP_Settings.defaultFontAsset != null)
                fa.fallbackFontAssetTable = new List<TMP_FontAsset> { TMP_Settings.defaultFontAsset };
            EditorUtility.SetDirty(fa);
            AssetDatabase.SaveAssets();
        }
    }
}
