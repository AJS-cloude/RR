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
        private readonly List<string> vPayout = new();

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
                VT(27, y + 54, 102, 45, $"{pack.Gold} G", 23, VGold);
                string extra = pack.Coins > 0 ? $"보석 {pack.Coins}  " : "";
                foreach (Product item in pack.Items)
                {
                    extra += VName(item) + "  ";
                }
                VT(141, y + 7, 371, 46, extra.Length > 0 ? extra : "항해 골드", 20, VWhite, TextAnchor.MiddleLeft);
                string relic = "";
                foreach (int id in pack.Relics)
                {
                    relic += (relic == "" ? "" : " / ") + Voyage.RelicNames[id];
                }
                VT(141, y + 54, 395, 44, relic == "" ? "유물 없음" : relic + " 중 1개", 18, VMint, TextAnchor.MiddleLeft);
                if (selected)
                {
                    VPic(VI("Complete"), 524, y + 5, 44, 47);
                }
                else
                {
                    VP(527, y + 10, 38, 38, VInk, VMute);
                }
                VLink(19, y, 562, 113, "묶음" + i, () => vPack = idx);
            }
            VB(22, 963, 556, 85, $"광고로 새 묶음 추가     {run.Ads[run.AdGroup]}/3", VBeginAd, false, run.CanAd);
            VFoot(vPack < 0 ? "보상 묶음을 먼저 고르세요" : "선택한 묶음 확정", ConfirmPack, vPack >= 0);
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
            vPayout.Add($"골드  +{gold}");
            if (coins > 0)
            {
                vPayout.Add($"보석  +{coins}");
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
                    vPayout.Add(item == chosen ? line : "획득  ·  " + VName(item));
                }
            }
            Done(true);
            if (run.Phase is VoyagePhase.Map or VoyagePhase.Result)
            {
                Go(Leaf.Payout);
            }
        }

        private void VPayoutPage()
        {
            VHeader("지급 결과", null, "완료");
            VPic(vRun.Treasure, 208, 122, 184, 161);
            VT(22, 292, 556, 56, "아래 내용이 지급되었습니다.", 24, VGold);
            for (int i = 0; i < vPayout.Count; i++)
            {
                float y = 362 + i * 84;
                VP(30, y, 540, 72, VSlate, VMint);
                VPic(VI("Complete"), 46, y + 16, 40, 40);
                VT(98, y, 456, 72, vPayout[i], 23, VWhite, TextAnchor.MiddleLeft);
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
            string line = index < 0 ? "유물 포기" : "유물  ·  " + Voyage.RelicNames[run.Chosen.Relics[index]];
            if (!run.ChooseRelic(index))
            {
                Done(false);
                return;
            }
            vPayout.Add(line);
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
