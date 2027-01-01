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
                // 글자 없이 굵은 금색 테두리와 밝은 배경으로 고른 묶음을 구별한다.
                if (selected)
                {
                    VP(14, y - 5, 572, 142, VGold, VGold);
                }
                VP(19, y, 562, 132, selected ? VLine : VSlate, selected ? VGold : VLine);
                // 그림의 누르기는 묶음 선택보다 뒤에 등록해 먼저 받는다.
                VLink(19, y, 562, 132, "묶음" + i, () => vPack = idx);
                VPackPictures(i, pack, y);
            }
            VB(22, 963, 556, 85, AdReady ? $"광고로 새 묶음 추가     {run.Ads[run.AdGroup]}/3" : "지금은 볼 수 있는 광고가 없습니다",
                VBeginAd, false, run.CanAd && AdReady);
            VFoot(vPack < 0 ? "보상 묶음을 먼저 고르세요" : "선택한 묶음 확정", ConfirmPack, vPack >= 0);
        }

        // 골드·보석·물품(최대 3)·유물(최대 3)을 한 줄에 놓는다. 열을 고정해 묶음끼리 바로 비교한다.
        // 이름과 효과는 그림을 눌러 보고, 그림 밖은 묶음 선택으로 남긴다.
        private void VPackPictures(int packIndex, RewardPack pack, float y)
        {
            const float cell = 62;
            const float itemLeft = 188;
            const float relicLeft = 384;
            float top = y + 35;
            // 룬은 열이 모자라 그림 위에 한 줄로 보인다.
            if (pack.Runes.Count > 0)
            {
                Product rune = pack.Runes[0];
                float width = rune.RuneOther > 0 ? 66 : 32;
                VItemPic(rune, 30, y + 4, width, 32);
                VT(40 + width, y + 4, 530 - width, 32, "룬  ·  " + VName(rune), 20, VMint, TextAnchor.MiddleLeft);
            }
            VPic(VI("Gold"), 26, top + 16, 30, 30);
            VT(58, top, 50, cell, pack.Gold.ToString(), 21, VGold, TextAnchor.MiddleLeft);
            if (pack.Coins > 0)
            {
                VPic(vUi.Gem, 112, top + 16, 30, 30);
                VT(144, top, 42, cell, pack.Coins.ToString(), 21, VMint, TextAnchor.MiddleLeft);
            }
            for (int i = 0; i < pack.Items.Count; i++)
            {
                Product item = pack.Items[i];
                float left = itemLeft + cell * i;
                VPic(VItemArt(item), left + 5, top + 5, 52, 52);
                VLink(left, top, cell, cell, $"아이템{packIndex}_{i}", () => VOpenInfo(item));
            }
            if (pack.Relics.Count == 0)
            {
                return;
            }
            // 유물은 하나만 받으므로 테두리로 묶어 한 덩어리로 보이게 한다.
            VP(relicLeft - 4, top - 6, cell * pack.Relics.Count + 8, cell + 12, VInk, VMint);
            for (int i = 0; i < pack.Relics.Count; i++)
            {
                var relic = new Product { Kind = ProductKind.Relic, Code = pack.Relics[i] };
                float left = relicLeft + cell * i;
                VPic(VItemArt(relic), left + 5, top + 5, 52, 52);
                VLink(left, top, cell, cell, $"후보{packIndex}_{i}", () => VOpenInfo(relic));
            }
        }

        private void ConfirmPack()
        {
            if (run.Phase != VoyagePhase.Reward || vPack < 0 || vPack >= run.Packs.Count)
            {
                return;
            }
            RewardPack pack = run.Packs[vPack];
            var items = new List<Product>(pack.Items);
            items.AddRange(pack.Runes);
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
                if (line.Item?.Kind == ProductKind.Rune)
                {
                    VItemPic(line.Item, 46, y + 8, 56, 56, declined);
                }
                else
                {
                    VPic(line.Icon, 46, y + 8, 56, 56, ScaleMode.ScaleToFit,
                        declined ? new Color(1, 1, 1, .35f) : null);
                }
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
            // 둘 중 하나인 룬은 고른 뒤에야 이름이 정해진다.
            FinishRewardStep(before, item, verb + "  ·  " + VName(item));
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

        // 무엇을 버리는지 알 수 있게 가진 무기의 그림과 티어·충전을 함께 보인다.
        private void VClaimWeapon(int index, float x, float y)
        {
            VoyageWeapon owned = run.Weapons[index];
            var w = new TurnWeapon(owned.Code, owned.Charge, owned.Tuned);
            bool picked = index == vArmed;
            VP(x, y, 270, 115, picked ? VLine : VSlate, picked ? VGold : VMint);
            VPic(vEquipment.WeaponIcon(w.Code), x + 10, y + 16, 84, 84);
            VT(x + 104, y + 10, 158, 36, w.Name, 21, picked ? VGold : VWhite, TextAnchor.MiddleLeft);
            VT(x + 104, y + 44, 158, 30, VRuneCount(owned.Sockets) == 0 ? $"T{w.Tier}" :
                $"T{w.Tier}  ·  룬 {VRuneCount(owned.Sockets)}개", 19, VMint, TextAnchor.MiddleLeft);
            VT(x + 104, y + 74, 158, 30, w.Required == 0 ? "스킬 없음" : $"{w.ShapeName} · 충전 {w.Charge}/{w.Required}", 18, VMute, TextAnchor.MiddleLeft);
            VLink(x, y, 270, 115, "교체" + index, () => vArmed = index);
        }

        // 보스 룬의 원소 선택과 가방이 가득 찼을 때의 교체.
        private void VClaimRune(Product item)
        {
            VItemPic(item, 204, 129, 192, 161);
            VT(25, 292, 550, 55, VName(item), 31, VGold);
            VT(24, 342, 552, 64, VDescription(item), 20, VMute);
            VB(24, 970, 552, 84, "획득 포기", VDecline, false, true, VMute);
            if (item.RuneOther > 0)
            {
                VT(26, 430, 548, 62, "둘 중 하나를 고르세요", 24);
                VB(24, 520, 552, 96, VRuneName(item.Code), () => VAccept(0, "획득"), false, true, VMint);
                VB(24, 640, 552, 96, VRuneName(item.RuneOther - 1), () => VAccept(1, "획득"), false, true, VMint);
                return;
            }
            bool full = run.Pouch.Count(RunePlace.Bag) >= RunePouch.BagSpare;
            if (full)
            {
                VT(26, 412, 548, 62, $"가방의 룬 칸이 가득 찼습니다({RunePouch.BagSpare}/{RunePouch.BagSpare}).\n버릴 룬을 고르세요", 23);
                for (int i = 0; i < RunePouch.BagSpare; i++)
                {
                    VClaimedRuneCard(i, 21 + i % 2 * 285, 494 + i / 2 * 129);
                }
                VT(19, 892, 562, 65, VDropWarning(), 20, VRed);
                VFoot(vArmed >= 0 ? "교체 확정" : "버릴 룬을 먼저 고르세요", VSwapClaimedRune, vArmed >= 0);
                return;
            }
            VT(26, 412, 548, 62, "가방에 넣습니다", 24);
            VFoot("받기", () => VAccept(0, "획득"));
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
                int worn = run.Equipped[item.Gear.Slot];
                int left = worn < 0 ? 0 : VRuneCount(run.Inventory[worn].Sockets);
                VT(29, 618, 542, 156, "항해 중에는 지금만 착용할 수 있습니다.\n이전 장비는 보관함으로 돌아갑니다." +
                    (left == 0 ? "" : $"\n이전 장비의 룬 {left}개는 그 장비에 남습니다.\n항구에서 다시 착용하면 뺄 수 있어요."), 23, VMute);
                VB(24, 781, 552, 96, "즉시 착용", () => VAccept(0, "착용"), true);
                VB(24, 898, 552, 96, "보관함에 넣기", () => VAccept(1, "보관함"));
                if (buy)
                {
                    VB(24, 1041, 552, 84, "구매 취소", VDecline, false, true, VMute);
                }
                return;
            }
            if (item.Kind == ProductKind.Rune)
            {
                VClaimRune(item);
                return;
            }
            bool weapon = item.Kind == ProductKind.Weapon;
            VItemPic(item, 204, 129, 192, 161);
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
            VT(19, 892, 562, 65, weapon ?
                "획득을 포기하면 등록되지 않습니다.\n교체한 무기의 룬은 가방으로, 넘치면 보관함으로 갑니다." :
                "교체한 포션은 사라집니다.", 20, VRed);
            VB(24, 970, 552, 84, buy ? "구매 취소" : "획득 포기", VDecline, false, true, VMute);
            VFoot(vArmed >= 0 ? "교체 확정" : "교체할 칸을 먼저 고르세요", () => VAccept(vArmed, "획득"), vArmed >= 0);
        }
    }
}
