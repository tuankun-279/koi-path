using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// Draws many copies of one sprite as a single UI mesh: board tiles, the dotted swim lines, canal chevrons and the
    /// canal body. Positions are in the parent's local space. A "solid" quad samples only the centre of the sprite, so
    /// a round sprite also gives plain rectangles (canal body, thick lines).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class QuadBatch : MaskableGraphic
    {
        public struct Quad
        {
            public Vector2 Center;
            public Vector2 Size;
            /// <summary>Degrees, counter-clockwise (Unity).</summary>
            public float Angle;
            /// <summary>Colour at the quad's local top and bottom edge (a gradient across the quad).</summary>
            public Color32 Top, Bottom;
            public bool Solid;
        }

        [SerializeField] Sprite _sprite;

        public readonly List<Quad> Quads = new List<Quad>();

        public Sprite Sprite
        {
            get => _sprite;
            set { _sprite = value; SetMaterialDirty(); SetVerticesDirty(); }
        }

        public override Texture mainTexture => _sprite != null ? _sprite.texture : s_WhiteTexture;

        public void Clear() => Quads.Clear();

        public void Add(Vector2 center, Vector2 size, float angle, Color top, Color bottom, bool solid = false) =>
            Quads.Add(new Quad { Center = center, Size = size, Angle = angle, Top = top, Bottom = bottom, Solid = solid });

        public void Add(Vector2 center, Vector2 size, float angle, Color c, bool solid = false) => Add(center, size, angle, c, c, solid);

        /// <summary>A plain bar from a to b, <paramref name="width"/> thick.</summary>
        public void Bar(Vector2 a, Vector2 b, float width, Color c)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            Add((a + b) * 0.5f, new Vector2(len, width), Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, c, c, true);
        }

        /// <summary>Call after changing <see cref="Quads"/>.</summary>
        public void Rebuild() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector4 uv = _sprite != null ? DataUtility.GetOuterUV(_sprite) : new Vector4(0, 0, 1, 1);
            Vector2 mid = new Vector2((uv.x + uv.z) * 0.5f, (uv.y + uv.w) * 0.5f);
            Color tint = color;
            var v = UIVertex.simpleVert;
            for (int i = 0; i < Quads.Count; i++)
            {
                var q = Quads[i];
                float r = q.Angle * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
                float hx = q.Size.x * 0.5f, hy = q.Size.y * 0.5f;
                Color top = q.Top * tint, bottom = q.Bottom * tint;
                int start = vh.currentVertCount;
                for (int k = 0; k < 4; k++)
                {
                    float lx = k == 0 || k == 1 ? -hx : hx;
                    float ly = k == 0 || k == 3 ? -hy : hy;
                    v.position = new Vector3(q.Center.x + lx * cs - ly * sn, q.Center.y + lx * sn + ly * cs);
                    v.color = ly > 0 ? top : bottom;
                    v.uv0 = q.Solid ? mid : new Vector2(lx < 0 ? uv.x : uv.z, ly < 0 ? uv.y : uv.w);
                    vh.AddVert(v);
                }
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start + 2, start + 3, start);
            }
        }
    }
}
