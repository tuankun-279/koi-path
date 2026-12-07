using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// Bubbles rising in a hero tank (mockup bubbles(host, n) and @keyframes rise). Bubble i is 24 + (i*37 % 40) px,
    /// starts 80 px under the tank at x = 40 + (i*131 % 800), rises 860 px with a sideways drift in 9 + (i*7 % 8) s,
    /// offset by (i*3.1 % 11) s. The images are made by the prefab builder; this only moves and fades them.
    /// </summary>
    public sealed class TankBubbles : MonoBehaviour
    {
        public Image[] Bubbles = new Image[0];
        public float Height = 880;

        public void Tick(float now)
        {
            for (int i = 0; i < Bubbles.Length; i++)
            {
                var b = Bubbles[i];
                float size = 24 + i * 37 % 40;
                float dur = 9 + i * 7 % 8;
                float delay = i * 3.1f % 11f;
                float k = Mathf.Repeat((now + delay) / dur, 1f);
                // translate: (0,0) -> (26,-420) at 50 % -> (-18,-860); opacity 0 -> .9 at 10 % -> 0 (linear)
                Vector2 off = k < 0.5f
                    ? Vector2.Lerp(Vector2.zero, new Vector2(26, -420), k / 0.5f)
                    : Vector2.Lerp(new Vector2(26, -420), new Vector2(-18, -860), (k - 0.5f) / 0.5f);
                float a = k < 0.1f ? 0.9f * k / 0.1f : 0.9f * (1 - (k - 0.1f) / 0.9f);
                float left = 40 + i * 131 % 800;
                float top = Height + 80 - size + off.y;
                b.rectTransform.anchoredPosition = new Vector2(left + off.x, -top);
                var c = b.color;
                c.a = a;
                b.color = c;
            }
        }
    }
}
