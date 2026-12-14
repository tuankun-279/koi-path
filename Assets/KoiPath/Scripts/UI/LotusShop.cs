using System;
using KoiPath.Core;
using KoiPath.Game;
using TMPro;
using UnityEngine;

namespace KoiPath.UI
{
    /// <summary>
    /// The pack list of the golden lotus shop sheet (owner 2026-12-10, PO review "lotus shop"): one row per pack with
    /// "+N hints", a status line and a buy button priced in golden lotus. A row that cannot be bought is greyed out
    /// and says why (not enough lotus, no room under the hint cap, once a day, daily limit). Filled by <see cref="AppFlow"/>.
    /// </summary>
    public sealed class LotusShop : MonoBehaviour
    {
        [Serializable]
        public struct Row
        {
            public GameObject Root;
            public UnityEngine.UI.Image Icon;
            public TMP_Text Amount;
            public TMP_Text Note;
            public ModalButton Buy;
        }

        public Row[] Rows = new Row[0];
        public Sprite LotusIcon;
        /// <summary>Row icons: a hint pack, and the turntable reset row (2026-12-14).</summary>
        public Sprite HintIcon, ResetIcon;

        /// <summary>
        /// Show the packs of <paramref name="flow"/>; <paramref name="buy"/> runs when a row's button is tapped. When the
        /// golden lotus trade for "Reset turntables" is on (Remote Config turntable_reset_lotus_cost), the row after the
        /// hint packs sells one into the stock and shows how many the player has.
        /// </summary>
        public void Fill(GameFlow flow, Action<HintPack> buy, Action buyReset = null)
        {
            gameObject.SetActive(true);
            var packs = flow.ShopPacks;
            bool resetRow = buyReset != null && TurntableResetRules.Current.LotusOn && packs.Count < Rows.Length;
            for (int i = 0; i < Rows.Length; i++)
            {
                var r = Rows[i];
                if (resetRow && i == packs.Count) { FillReset(flow, r, buyReset); continue; }
                bool show = i < packs.Count;
                r.Root.SetActive(show);
                if (!show) continue;
                if (r.Icon != null && HintIcon != null) r.Icon.sprite = HintIcon;
                var p = packs[i];
                var block = flow.PackState(p);
                r.Amount.text = Loc.F(GameText.Plural(p.Hints, GameText.ShopPackOne, GameText.ShopPack), p.Hints);
                string note = NoteFor(flow, p, block);
                r.Note.gameObject.SetActive(!string.IsNullOrEmpty(note));
                r.Note.text = note ?? "";
                r.Buy.Set(flow.PackPrice(p).ToString(), LotusIcon, () => buy(p));
                r.Buy.SetEnabled(block == PackBlock.None);
            }
        }

        void FillReset(GameFlow flow, Row r, Action buyReset)
        {
            var rules = TurntableResetRules.Current;
            var block = flow.ResetBuyState;
            r.Root.SetActive(true);
            if (r.Icon != null && ResetIcon != null) r.Icon.sprite = ResetIcon;
            r.Amount.text = Loc.T(GameText.ShopReset);
            string note = block == PackBlock.Lotus ? Loc.F(GameText.ShopNeed, rules.LotusCost - flow.Save.Lotus)
                : block == PackBlock.Full ? Loc.T(GameText.ShopResetFull)
                : Loc.F(GameText.ShopResetHave, flow.Save.ResetStock, rules.StockMax);
            r.Note.gameObject.SetActive(true);
            r.Note.text = note;
            r.Buy.Set(rules.LotusCost.ToString(), LotusIcon, buyReset);
            r.Buy.SetEnabled(block == PackBlock.None);
        }

        static string NoteFor(GameFlow flow, HintPack p, PackBlock block)
        {
            switch (block)
            {
                case PackBlock.Lotus: return Loc.F(GameText.ShopNeed, flow.PackPrice(p) - flow.Save.Lotus);
                case PackBlock.Full: return Loc.T(GameText.ShopFull);
                case PackBlock.NoRoom: return Loc.F(GameText.ShopNoRoom, flow.HintRoom);
                case PackBlock.PackDaily: return Loc.T(GameText.ShopPackDaily);
                case PackBlock.DailyCap: return Loc.T(GameText.ShopDailyCap);
                case PackBlock.Off: return null;
                default: return p.PerDay == 1 ? Loc.T(GameText.ShopOncePerDay) : null;
            }
        }
    }
}
