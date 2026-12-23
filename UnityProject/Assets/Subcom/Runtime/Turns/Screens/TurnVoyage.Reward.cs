using System;
using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // -1은 아직 고르지 않은 상태다. 고르기 전에는 확정할 수 없다.
        private int vPack = -1;
        private int vRelic = -1;
        // 지급 결과는 화면 안내용이며 저장하지 않는다. 지급 자체는 선택할 때마다 저장된다.
        private readonly List<PayoutLine> vPayout = new();

        private sealed class PayoutLine
        {
            public string Text;
            public Texture Icon;
            // 상품이 있으면 그림을 눌러 정보를 본다.
            public Product Item;
        }

        private void VReward()
        {
            VHeader($"{run.Floor}층  ·  전투 승리");
            VPic(vRun.Map, 0, 100, 600, 271, ScaleMode.ScaleAndCrop);
            VPic(vBattle.Victory, 98, 117, 404, 125);
            VPic(vRun.Treasure, 208, 203, 184, 161);
            string cleared = run.Stop == StopKind.Boss ?
                StoryBook.Line("boss.win", run.Floor / Voyage.SectionFloors - 1) : "";
            if (cleared.Length > 0)
            {
                VP(30, 332, 540, 40, VInk, VGold);
                VT(40, 332, 520, 40, cleared, 20, VWhite);
            }
            if (vPack >= run.Packs.Count)
            {
                vPack = -1;
            }
            VT(20, 379, 560, 62, vPack < 0 ? "보상 묶음 하나를 눌러 고르세요" : "아래 버튼으로 선택을 확정하세요", 28, VGold);
            for (int i = 0; i < run.Packs.Count; i++)
            {
                int idx = i;
                RewardPack pack = run.Packs[i];
                int y = 446 + 124 * i;
                bool selected = i == vPack;
                VP(19, y, 562, 113, selected ? VLine : VSlate, selected ? VGold : VLine);
                string order = i == 0 ? "최초" : $"{i}회차";
                VT(32, y + 7, 86, 48, selected ? "선택됨" : order, 20, selected ? VGold : VMute);
                VPic(VI("Gold"), 27, y + 62, 30, 30);
                VT(59, y + 54, 76, 45, $"{pack.Gold} G", 22, VGold);
                if (selected)
                {
                    VPic(VI("Complete"), 524, y + 5, 44, 47);
                }
                else
                {
                    VP(527, y + 10, 38, 38, VInk, VMute);
                }
                // 그림의 누르기는 묶음 선택보다 뒤에 등록해 먼저 받는다.
                VLink(19, y, 562, 113, "묶음" + i, () => vPack = idx);
                VPackPictures(i, pack, y);
            }
            VB(22, 963, 556, 85, $"광고로 새 묶음 추가     {run.Ads[run.AdGroup]}/3", VBeginAd, false, run.CanAd);
            VFoot(vPack < 0 ? "보상 묶음을 먼저 고르세요" : "선택한 묶음 확정", ConfirmPack, vPack >= 0);
        }

        // 윗줄은 보석과 물품, 아랫줄은 유물 후보다. 칸 폭을 나눠 겹치지 않게 놓는다.
        private void VPackPictures(int packIndex, RewardPack pack, float y)
        {
            float x = 141;
            if (pack.Coins > 0)
            {
                VPic(vUi.Gem, x, y + 12, 36, 36);
                VT(x + 40, y + 7, 46, 46, pack.Coins.ToString(), 21, VMint, TextAnchor.MiddleLeft);
                x += 92;
            }
            float width = (520 - x) / Mathf.Max(1, pack.Items.Count);
            for (int i = 0; i < pack.Items.Count; i++)
            {
                Product item = pack.Items[i];
                float left = x + width * i;
                VPic(VItemArt(item), left, y + 6, 48, 48);
                VT(left + 52, y + 7, width - 58, 46, VName(item), 19, VWhite, TextAnchor.MiddleLeft);
                VLink(left - 2, y + 4, 52, 52, $"아이템{packIndex}_{i}", () => VOpenInfo(item));
            }
            if (pack.Coins == 0 && pack.Items.Count == 0)
            {
                VT(141, y + 7, 371, 46, "항해 골드", 20, VWhite, TextAnchor.MiddleLeft);
            }
            if (pack.Relics.Count == 0)
            {
                VT(141, y + 58, 395, 48, "유물 없음", 18, VMint, TextAnchor.MiddleLeft);
                return;
            }
            float slot = 396f / Mathf.Max(3, pack.Relics.Count);
            for (int i = 0; i < pack.Relics.Count; i++)
            {
                var relic = new Product { Kind = ProductKind.Relic, Code = pack.Relics[i] };
                float left = 141 + slot * i;
                VPic(VItemArt(relic), left, y + 60, 46, 46);
                VT(left + 49, y + 59, slot - 53, 48, Voyage.RelicNames[relic.Code], 17, VMint, TextAnchor.MiddleLeft);
                VLink(left - 2, y + 57, 52, 52, $"후보{packIndex}_{i}", () => VOpenInfo(relic));
            }
            VT(540, y + 59, 38, 48, "택1", 16, VMute);
        }

        private void ConfirmPack()
        {
            if (run.Phase != VoyagePhase.Reward || vPack < 0 || vPack >= run.Packs.Count)
            {
                return;
            }
            RewardPack pack = run.Packs[vPack];
            var items = new List<Product>(pack.Items);
            int gold = pack.Gold;
            int coins = pack.Coins;
            if (!run.SelectPack(vPack))
            {
                Done(false);
                return;
            }
            vPayout.Clear();
            VAddPayout($"골드  +{gold}", VI("Gold"));
            if (coins > 0)
            {
                VAddPayout($"보석  +{coins}", vUi.Gem);
            }
            vOption = 0;
            vPack = -1;
            vRelic = -1;
            FinishRewardStep(items);
        }

        // 이번 처리에서 묶음을 빠져나간 물품을 결과에 적고, 남은 선택이 없으면 결과를 보여 준다.
        private void FinishRewardStep(List<Product> before, Product chosen = null, string line = null)
        {
            List<Product> remaining = run.Chosen?.Items;
            foreach (Product item in before)
            {
                if (remaining == null || !remaining.Contains(item))
                {
                    VAddPayout(item == chosen ? line : "획득  ·  " + VName(item), VItemArt(item), item);
                }
            }
            Done(true);
            if (run.Phase is VoyagePhase.Map or VoyagePhase.Result)
            {
                Go(Leaf.Payout);
            }
        }

        private void VAddPayout(string text, Texture icon, Product item = null)
        {
            vPayout.Add(new PayoutLine { Text = text, Icon = icon, Item = item });
        }

        private void VPayoutPage()
        {
            VHeader("지급 결과", null, "완료");
            VPic(vRun.Treasure, 208, 122, 184, 161);
            VT(22, 292, 556, 56, "아래 내용이 지급되었습니다.", 24, VGold);
            for (int i = 0; i < vPayout.Count; i++)
            {
                PayoutLine line = vPayout[i];
                float y = 362 + i * 84;
                // 포기한 줄은 받은 것처럼 보이지 않게 흐리게 그린다.
                bool declined = line.Text.StartsWith("포기", StringComparison.Ordinal) || line.Text == "유물 포기";
                VP(30, y, 540, 72, VSlate, declined ? VLine : VMint);
                VPic(line.Icon, 46, y + 8, 56, 56, ScaleMode.ScaleToFit,
                    declined ? new Color(1, 1, 1, .35f) : null);
                VT(116, y, 440, 72, line.Text, 23, declined ? VMute : VWhite, TextAnchor.MiddleLeft);
                if (line.Item != null)
                {
                    VLink(38, y + 4, 72, 64, "지급" + i, () => VOpenInfo(line.Item));
                }
            }
            VFoot(run.Phase == VoyagePhase.Result ? "확인하고 정산 보기" : "확인하고 항로로", () =>
            {
                vPayout.Clear();
                Go();
            });
        }

        private void VRelicPick()
        {
            VHeader("유물 선택");
            VPic(vRun.Treasure, 208, 152, 184, 166);
            var relics = run.Chosen.Relics;
            if (vRelic >= relics.Count)
            {
                vRelic = -1;
            }
            bool picked = vRelic >= 0;
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 21, 322, 558, 92);
            }
            else
            {
                VT(28, 332, 544, 61, picked ? "선택한 유물을 아래 버튼으로 확정하세요." : "이번 항해에 사용할 유물 한 개를 고르세요.", 22);
            }
            for (int i = 0; i < relics.Count; i++)
            {
                int idx = i;
                float y = 427 + 165 * i;
                VRelicRow(relics[i], y, i == vRelic);
                VLink(21, y, 558, 141, "유물" + idx, () => vRelic = idx);
            }
            VB(24, 957, 552, 81, "유물만 포기", () => VTakeRelic(-1), false, true, VMute);
            VFoot(picked ? Voyage.RelicNames[relics[vRelic]] + " 획득" : "유물을 먼저 고르세요",
                () => VTakeRelic(vRelic), picked);
        }

        private void VTakeRelic(int index)
        {
            if (run.Phase != VoyagePhase.Relic || index >= run.Chosen.Relics.Count)
            {
                return;
            }
            var items = new List<Product>(run.Chosen.Items);
            string line = "유물 포기";
            Product relic = null;
            if (index >= 0)
            {
                relic = new Product { Kind = ProductKind.Relic, Code = run.Chosen.Relics[index] };
                line = "유물  ·  " + VName(relic);
            }
            if (!run.ChooseRelic(index))
            {
                Done(false);
                return;
            }
            VAddPayout(line, relic == null ? VI("Relic") : VItemArt(relic), relic);
            vRelic = -1;
            FinishRewardStep(items);
        }

        private void VAccept(int index, string verb)
        {
            Product item = run.Pending;
            if (item == null)
            {
                return;
            }
            string line = verb + "  ·  " + VName(item);
            if (run.Buying >= 0)
            {
                Done(run.Accept(index), "구매 완료  ·  " + VName(item));
                return;
            }
            var before = new List<Product>(run.Chosen.Items);
            if (!run.Accept(index))
            {
                Done(false);
                return;
            }
            FinishRewardStep(before, item, line);
        }

        private void VDecline()
        {
            Product item = run.Pending;
            if (item == null)
            {
                return;
            }
            if (run.Buying >= 0)
            {
                Done(run.Decline());
                return;
            }
            var before = new List<Product>(run.Chosen.Items);
            if (!run.Decline())
            {
                Done(false);
                return;
            }
            FinishRewardStep(before, item, "포기  ·  " + VName(item));
        }

        private void VClaim()
        {
            Product item = run.Pending;
            bool buy = run.Buying >= 0;
            VHeader(buy ? "구매 확인" : "보상 획득");
            if (item.Kind == ProductKind.Equipment)
            {
                VP(22, 175, 556, 436, VSlate, VGrades[item.Gear.Grade]);
                VOutfitStats(item.Gear, 193);
                VT(29, 635, 542, 109, "항해 중에는 지금만 착용할 수 있습니다.\n이전 장비는 보관함으로 돌아갑니다.", 23, VMute);
                VB(24, 781, 552, 96, "즉시 착용", () => VAccept(0, "착용"), true);
                VB(24, 898, 552, 96, "보관함에 넣기", () => VAccept(1, "보관함"));
                if (buy)
                {
                    VB(24, 1041, 552, 83, "구매 취소", VDecline, false, true, VMute);
                }
                return;
            }
            bool weapon = item.Kind == ProductKind.Weapon;
            VPic(VItemArt(item), 204, 129, 192, 161);
            VT(25, 292, 550, 55, VName(item), 31, VGold);
            VT(30, 354, 540, 49, VDescription(item), 22, VMute);
            VT(26, 412, 548, 62, "교체할 칸을 선택하세요", 24);
            int slots = weapon ? run.Weapons.Count : run.Potions.Length;
            for (int i = 0; i < slots; i++)
            {
                int idx = i;
                int x = 21 + i % 2 * 285;
                int y = 494 + i / 2 * 129;
                string title = weapon ? Gear.Names[run.Weapons[i].Code] : Voyage.PotionNames[run.Potions[i]] + " 포션";
                VB(x, y, 270, 115, $"{i + 1}   {title}", () => vArmed = idx, i == vArmed, true, VMint, 21);
            }
            VT(19, 892, 562, 65, weapon ? "획득을 포기하면 등록되지 않고 조각도 받지 않습니다." :
                "교체한 포션은 사라집니다.", 20, VRed);
            VB(23, 970, 554, 82, buy ? "구매 취소" : "획득 포기", VDecline, false, true, VMute);
            VFoot(vArmed >= 0 ? "교체 확정" : "교체할 칸을 먼저 고르세요", () => VAccept(vArmed, "획득"), vArmed >= 0);
        }
    }
}
