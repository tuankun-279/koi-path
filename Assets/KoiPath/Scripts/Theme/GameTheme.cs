using System.Collections.Generic;
using UnityEngine;

namespace KoiPath.Game
{
    /// <summary>
    /// One look of the game (for example dark or light): UI colours by role plus a camera background and an optional
    /// backdrop picture. Create assets with Assets > Create > KoiPath > Theme and pass one to
    /// <see cref="Themes.Set"/>. A game may add its own fields (for example world or board colours) here.
    /// </summary>
    [CreateAssetMenu(menuName = "KoiPath/Theme", fileName = "Theme")]
    public sealed class GameTheme : ScriptableObject
    {
        public bool Dark = true;

        [Header("UI")]
        public List<RoleColor> Ui = new List<RoleColor>();

        [Header("Glass Koi opacities (ui-tokens.css)")]
        [Range(0f, 1f)] public float CausticOpacity = 0.5f;
        [Range(0f, 1f)] public float PebbleOpacity = 1f;
        [Range(0f, 1f)] public float RayOpacity = 0.55f;
        [Range(0f, 1f)] public float BurstOpacity = 0.75f;
        [Tooltip("School glow under the koi: 0 in light mode, 1 in dark mode.")]
        [Range(0f, 1f)] public float GlowOpacity;

        /// <summary>School colour by group index (0..6).</summary>
        public Color Group(int g) => Get(UiRole.Group1 + (g % 7));

        [Header("World")]
        public Color CameraBackground = Color.black;
        [Tooltip("Full-screen picture behind the game. Empty = plain Background colour.")]
        public Sprite Backdrop;

        /// <summary>The colour of a role; white when the theme does not list the role.</summary>
        public Color Get(UiRole role)
        {
            if (role == UiRole.Transparent) return new Color(1, 1, 1, 0);
            foreach (var r in Ui) if (r.Role == role) return r.Color;
            return Color.white;
        }
    }
}
