using System;
using KoiPath.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KoiPath.UI
{
    /// <summary>
    /// The settings block (reference <c>settings</c>): sound, music (owner 2026-12-10), vibration and motion switches, the language, and where
    /// progress is kept. The reference also showed the adaptive difficulty meter; the owner removed it on 2026-12-07
    /// (difficulty is logic only and never shown to the player). English was added the same day: the language row
    /// switches between Vietnamese and English and the choice is kept (<see cref="Loc.Set"/>).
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
        /// <summary>Background music (owner 2026-12-10), separate from the sound effects.</summary>
        public Switch Music;
        /// <summary>In-game tips (owner 2026-12-07): tip bubbles and the cards of finished tutorial levels.</summary>
        public Switch Tips;
        public Button LanguageButton;
        public TMP_Text LanguageLabel, LanguageValue, Saved;

        /// <summary>After the player switched the language (the sheet re-opens to show the new texts).</summary>
        public event Action LanguageChanged;

        /// <summary>The languages the row cycles through, each named in its own language.</summary>
        public static readonly string[] Languages = { "vi", Loc.English };
        public static string LanguageName(string code) => code == "vi" ? "Tiếng Việt" : "English";

        GameFlow _flow;
        bool _ready;

        public void Fill(GameFlow flow)
        {
            _flow = flow;
            if (!_ready)
            {
                _ready = true;
                Sound.Button.onClick.AddListener(() => { _flow.SetSound(_flow.Save.Sound == 0); Refresh(); });
                if (Music.Button != null) Music.Button.onClick.AddListener(() => { _flow.SetMusic(_flow.Save.Music == 0); Refresh(); });
                Vibration.Button.onClick.AddListener(() => { _flow.SetVibration(_flow.Save.Vib == 0); Refresh(); });
                Motion.Button.onClick.AddListener(() => { _flow.SetMotion(_flow.Save.Motion == 0); Refresh(); });
                Tips.Button.onClick.AddListener(() => { _flow.SetTips(_flow.Save.TipsOn == 0); Refresh(); });
                LanguageButton.onClick.AddListener(() =>
                {
                    int i = Array.IndexOf(Languages, Loc.Current);
                    Loc.Set(Languages[(i + 1) % Languages.Length]);
                    LanguageChanged?.Invoke();
                });
            }
            Sound.Label.text = Loc.T(GameText.Sound);
            if (Music.Label != null) Music.Label.text = Loc.T(GameText.Music);
            Vibration.Label.text = Loc.T(GameText.Vibration);
            Motion.Label.text = Loc.T(GameText.MotionFx);
            Tips.Label.text = Loc.T(GameText.TipsSetting);
            LanguageLabel.text = Loc.T(GameText.Language);
            LanguageValue.text = LanguageName(Loc.Current);
            Saved.text = Loc.T(GameText.SavedHere);
            Refresh();
        }

        void Refresh()
        {
            var s = _flow.Save;
            Set(Sound, s.Sound != 0);
            if (Music.Track != null) Set(Music, s.Music != 0);
            Set(Vibration, s.Vib != 0);
            Set(Motion, s.Motion != 0);
            Set(Tips, s.TipsOn != 0);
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
