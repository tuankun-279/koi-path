using KoiPath.Game;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>Pebbles and moss keep their own colours; only their opacity follows the theme (--pebble-op).</summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class ThemeDeco : MonoBehaviour
    {
        void OnEnable()
        {
            Themes.Changed += Apply;
            Apply();
        }

        void OnDisable() => Themes.Changed -= Apply;

        void Apply()
        {
            if (Themes.Current == null) return;
            var g = GetComponent<Graphic>();
            var c = g.color;
            c.a = Themes.Current.PebbleOpacity;
            g.color = c;
        }
    }
}
