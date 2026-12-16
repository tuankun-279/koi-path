using System;
using System.Collections.Generic;
using KoiPath.Core;
using UnityEngine;
#if ST_REMOTECONFIG && !UNITY_EDITOR
using Firebase;
using Firebase.Extensions;
using Firebase.RemoteConfig;
#endif

namespace KoiPath.Game
{
    /// <summary>
    /// Firebase Remote Config: the six interstitial keys (published as version 1) the hint keys (owner 2026-12-08) and the golden lotus shop keys (owner 2026-12-10). The defaults below match the
    /// published values, so ads stay off with no network, no Firebase config, in the editor and before the fetch.
    /// Built only with the Remote Config package (define ST_REMOTECONFIG from the asmdef version define).
    /// </summary>
    public static class RemoteRules
    {
        /// <summary>The current ad rules (defaults until a fetch has been activated).</summary>
        public static readonly AdRules Ads = new AdRules();

        /// <summary>After fetched values were applied.</summary>
        public static event Action Changed;

        static bool _started, _launchClosed;

        /// <summary>The launch fetch is over (applied, failed or not built in): the rules stay as they are for this session.</summary>
        public static bool IsReady { get; private set; }

        /// <summary>Play has started: values that arrive later are used from the next launch, so rules never change mid-game.</summary>
        public static void CloseLaunch() => _launchClosed = true;

        /// <summary>Version codes below this get the forced full-screen update (0 = none). Kept for the next launch's update check.</summary>
        public const string KeyUpdateForceBelow = "update_force_below";

        public static Dictionary<string, object> Defaults()
        {
            var d = new AdRules();
            var h = new HintRules();
            var sh = new HintShopRules();
            var u = new UndoRules();
            var tr = new TurntableResetRules();
            return new Dictionary<string, object>
            {
                { AdRules.KeyEnabled, d.Enabled },
                { AdRules.KeyFirstLevel, d.FirstLevel },
                { AdRules.KeyEveryMin, d.EveryMin },
                { AdRules.KeyEveryMax, d.EveryMax },
                { AdRules.KeyMinGap, d.MinGapSec },
                { AdRules.KeyMaxPerSession, d.MaxPerSession },
                { HintRules.KeyAdPerGame, h.AdPerGame },
                { HintRules.KeyStreakWeek, h.StreakWeek },
                { HintRules.KeyStreakMonth, h.StreakMonth },
                { HintRules.KeyMax, h.Max },
                { HintRules.KeyLotusCost, h.LotusCost },
                { HintRules.KeyWinRow, h.WinRow },
                { UndoRules.KeyFree, u.FreePerGame },
                { UndoRules.KeyAd, u.AdPerGame },
                { TurntableResetRules.KeyFreePerGame, tr.FreePerGame },
                { TurntableResetRules.KeyMaxPerGame, tr.MaxPerGame },
                { TurntableResetRules.KeyStockMax, tr.StockMax },
                { TurntableResetRules.KeyStartStock, tr.StartStock },
                { TurntableResetRules.KeyLotusCost, tr.LotusCost },
                { TurntableResetRules.KeyAdPerGame, tr.AdPerGame },
                { TurntableResetRules.KeyAdDailyMax, tr.AdDailyMax },
                { HintShopRules.KeyOn, 1 },
                { HintShopRules.KeyPacks, HintShopRules.DefaultPacksJson },
                { HintShopRules.KeyBuyDailyMax, sh.BuyDailyMax },
                { HintShopRules.KeyAdDailyMax, sh.AdDailyMax },
                { HintShopRules.KeyBonusOn, 1 },
                { HintShopRules.KeyBonus, sh.Bonus },
                { HintShopRules.KeyBonusDailyMax, sh.BonusDailyMax },
                { HintShopRules.KeyBonusMinPack, sh.BonusMinPack },
                { KeyUpdateForceBelow, 0 },
            };
        }

        [Serializable]
        sealed class PackJson { public string id = ""; public int hints; public int lotus; public int day; }

