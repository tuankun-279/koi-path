using System;
using KoiPath.Game;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// The short launch screen that gives Google Play time to say whether a newer version is out (owner 2026-12-14:
    /// "delay a bit when the game opens so it can check for updates"). It covers the game from the first frame,
    /// starts <see cref="AppUpdates.CheckAtLaunch"/>, and lets the game go on when the check is done, when Play's
    /// full-screen update was cancelled, or after <see cref="MaxWait"/> seconds at most. In the editor and in builds
    /// not installed from Play the check is done at once, so the screen only flashes.
    /// The layout is the prefab <c>Resources/UpdateGate</c> (built by <c>Tools/KoiPath/Build Update Gate</c>); this
    /// script only waits, pulses the logo and fades out.
    /// </summary>
    public sealed class UpdateGate : MonoBehaviour
    {
        public const string ResourcePath = "UpdateGate";

        /// <summary>Longest wait for Play's answer before the game goes on anyway (seconds).</summary>
        public float MaxWait = 3f;
        /// <summary>Shortest time the screen stays once it has shown, so it does not blink (seconds).</summary>
        public float MinShow = 0.6f;
        public float FadeTime = 0.25f;
        public CanvasGroup Group;
        public RectTransform Logo;

        Action _then;
        float _start, _fadeFrom = -1;
        bool _released;

        /// <summary>
        /// Show the gate, run the launch check, then call <paramref name="then"/> (the rest of the startup). Without
        /// the prefab the check still runs behind the game and <paramref name="then"/> is called at once.
        /// </summary>
        public static void Run(Action then)
        {
            var prefab = Resources.Load<UpdateGate>(ResourcePath);
            if (prefab == null)
            {
                AppUpdates.CheckAtLaunch();
                then?.Invoke();
                return;
            }
            var gate = Instantiate(prefab);
            gate.name = prefab.name;
            gate._then = then;
        }

        void Start()
        {
            _start = Time.unscaledTime;
            AppUpdates.CheckAtLaunch();
            // nothing to wait for (editor, sideloaded build): go on without showing the screen at all
            if (AppUpdates.LaunchState == AppUpdates.Launch.Done) { Release(); Destroy(gameObject); }
        }

        void Update()
        {
            // AppServices.Update ticks AppUpdates; the gate only watches its state
            float t = Time.unscaledTime - _start;
            if (Logo != null)
            {
                float s = 1f + 0.04f * Mathf.Sin(t * 4f);
                Logo.localScale = new Vector3(s, s, 1f);
            }
            if (_fadeFrom < 0)
            {
                var state = AppUpdates.LaunchState;
                bool waiting = state == AppUpdates.Launch.Checking || state == AppUpdates.Launch.Updating;
                // Play's own full-screen update is up: no time limit, it ends with an install (restart) or a cancel
                bool timedOut = state == AppUpdates.Launch.Checking && t >= MaxWait;
                if ((!waiting && t >= MinShow) || timedOut)
                {
                    if (timedOut) Debug.Log("[Update] launch check still running after " + MaxWait + " s: the game goes on");
                    Release();
                    _fadeFrom = Time.unscaledTime;
                }
                return;
            }
            float k = FadeTime <= 0 ? 1f : (Time.unscaledTime - _fadeFrom) / FadeTime;
            if (Group != null) Group.alpha = 1f - Mathf.Clamp01(k);
            if (k >= 1f) Destroy(gameObject);
        }

        void Release()
        {
            if (_released) return;
            _released = true;
            if (Group != null) Group.blocksRaycasts = false;
            var then = _then;
            _then = null;
            then?.Invoke();
        }
    }
}
