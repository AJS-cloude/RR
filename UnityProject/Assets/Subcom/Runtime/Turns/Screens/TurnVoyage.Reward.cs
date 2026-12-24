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
            VPic(VSky(run.Floor), 0, 100, 600, 212, ScaleMode.ScaleAndCrop);
            VPic(vBattle.Victory, 98, 104, 404, 112);
            VPic(vRun.Treasure, 225, 176, 150, 96);
            string cleared = run.Stop == StopKind.Boss ?
                StoryBook.Line("boss.win", run.Floor / Voyage.SectionFloors - 1) : "";
            if (cleared.Length > 0)
            {
                VP(30, 272, 540, 40, VInk, VGold);
                VT(40, 272, 520, 40, cleared, 20, VWhite);
            }
            if (vPack >= run.Packs.Count)
            {
                vPack = -1;
            }
            VT(20, 319, 560, 62, vPack < 0 ? "보상 묶음 하나를 눌러 고르세요" : "아래 버튼으로 선택을 확정하세요", 28, VGold);
            for (int i = 0; i < run.Packs.Count; i++)
            {
                int idx = i;
                RewardPack pack = run.Packs[i];
                int y = 386 + 142 * i;
                bool selected = i == vPack;
                VP(19, y, 562, 132, selected ? VLine : VSlate, selected ? VGold : VLine);
                string order = i == 0 ? "최초" : $"{i}회차";
                VT(32, y + 7, 86, 48, selected ? "선택됨" : order, 20, selected ? VGold : VMute);
                VPic(VI("Gold"), 27, y + 80, 30, 30);
                VT(59, y + 72, 76, 45, $"{pack.Gold} G", 22, VGold);
                if (selected)
                {
                    VPic(VI("Complete"), 524, y + 5, 44, 47);
                }
                else
                {
                    VP(527, y + 10, 38, 38, VInk, VMute);
                }
                // 그림의 누르기는 묶음 선택보다 뒤에 등록해 먼저 받는다.
                VLink(19, y, 562, 132, "묶음" + i, () => vPack = idx);
                VPackPictures(i, pack, y);
            }
            VB(22, 963, 556, 85, AdReady ? $"광고로 새 묶음 추가     {run.Ads[run.AdGroup]}/3" : "지금은 볼 수 있는 광고가 없습니다",
                VBeginAd, false, run.CanAd && AdReady);
            VFoot(vPack < 0 ? "보상 묶음을 먼저 고르세요" : "선택한 묶음 확정", ConfirmPack, vPack >= 0);
        }

        // 윗줄은 보석과 물품, 아랫줄은 유물 후보다. 칸 폭을 나눠 겹치지 않게 놓는다.
        private void VPackPictures(int packIndex, RewardPack pack, float y)
        {
            float x = 141;
            if (pack.Coins > 0)
            {
                VPic(vUi.Gem, x, y + 16, 36, 36);
                VT(x + 40, y + 11, 46, 46, pack.Coins.ToString(), 21, VMint, TextAnchor.MiddleLeft);
                x += 92;
            }
            float width = (520 - x) / Mathf.Max(1, pack.Items.Count);
            for (int i = 0; i < pack.Items.Count; i++)
            {
                Product item = pack.Items[i];
                float left = x + width * i;
                VPic(VItemArt(item), left, y + 10, 48, 48);
                // 보물선은 물품이 세 개까지 나와 이름 대신 종류만 적는다. 누르면 정보를 볼 수 있다.
                bool tight = pack.Items.Count > 2;
                VT(left + 50, y + 11, width - 52, 46, tight ? VKindName(item) : VName(item), tight ? 15 : 19, VWhite, TextAnchor.MiddleLeft);
                VLink(left - 2, y + 3, VInfoWidth(VName(item), 19, width), 62, $"아이템{packIndex}_{i}", () => VOpenInfo(item));
            }
            if (pack.Coins == 0 && pack.Items.Count == 0)
            {
                VT(141, y + 11, 371, 46, "항해 골드", 20, VWhite, TextAnchor.MiddleLeft);
            }
            if (pack.Relics.Count == 0)
            {
                VT(141, y + 74, 395, 48, "유물 없음", 18, VMint, TextAnchor.MiddleLeft);
                return;
            }
            float slot = 396f / Mathf.Max(3, pack.Relics.Count);
            for (int i = 0; i < pack.Relics.Count; i++)
            {
                var relic = new Product { Kind = ProductKind.Relic, Code = pack.Relics[i] };
                float left = 141 + slot * i;
                VPic(VItemArt(relic), left, y + 75, 46, 46);
                VT(left + 49, y + 74, slot - 53, 48, Voyage.RelicNames[relic.Code], 17, VMint, TextAnchor.MiddleLeft);
                VLink(left - 2, y + 67, VInfoWidth(Voyage.RelicNames[relic.Code], 17, slot), 62, $"후보{packIndex}_{i}", () => VOpenInfo(relic));
            }
            VT(540, y + 74, 38, 48, "택1", 16, VMute);
        }

        private static string VKindName(Product item) => item.Kind switch
        {
            ProductKind.Equipment => Voyage.SlotNames[item.Gear.Slot],
            ProductKind.Potion => Voyage.PotionNames[item.Code],
            _ => "무기"
        };

        // 정보를 여는 자리는 그림부터 이름이 끝나는 곳까지다. 나머지는 묶음 선택으로 남긴다.
        private float VInfoWidth(string name, int size, float room)
        {
            vCaption.text = name;
            vText.fontSize = size;
            return Mathf.Min(room - 4, 58 + vText.CalcSize(vCaption).x);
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
                    VLink(30, y, 540, 72, "지급" + i, () => VOpenInfo(line.Item));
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
            VB(24, 957, 552, 84, "유물만 포기", () => VTakeRelic(-1), false, true, VMute);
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

        // 무엇을 버리는지 알 수 있게 가진 무기의 그림과 티어·속성·충전을 함께 보인다.
        private void VClaimWeapon(int index, float x, float y)
        {
            VoyageWeapon owned = run.Weapons[index];
            var w = new TurnWeapon(owned.Code, owned.Element, owned.Charge, owned.Tuned);
            bool picked = index == vArmed;
            VP(x, y, 270, 115, picked ? VLine : VSlate, picked ? VGold : VMint);
            VPic(vEquipment.WeaponIcon(w.Code), x + 10, y + 16, 84, 84);
            VPic(VI(VRunes[(int)w.Element]), x + 68, y + 72, 32, 32);
            VT(x + 104, y + 10, 158, 36, w.Name, 21, picked ? VGold : VWhite, TextAnchor.MiddleLeft);
            VT(x + 104, y + 44, 158, 30, $"T{w.Tier} · {VElements[(int)w.Element]}", 19, VMint, TextAnchor.MiddleLeft);
            VT(x + 104, y + 74, 158, 30, w.Required == 0 ? "스킬 없음" : $"{w.ShapeName} · 충전 {w.Charge}/{w.Required}", 18, VMute, TextAnchor.MiddleLeft);
            VLink(x, y, 270, 115, "교체" + index, () => vArmed = index);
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
                    VB(24, 1041, 552, 84, "구매 취소", VDecline, false, true, VMute);
                }
                return;
            }
            bool weapon = item.Kind == ProductKind.Weapon;
            VPic(VItemArt(item), 204, 129, 192, 161);
            VT(25, 292, 550, 55, VName(item), 31, VGold);
            VT(24, 342, 552, 64, VDescription(item), 20, VMute);
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 24, 408, 552, 78);
            }
            else
            {
                VT(26, 412, 548, 62, "교체할 칸을 선택하세요", 24);
            }
            int slots = weapon ? run.Weapons.Count : run.Potions.Length;
            for (int i = 0; i < slots; i++)
            {
                int idx = i;
                int x = 21 + i % 2 * 285;
                int y = 494 + i / 2 * 129;
                if (weapon)
                {
                    VClaimWeapon(i, x, y);
                    continue;
                }
                VB(x, y, 270, 115, $"{i + 1}   {Voyage.PotionNames[run.Potions[i]]} 포션", () => vArmed = idx, i == vArmed, true, VMint, 21);
            }
            VT(19, 892, 562, 65, weapon ? "획득을 포기하면 등록되지 않고 조각도 받지 않습니다." :
                "교체한 포션은 사라집니다.", 20, VRed);
            VB(24, 970, 552, 84, buy ? "구매 취소" : "획득 포기", VDecline, false, true, VMute);
            VFoot(vArmed >= 0 ? "교체 확정" : "교체할 칸을 먼저 고르세요", () => VAccept(vArmed, "획득"), vArmed >= 0);
        }
    }
}
