using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Sets the app icon from the locked logo D "Two Schools" (design/ui locked.md L7; owner 2026-12-06
    /// "dùng logo D làm icon"). The PNGs in Art/AppIcon are made from the locked 1024 px master:
    /// <code>
    /// app_icon        square, pond gradient with the board at 78 %  (default and Android legacy icon, store icon)
    /// app_icon_round  the same in a circle, board at 60 %           (Android round icon)
    /// app_icon_bg     pond gradient                                 (adaptive background layer)
    /// app_icon_fg     the board at 46 % of the 108 dp canvas        (adaptive foreground; fits the circle mask)
    /// </code>
    /// Rerun after the icon art changes.
    /// </summary>
    public static class AppIcon
    {
        public const string Folder = ArtPaths.Root + "/AppIcon";

        [MenuItem("Tools/KoiPath/Art/Apply App Icon")]
        public static void Apply()
        {
            var main = Load("app_icon");
            var round = Load("app_icon_round");
            var bg = Load("app_icon_bg");
            var fg = Load("app_icon_fg");
            if (main == null || round == null || bg == null || fg == null)
            {
                Debug.LogError("[AppIcon] Missing icon art in " + Folder);
                return;
            }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { main }, IconKind.Any);

            var android = NamedBuildTarget.Android;
            Set(android, AndroidPlatformIconKind.Legacy, main);
            Set(android, AndroidPlatformIconKind.Round, round);
            var adaptive = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
            foreach (var icon in adaptive) icon.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, adaptive);

            AssetDatabase.SaveAssets();
            Debug.Log("[AppIcon] App icon applied (default, legacy, round, adaptive).");
        }

        static void Set(NamedBuildTarget target, PlatformIconKind kind, Texture2D tex)
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var icon in icons) icon.SetTexture(tex);
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }

        /// <summary>Loads an icon texture after giving it icon import settings (full size, no compression, no mips).</summary>
        static Texture2D Load(string name)
        {
            string path = Folder + "/" + name + ".png";
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                bool dirty = ti.textureType != TextureImporterType.Default || ti.mipmapEnabled
                             || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.maxTextureSize != 1024;
                if (dirty)
                {
                    ti.textureType = TextureImporterType.Default;
                    ti.alphaIsTransparency = true;
                    ti.mipmapEnabled = false;
                    ti.npotScale = TextureImporterNPOTScale.None;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.maxTextureSize = 1024;
                    ti.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