        [Serializable]
        sealed class PacksJson { public PackJson[] p = new PackJson[0]; }

        /// <summary>
        /// The hint_packs_json value, e.g. [{"id":"hint_3","hints":3,"lotus":20,"day":0}], as packs. Packs with no id or
        /// no hints are dropped; bad JSON or an empty list keeps the defaults.
        /// </summary>
        public static List<HintPack> ParsePacks(string json)
        {
            var list = new List<HintPack>();
            try
            {
                var w = JsonUtility.FromJson<PacksJson>("{\"p\":" + (json ?? "").Trim() + "}");
                if (w != null && w.p != null)
                    foreach (var j in w.p)
                        if (j != null && !string.IsNullOrEmpty(j.id) && j.hints > 0) list.Add(new HintPack(j.id, j.hints, j.lotus, j.day));
            }
            catch (Exception e) { Debug.LogWarning("[RemoteConfig] bad " + HintShopRules.KeyPacks + ": " + e.Message); }
            return list.Count > 0 ? list : HintShopRules.DefaultPacks();
        }

        public static void Init()
        {
            if (_started) return;
            _started = true;
            DebugOverrides.ApplyAdRules(Ads);
#if ST_REMOTECONFIG && !UNITY_EDITOR
            try
            {
                FirebaseCheck.Run().ContinueWithOnMainThread(dep =>
                {
                    if (dep.IsFaulted || dep.Result != DependencyStatus.Available) { IsReady = true; Debug.LogWarning("[RemoteConfig] off: " + (dep.IsFaulted ? dep.Exception?.Message : dep.Result.ToString())); return; }
                    var rc = FirebaseRemoteConfig.DefaultInstance;
                    rc.SetDefaultsAsync(Defaults()).ContinueWithOnMainThread(_ =>
                        // first the values of the last fetch, then new ones if they arrive before play starts
                        rc.ActivateAsync().ContinueWithOnMainThread(cached =>
                        {
                            Apply(rc);
                            rc.FetchAsync().ContinueWithOnMainThread(fetch =>
                            {
                                if (fetch.IsFaulted || fetch.IsCanceled)
                                {
                                    Debug.LogWarning("[RemoteConfig] fetch failed: " + fetch.Exception?.Message);
                                    IsReady = true;
                                    return;
                                }
                                if (_launchClosed) { Debug.Log("[RemoteConfig] fetched after play started: used at the next launch"); return; }
                                rc.ActivateAsync().ContinueWithOnMainThread(activated =>
                                {
                                    Debug.Log("[RemoteConfig] fetch ok, source=" + rc.GetValue(AdRules.KeyEnabled).Source);
                                    Apply(rc);
                                    IsReady = true;
                                });
                            });
                        }));
                });
            }
            catch (Exception e) { IsReady = true; Debug.LogWarning("[RemoteConfig] off: " + e.Message); }
#else
            IsReady = true;
#endif
        }

#if ST_REMOTECONFIG && !UNITY_EDITOR
        static void Apply(FirebaseRemoteConfig rc)
        {
            try
            {
                Ads.Enabled = rc.GetValue(AdRules.KeyEnabled).BooleanValue;
                Ads.FirstLevel = (int)rc.GetValue(AdRules.KeyFirstLevel).LongValue;
                Ads.EveryMin = (int)rc.GetValue(AdRules.KeyEveryMin).LongValue;
                Ads.EveryMax = (int)rc.GetValue(AdRules.KeyEveryMax).LongValue;
                Ads.MinGapSec = rc.GetValue(AdRules.KeyMinGap).DoubleValue;
                Ads.MaxPerSession = (int)rc.GetValue(AdRules.KeyMaxPerSession).LongValue;
                Debug.Log($"[RemoteConfig] ads enabled={Ads.Enabled} first={Ads.FirstLevel} every={Ads.EveryMin}-{Ads.EveryMax} gap={Ads.MinGapSec}s max={Ads.MaxPerSession}");
                DebugOverrides.ApplyAdRules(Ads);
                var hints = new HintRules
                {
                    AdPerGame = (int)rc.GetValue(HintRules.KeyAdPerGame).LongValue,
                    StreakWeek = (int)rc.GetValue(HintRules.KeyStreakWeek).LongValue,
                    StreakMonth = (int)rc.GetValue(HintRules.KeyStreakMonth).LongValue,
                    Max = (int)rc.GetValue(HintRules.KeyMax).LongValue,
                    LotusCost = (int)rc.GetValue(HintRules.KeyLotusCost).LongValue,
                    WinRow = (int)rc.GetValue(HintRules.KeyWinRow).LongValue,
                };
                HintRules.Current.CopyFrom(hints);
                var shop = new HintShopRules
                {
                    On = rc.GetValue(HintShopRules.KeyOn).LongValue != 0,
                    Packs = ParsePacks(rc.GetValue(HintShopRules.KeyPacks).StringValue),
                    BuyDailyMax = (int)rc.GetValue(HintShopRules.KeyBuyDailyMax).LongValue,
                    AdDailyMax = (int)rc.GetValue(HintShopRules.KeyAdDailyMax).LongValue,
                    BonusOn = rc.GetValue(HintShopRules.KeyBonusOn).LongValue != 0,
                    Bonus = (int)rc.GetValue(HintShopRules.KeyBonus).LongValue,
                    BonusDailyMax = (int)rc.GetValue(HintShopRules.KeyBonusDailyMax).LongValue,
                    BonusMinPack = (int)rc.GetValue(HintShopRules.KeyBonusMinPack).LongValue,
                };
                HintShopRules.Current.CopyFrom(shop);
                UndoRules.Current.CopyFrom(new UndoRules
                {
                    FreePerGame = (int)rc.GetValue(UndoRules.KeyFree).LongValue,
                    AdPerGame = (int)rc.GetValue(UndoRules.KeyAd).LongValue,
                });
                AppUpdates.SavedForceBelow = (int)rc.GetValue(KeyUpdateForceBelow).LongValue;
                Debug.Log($"[RemoteConfig] undo free={UndoRules.Current.FreePerGame} ad={UndoRules.Current.AdPerGame}");
                TurntableResetRules.Current.CopyFrom(new TurntableResetRules
                {
                    FreePerGame = (int)rc.GetValue(TurntableResetRules.KeyFreePerGame).LongValue,
                    MaxPerGame = (int)rc.GetValue(TurntableResetRules.KeyMaxPerGame).LongValue,
                    StockMax = (int)rc.GetValue(TurntableResetRules.KeyStockMax).LongValue,
                    StartStock = (int)rc.GetValue(TurntableResetRules.KeyStartStock).LongValue,
                    LotusCost = (int)rc.GetValue(TurntableResetRules.KeyLotusCost).LongValue,
                    AdPerGame = (int)rc.GetValue(TurntableResetRules.KeyAdPerGame).LongValue,
                    AdDailyMax = (int)rc.GetValue(TurntableResetRules.KeyAdDailyMax).LongValue,
                });
                var trc = TurntableResetRules.Current;
                Debug.Log($"[RemoteConfig] turntable reset free={trc.FreePerGame} max={trc.MaxPerGame} stock={trc.StartStock}/{trc.StockMax} lotus={trc.LotusCost} ad={trc.AdPerGame}/{trc.AdDailyMax}");
                Debug.Log($"[RemoteConfig] shop on={shop.On} packs={shop.Packs.Count} buyDay={shop.BuyDailyMax} adDay={shop.AdDailyMax} bonus={shop.BonusOn}/{shop.Bonus}");
                Debug.Log($"[RemoteConfig] hints adPerGame={hints.AdPerGame} week={hints.StreakWeek} month={hints.StreakMonth} max={hints.Max} lotusCost={hints.LotusCost}");
                Changed?.Invoke();
            }
            catch (Exception e) { Debug.LogWarning("[RemoteConfig] bad values: " + e.Message); }
        }
#endif
    }
}
