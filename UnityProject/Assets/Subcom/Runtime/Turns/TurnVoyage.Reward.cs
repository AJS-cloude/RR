using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private int vPack;

        private void VReward()
        {
            VHeader($"{run.Floor}층  ·  전투 승리");
            VPic(vRun.Map, 0, 100, 600, 271, ScaleMode.ScaleAndCrop);
            VPic(vBattle.Victory, 98, 117, 404, 125);
            VPic(vRun.Treasure, 208, 203, 184, 161);
            VT(20, 379, 560, 62, "보상 묶음 하나를 고르세요", 28, VGold);
            vPack = Mathf.Clamp(vPack, 0, run.Packs.Count - 1);
            for (int i = 0; i < run.Packs.Count; i++)
            {
                int idx = i;
                RewardPack pack = run.Packs[i];
                int y = 446 + 124 * i;
                bool selected = i == vPack;
                VP(19, y, 562, 113, VSlate, selected ? VGold : VLine);
                VT(32, y + 7, 86, 48, i == 0 ? "최초" : $"{i}회차", 20, selected ? VGold : VMute);
                VT(27, y + 54, 102, 45, $"{pack.Gold} G", 23, VGold);
                string extra = pack.Coins > 0 ? $"보석 {pack.Coins}  " : "";
                foreach (Product item in pack.Items)
                {
                    extra += VName(item) + "  ";
                }
                VT(141, y + 7, 391, 46, extra.Length > 0 ? extra : "항해 골드", 20, VWhite, TextAnchor.MiddleLeft);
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
                VLink(19, y, 562, 113, "묶음" + i, () => vPack = idx);
            }
            VB(22, 963, 556, 85, $"광고로 새 묶음 추가     {run.Ads[run.AdGroup]}/3", VBeginAd, false, run.CanAd);
            VFoot("선택한 묶음 확정", () =>
            {
                vOption = 0;
                if (Done(run.SelectPack(vPack)))
                {
                    vPack = 0;
                }
            });
        }

        private void VRelicPick()
        {
            VHeader("유물 선택");
            VPic(vRun.Treasure, 208, 152, 184, 166);
            VT(28, 332, 544, 61, "이번 항해에 사용할 유물 한 개를 고르세요.", 22);
            var relics = run.Chosen.Relics;
            vOption = Mathf.Clamp(vOption, 0, relics.Count - 1);
            for (int i = 0; i < relics.Count; i++)
            {
                int idx = i;
                float y = 427 + 165 * i;
                VRelicRow(relics[i], y, i == vOption);
                VLink(21, y, 558, 141, "유물" + idx, () => vOption = idx);
            }
            VB(24, 957, 552, 81, "유물만 포기", () => VTakeRelic(-1), false, true, VMute);
            VFoot(Voyage.RelicNames[relics[vOption]] + " 획득", () => VTakeRelic(vOption));
        }

        private void VTakeRelic(int index)
        {
            Done(run.ChooseRelic(index));
            vOption = 0;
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
                VB(24, 781, 552, 96, "즉시 착용", () => Done(run.Accept(0)), true);
                VB(24, 898, 552, 96, "보관함에 넣기", () => Done(run.Accept(1)));
                if (buy)
                {
                    VB(24, 1041, 552, 83, "구매 취소", () => Done(run.Decline()), false, true, VMute);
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
            VB(23, 970, 554, 82, buy ? "구매 취소" : "획득 포기", () => Done(run.Decline()), false, true, VMute);
            VFoot("교체 확정", () => Done(run.Accept(vArmed)), vArmed >= 0);
        }
    }
}
