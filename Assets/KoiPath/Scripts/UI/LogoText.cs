using KoiPath.Game;
using TMPro;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>The home logo: the second word takes the theme accent (mockup .logo h1 b).</summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LogoText : MonoBehaviour
    {
        public string Head = "Koi";
        public string Accent = "Path";

        void OnEnable()
        {
            Themes.Changed += Apply;
            Apply();
        }

        void OnDisable() => Themes.Changed -= Apply;

        public void Apply()
        {
            var c = Themes.Current != null ? Themes.Current.Get(UiRole.Accent) : Color.white;
            GetComponent<TMP_Text>().text = Head + " <color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + Accent + "</color>";
        }
    }
}
