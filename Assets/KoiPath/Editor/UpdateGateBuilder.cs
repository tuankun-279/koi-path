using KoiPath.Game;
using KoiPath.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static KoiPath.EditorTools.BoardPrefabBuilder;
using static KoiPath.EditorTools.HudBuilder;

namespace KoiPath.EditorTools
{
    /// <summary>
    /// Builds <c>Resources/UpdateGate.prefab</c>: the short launch screen shown while Google Play is asked for a newer
    /// version (owner 2026-12-14). Its own overlay canvas above everything, the pond gradient, the logo mark and
    /// "Checking for updates...". <see cref="UpdateGate.Show"/> loads it at startup, so the scene needs no change.
    /// </summary>
    public static class UpdateGateBuilder
    {
        public const string Folder = "Assets/KoiPath/Resources";
        public const string PrefabPath = Folder + "/" + UpdateGate.ResourcePath + ".prefab";

        [MenuItem("Tools/KoiPath/Build Update Gate")]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Folder);
            var go = new GameObject("UpdateGate", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;   // above the game canvas and its sheets
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight = 0;
            var gate = go.AddComponent<UpdateGate>();
            var root = (RectTransform)go.transform;

            var panel = Stretch(Node("Panel", root));
            gate.Group = panel.gameObject.AddComponent<CanvasGroup>();
            gate.Group.blocksRaycasts = true;
            var bg = Img(Stretch(Node("Background", panel)), null);
            bg.raycastTarget = true;   // taps do not reach the game while the gate is up
            Gradient(bg, UiRole.BackgroundTop, UiRole.BackgroundBottom);

            // centred column: logo 260 px, then the line of text 60 px below it
            var logo = Img(Node("Logo", panel), "Brand/logo_mark");
            logo.preserveAspect = true;
            At(logo.rectTransform, new Vector2(0, 80), new Vector2(260, 260));
            gate.Logo = logo.rectTransform;
            var label = Text(Node("Label", panel), GameText.CheckingUpdates, Fonts.Body, 44, UiRole.TextMuted, TextAlignmentOptions.Center);
            At(label.rectTransform, new Vector2(0, -130), new Vector2(1000, 70));
            label.gameObject.AddComponent<LocText>();

            Save(go, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[KoiPath] Update gate prefab built: " + PrefabPath);
        }
    }
}
