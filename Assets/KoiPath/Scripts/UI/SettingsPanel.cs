using System;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The settings block (reference <c>settings</c>): sound, vibration and motion switches, the adaptive difficulty
    /// meter with its explanation, and where progress is kept.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [Serializable]
        public struct Switch
        {
            public Button Button;
            public Image Track;
            public RectTransform Knob;
            public TMP_Text Label;
        }

        public Switch Sound, Vibration, Motion;
        public TMP_Text LevelTitle, LevelValue, LevelHelp, Saved;
        public RectTransform Meter;

        GameFlow _flow;
        bool _ready;

        public void Fill(GameFlow flow)
        {
            _flow = flow;
            if (!_ready)
            {
                _ready = true;
                Sound.Button.onClick.AddListener(() => { _flow.SetSound(_flow.Save.Sound == 0); Refresh(); });
                Vibration.Button.onClick.AddListener(() => { _flow.SetVibration(_flow.Save.Vib == 0); Refresh(); });
                Motion.Button.onClick.AddListener(() => { _flow.SetMotion(_flow.Save.Motion == 0); Refresh(); });
            }
            Sound.Label.text = Loc.T(GameText.Sound);
            Vibration.Label.text = Loc.T(GameText.Vibration);
            Motion.Label.text = Loc.T(GameText.MotionFx);
            LevelTitle.text = Loc.T(GameText.YourLevel);
            LevelHelp.text = Loc.T(GameText.LevelHelp);
            Saved.text = Loc.T(GameText.SavedHere);
            Refresh();
        }

        void Refresh()
        {
            var s = _flow.Save;
            Set(Sound, s.Sound != 0);
            Set(Vibration, s.Vib != 0);
            Set(Motion, s.Motion != 0);
            int k = _flow.Skill10;
            int tier = Array.IndexOf(KoiPath.Core.Adaptive.TierKeys, _flow.TierKey);
            LevelValue.text = Loc.T(GameText.Tier(tier)) + " · " + k + "/10";
            var track = (RectTransform)Meter.parent;
            Meter.sizeDelta = new Vector2(track.rect.width * k / 10f, Meter.sizeDelta.y);
        }

        static void Set(Switch sw, bool on)
        {
            var th = Themes.Current;
            if (th != null) sw.Track.color = th.Get(on ? UiRole.Accent : UiRole.Tube);
            float w = ((RectTransform)sw.Track.transform).rect.width;
            sw.Knob.anchoredPosition = new Vector2(on ? w - 34 : 34, 0);
        }
    }
}
