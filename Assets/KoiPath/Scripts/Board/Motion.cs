using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>The Glass Koi easing curves (ui-tokens.css) as CSS cubic-bezier timing functions.</summary>
    public static class Motion
    {
        /// <summary>--ease-out: cubic-bezier(.22,.8,.3,1)</summary>
        public static float EaseOut(float t) => Bezier(0.22f, 0.8f, 0.3f, 1f, t);

        /// <summary>--ease-sine: cubic-bezier(.37,0,.63,1)</summary>
        public static float EaseSine(float t) => Bezier(0.37f, 0f, 0.63f, 1f, t);

        /// <summary>--ease-pop: cubic-bezier(.3,1.4,.5,1), overshoots past 1.</summary>
        public static float EasePop(float t) => Bezier(0.3f, 1.4f, 0.5f, 1f, t);

        /// <summary>CSS "ease-out": cubic-bezier(0,0,.58,1)</summary>
        public static float CssEaseOut(float t) => Bezier(0f, 0f, 0.58f, 1f, t);

        /// <summary>CSS "ease-in-out": cubic-bezier(.42,0,.58,1)</summary>
        public static float CssEaseInOut(float t) => Bezier(0.42f, 0f, 0.58f, 1f, t);

        /// <summary>CSS cubic-bezier(x1,y1,x2,y2) at time t (0..1): solve x(s) = t with Newton steps, return y(s).</summary>
        public static float Bezier(float x1, float y1, float x2, float y2, float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            float s = t;
            for (int i = 0; i < 8; i++)
            {
                float x = Cubic(x1, x2, s) - t;
                if (Mathf.Abs(x) < 1e-5f) break;
                float dx = CubicSlope(x1, x2, s);
                if (Mathf.Abs(dx) < 1e-6f) break;
                s = Mathf.Clamp01(s - x / dx);
            }
            return Cubic(y1, y2, s);
        }

        static float Cubic(float a, float b, float s)
        {
            float u = 1 - s;
            return 3 * u * u * s * a + 3 * u * s * s * b + s * s * s;
        }

        static float CubicSlope(float a, float b, float s)
        {
            float u = 1 - s;
            return 3 * u * u * a + 6 * u * s * (b - a) + 3 * s * s * (1 - b);
        }
    }
}
