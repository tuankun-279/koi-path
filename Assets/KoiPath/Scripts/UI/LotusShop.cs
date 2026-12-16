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
        public Sprite HintIcon;

        /// <summary>
        /// Show the packs of <paramref name="flow"/>; <paramref name="buy"/> runs when a row's button is tapped.
        /// </summary>
        public void Fill(GameFlow flow, Action<HintPack> buy)
        {
            gameObject.SetActive(true);
            var packs = flow.ShopPacks;
            for (int i = 0; i < Rows.Length; i++)
            {
                var r = Rows[i];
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
