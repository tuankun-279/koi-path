using System.Collections.Generic;
using System.IO;
using KoiPath.Core;
using KoiPath.Game;
using KoiPath.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KoiPath.Tests
{
    /// <summary>Sound effects (owner 2026-12-09): the Settings switch, the rate limit, event mapping and the clips.</summary>
    public class SfxTests
    {
        sealed class Fake : ISfxOutput
        {
            public readonly List<(SfxId id, float pitch, float delay)> Played = new List<(SfxId, float, float)>();
            public void Play(SfxId id, float pitch, float delay) => Played.Add((id, pitch, delay));
        }

        Fake _out;
        double _now;

        [SetUp]
        public void SetUp()
        {
            Sfx.ResetForTests();
            _out = new Fake();
            _now = 100;
            Sfx.Output = _out;
            Sfx.Clock = () => _now;
        }

        [TearDown]
        public void TearDown() => Sfx.ResetForTests();

        [Test]
        public void SoundOff_IsSilent()
        {
            Sfx.IsOn = () => false;
            Assert.IsFalse(Sfx.Play(SfxId.UiTap));
            Assert.IsEmpty(_out.Played);
        }

        [Test]
        public void SoundSwitch_FollowsTheSave()
        {
            var save = new SaveData { Sound = 0 };
            Sfx.IsOn = () => save.Sound != 0;
            Assert.IsFalse(Sfx.Play(SfxId.FishTap));
            save.Sound = 1;
            Assert.IsTrue(Sfx.Play(SfxId.FishTap));
        }

        [Test]
        public void SameSound_AtMostOncePer50ms_OthersNotLimited()
        {
            Assert.IsTrue(Sfx.Play(SfxId.FishExit));
            _now += 0.02;
            Assert.IsFalse(Sfx.Play(SfxId.FishExit), "too soon");
            Assert.IsTrue(Sfx.Play(SfxId.UiTap), "another sound is not limited");
            _now += 0.04;
            Assert.IsTrue(Sfx.Play(SfxId.FishExit));
            Assert.AreEqual(3, _out.Played.Count);
        }

        [Test]
        public void Pitch_VariesByAtMost3Percent()
        {
            for (int i = 0; i < 50; i++)
            {
                _now += 1;
                Sfx.Play(SfxId.FishTap);
            }
            foreach (var p in _out.Played) Assert.That(p.pitch, Is.InRange(0.97f, 1.03f));
            _now += 1;
            Sfx.Play(SfxId.Combo, 1.2f, false);
            Assert.AreEqual(1.2f, _out.Played[_out.Played.Count - 1].pitch);
        }

        [Test]
        public void NoOutput_DoesNothing()
        {
            Sfx.Output = null;
            Assert.IsFalse(Sfx.Play(SfxId.LevelWin));
        }

        [Test]
        public void Events_MapToSounds()
        {
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.GroupLeaving });
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.Blocked, Lives = 2 });
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.HintShown, Free = true });
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.HintShown, Free = false });
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.Undone });
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.Lost });
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.Won, Win = new WinResult { Mode = KoiPath.Game.PlayMode.Main } });
            _now += 1;
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.Won, Win = new WinResult { Mode = KoiPath.Game.PlayMode.Daily } });
            var ids = _out.Played.ConvertAll(p => p.id);
            CollectionAssert.AreEqual(new[]
            {
                SfxId.FishTap, SfxId.Blocked, SfxId.LifeLost, SfxId.Hint, SfxId.Undo, SfxId.OutOfLives, SfxId.LevelWin, SfxId.Streak,
            }, ids);
        }

        [Test]
        public void LastPearl_NoSeparatePearlSound()
        {
            SfxPlayer.OnEvent(new GameEvent { Kind = GameEventKind.Blocked, Lives = 0 });
            CollectionAssert.AreEqual(new[] { SfxId.Blocked }, _out.Played.ConvertAll(p => p.id));
        }

        [Test]
        public void Combo_RisesPerStep()
        {
            Assert.AreEqual(1f, SfxPlayer.ComboPitch(2));
            Assert.Greater(SfxPlayer.ComboPitch(3), SfxPlayer.ComboPitch(2));
            Assert.Greater(SfxPlayer.ComboPitch(5), SfxPlayer.ComboPitch(4));
            Assert.LessOrEqual(SfxPlayer.ComboPitch(99), 1.6f);
        }

        [Test]
        public void EverySound_HasAClip_InTheSceneToo()
        {
            for (int i = 0; i < Sfx.Count; i++)
            {
                string path = "Assets/KoiPath/Audio/" + Sfx.FileName((SfxId)i) + ".wav";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                Assert.That(clip, Is.Not.Null, path);
                Assert.That(clip.length, Is.InRange(0.05f, 3f), path);
                var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                Assert.IsTrue(imp.forceToMono, path);
                Assert.AreEqual(AudioClipLoadType.DecompressOnLoad, imp.defaultSampleSettings.loadType, path);
            }
            Assert.AreEqual("ui_tap", Sfx.FileName(SfxId.UiTap));
            Assert.AreEqual("out_of_lives", Sfx.FileName(SfxId.OutOfLives));
            string scene = File.ReadAllText("Assets/KoiPath/Scenes/Main.unity");
            StringAssert.Contains("m_Name: Sfx", scene);
        }

        /// <summary>Owner 2026-12-09: the current sound plays when a school rides into a canal (it never did in sfx build 1).</summary>
        [Test]
        public void SchoolRidingACanal_PlaysTheCurrentSound()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(KoiPath.EditorTools.BoardPrefabBuilder.ScenePath);
            var ctrl = Object.FindFirstObjectByType<PlayController>();
            bool found = false;
            for (int n = 3; n < 80 && !found; n++)
            {
                ctrl.Boot(new SaveData { Lvl = n });
                var flow = ctrl.Flow;
                _now = 0;
                flow.StartMain(n, _now);
                ctrl.Step(_now);
                var s = flow.Session;
                var lv = s.Level;
                for (int g = 0; g < lv.Fams.Count && !found; g++)
                {
                    var tr = s.TraceOf(g);
                    if (!tr.Clear || !tr.Cells.Exists(c => lv.Water[c] >= 0) || lv.Water[lv.Fams[g].Cells[0]] >= 0) continue;
                    _out.Played.Clear();
                    _now = 1;
                    flow.TapGroup(g, _now);
                    for (int k = 0; k < 180; k++) { _now += 1.0 / 60; ctrl.Step(_now); }
                    Assert.That(_out.Played.Exists(p => p.id == SfxId.Current), "level " + n + " school " + g);
                    Assert.That(_out.Played.Exists(p => p.id == SfxId.FishExit));
                    found = true;
                }
            }
            Assert.IsTrue(found, "no level with a school that rides a canal");
        }
    
        /// <summary>Owner 2026-12-10: background music (track C), streamed stereo, its own switch, fades out when switched off.</summary>
        [Test]
        public void Music_InTheScene_Streamed_FollowsItsSwitch()
        {
            var imp = (AudioImporter)AssetImporter.GetAtPath(KoiPath.EditorTools.BoardPrefabBuilder.MusicClip);
            Assert.IsNotNull(imp, "bgm.wav is imported");
            Assert.IsFalse(imp.forceToMono);
            Assert.AreEqual(AudioClipLoadType.Streaming, imp.defaultSampleSettings.loadType);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(KoiPath.EditorTools.BoardPrefabBuilder.MusicClip);
            Assert.That(clip.length, Is.InRange(60f, 70f));
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(KoiPath.EditorTools.BoardPrefabBuilder.ScenePath);
            var music = Object.FindFirstObjectByType<MusicPlayer>();
            Assert.IsNotNull(music);
            Assert.AreEqual(clip, music.Clip);
            var ctrl = Object.FindFirstObjectByType<PlayController>();
            Assert.AreEqual(ctrl, music.Game);
            ctrl.Boot(new SaveData());
            var player = new GameObject("MusicTest").AddComponent<MusicPlayer>();
            try
            {
                player.Game = ctrl;
                player.Clip = clip;
                var awake = typeof(MusicPlayer).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (player.GetComponent<AudioSource>() == null) awake.Invoke(player, null);
                for (int k = 0; k < 300; k++) player.Step(k / 60f, 1 / 60f);
                Assert.AreEqual(player.Volume, player.Output, 0.01f, "faded in");
                player.DuckFor(100);
                for (int k = 0; k < 60; k++) player.Step(5 + k / 60f, 1 / 60f);
                Assert.Less(player.Output, player.Volume * 0.5f, "ducked under the win jingle");
                ctrl.Flow.SetMusic(false);
                for (int k = 0; k < 120; k++) player.Step(200 + k / 60f, 1 / 60f);
                Assert.AreEqual(0f, player.Output, 0.001f, "faded out");
            }
            finally { Object.DestroyImmediate(player.gameObject); }
        }
    }
}
