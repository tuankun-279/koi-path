using System;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// The short launch screen that covers the game while the launch checks run (owner 2026-12-14: "delay a bit when
    /// the game opens so it can check for updates"). It only waits for its condition, pulses the logo and fades out;
    /// what is checked and for how long is <see cref="KoiPath.Game.LaunchChecks"/>.
    /// The layout is the prefab <c>Resources/UpdateGate</c> (built by <c>Tools/KoiPath/Build Update Gate</c>).
    /// </summary>
    public sealed class UpdateGate : MonoBehaviour
    {
        public const string ResourcePath = "UpdateGate";

        /// <summary>Shortest time the screen stays once it has shown, so it does not blink (seconds).</summary>
        public float MinShow = 0.6f;
        public float FadeTime = 0.25f;
        public CanvasGroup Group;
        public RectTransform Logo;

        Func<bool> _done;
        float _start, _fadeFrom = -1;

        /// <summary>Cover the game until <paramref name="done"/> is true. Without the prefab nothing shows.</summary>
        public static void Show(Func<bool> done)
        {
            var prefab = Resources.Load<UpdateGate>(ResourcePath);
            if (prefab == null) { Debug.LogWarning("[Launch] no " + ResourcePath + " prefab in Resources"); return; }
            var gate = Instantiate(prefab);
            gate.name = prefab.name;
            gate._done = done;
        }

        void Start() => _start = Time.unscaledTime;

        void Update()
        {
            float t = Time.unscaledTime - _start;
            if (Logo != null)
            {
                float s = 1f + 0.04f * Mathf.Sin(t * 4f);
                Logo.localScale = new Vector3(s, s, 1f);
            }
            if (_fadeFrom < 0)
            {
                if (t < MinShow || (_done != null && !_done())) return;
                _fadeFrom = Time.unscaledTime;
                if (Group != null) Group.blocksRaycasts = false;
            }
            float k = FadeTime <= 0 ? 1f : (Time.unscaledTime - _fadeFrom) / FadeTime;
            if (Group != null) Group.alpha = 1f - Mathf.Clamp01(k);
            if (k >= 1f) Destroy(gameObject);
        }
    }
}
