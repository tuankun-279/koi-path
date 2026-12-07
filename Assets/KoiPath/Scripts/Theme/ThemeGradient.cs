using KoiPath.Game;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// A two-colour vertical gradient from the theme (for example water-top to water-bot, rim-a to rim-b), applied to
    /// the Graphic's vertices. Use instead of <see cref="ThemeRole"/> on the same Graphic; leave the Graphic white.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public sealed class ThemeGradient : BaseMeshEffect
    {
        public UiRole Top = UiRole.WaterTop;
        public UiRole Bottom = UiRole.WaterBottom;
        [Range(0f, 1f)] public float Alpha = 1f;

        protected override void OnEnable()
        {
            base.OnEnable();
            Themes.Changed += Refresh;
        }

        protected override void OnDisable()
        {
            Themes.Changed -= Refresh;
            base.OnDisable();
        }

        void Refresh()
        {
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Themes.Current == null || vh.currentVertCount == 0) return;
            Color top = Themes.Current.Get(Top), bottom = Themes.Current.Get(Bottom);
            float min = float.MaxValue, max = float.MinValue;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                min = Mathf.Min(min, v.position.y);
                max = Mathf.Max(max, v.position.y);
            }
            float h = Mathf.Max(0.001f, max - min);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                var c = Color.Lerp(bottom, top, (v.position.y - min) / h);
                c.a *= Alpha;
                v.color = (Color)v.color * c;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
