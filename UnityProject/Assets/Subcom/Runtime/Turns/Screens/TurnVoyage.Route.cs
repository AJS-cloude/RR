using System;
using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly string[] VStops = { "일반 전투", "정예 전투", "특수 전투", "보스", "상점", "휴식", "이벤트" };
        private static readonly string[] VBenefits =
        {
            "전투 골드  ·  무기 획득 기회", "추가 골드  ·  유물 선택", "",
            "구간별 패턴  ·  희귀 이상 유물 선택", "무기와 장비, 유물, 소모품", "도착 시 HP 회복 후 선택", "대가를 치르고 이득 획득  ·  지나쳐도 됨"
        };
        // TreasureKind 순서. 입장하기 전에 무엇을 더 받는지 구별한다.
        private static readonly string[] VTreasures = { "특수 전투", "보물선", "유물 창고", "보석 광맥" };
        private static readonly string[] VTreasureText =
        {
            "장비 1개와 고급 이상 유물 선택", "장비 2개, 고급 이상 유물 선택",
            "희귀 이상 유물 선택, 장비 1개", "보석 2배, 장비와 유물 선택"
        };

        private string VTreasureInfo(TreasureKind treasure) =>
            (TurnBattle.GentleStart(run.Difficulty, run.NextFloor) ? "2웨이브" : "2~3웨이브") + "  ·  " + VTreasureText[(int)treasure];

        private static string VStopName(StopKind stop, TreasureKind treasure) =>
            stop == StopKind.Special ? VTreasures[(int)treasure] : VStops[(int)stop];

        // 지도의 칸 이름. 새 구성의 항해는 보스 칸에 어느 보스인지 적는다.
        private string VNodeName(StopKind stop, int floor, int node) => stop == StopKind.Boss && run.RosterRule > 0 ?
            Voyage.BossName(run.BossAt(floor)) : VStopName(stop, run.TreasureAt(floor, node));

        private string VPendingEffects()
        {
            var parts = new List<string>();
            if (run.NextMoveLoss > 0)
            {
                parts.Add($"첫 턴 이동 -{run.NextMoveLoss}");
            }
            if (run.NextEnemyHp > 0)
            {
                parts.Add($"적 HP +{run.NextEnemyHp}%");
            }
            if (run.ShopDeal > 0)
            {
                parts.Add($"상점 할인 {run.ShopDeal}%");
            }
            return parts.Count == 0 ? "" : "다음    " + string.Join("  ·  ", parts);
        }

        private Texture2D VNode(StopKind stop) => stop switch
        {
            StopKind.Normal => vRun.Nodes[0],
            StopKind.Elite => vRun.Nodes[1],
            StopKind.Boss => vRun.Nodes[5],
            StopKind.Shop => vUi.ShopIcon,
            StopKind.Rest => vRun.Campfire[0],
            StopKind.Special => vRun.Treasure,
            _ => vRun.Icons[4]
        };

        private int VWeaponAt(Vector2 p)
        {
            // 지도의 무기 줄(VWeaponBar 990)과 같은 자리다.
            if (p.y < 990 || p.y >= 1083 || p.x < 18 || p.x >= 582)
            {
                return -1;
            }
            int i = (int)((p.x - 18) / 94);
            return i < run.Weapons.Count ? i : -1;
        }

        // press가 없으면 보여 주기만 한다. usable이 거절한 무기는 흐리게 그리고 누를 수 없다.
        // selected는 순서 바꾸기(vArmed)와 따로 고른 무기다.
        private void VWeaponBar(float y, string label = null, Action<int> press = null, Func<int, bool> usable = null,
            int selected = -1)
        {
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                int left = 18 + i * 94;
                VP(left, y, 89, 93, VSlate, i == selected || (i == vArmed && label != null) ? VGold : VLine);
                if (i >= run.Weapons.Count)
                {
                    VT(left, y, 89, 90, "+", 37, VLine);
                    continue;
                }
                var w = run.Weapons[i];
                VPic(vEquipment.WeaponIcon(w.Code), left + 5, y + 6, 79, 69);
                VT(left + 5, y + 55, 41, 33, "T" + (1 + w.Code / 12), 18, VGold);
                if (usable != null && !usable(i))
                {
                    VC(left + 2, y + 2, 85, 89, new Color(0, .04f, .1f, .66f));
                }
                else if (label != null)
                {
                    VLink(left, y, 89, 93, label + i, () => press(index));
                }
            }
        }

        private void VArrange(int index)
        {
            if (vArmed >= 0 && vArmed != index)
            {
                vMapPreview = false;
                VSwapWeapons(vArmed, index);
            }
            else
            {
                vArmed = vArmed == index ? -1 : index;
            }
        }

        private void ResumeSavedFight()
        {
            Restore();
            Go(battle != null ? Leaf.Main : Leaf.Continue);
        }

        private void VCamp()
        {
            VPic(vRun.Sanctuary, 0, 96, 600, 617, ScaleMode.ScaleAndCrop);
            VHeader($"{VFloorName}  ·  불빛 쉼터");
            VStatus(127);
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 19, 199, 562, 90);
            }
            VPic(vRun.Campfire[RunArtwork.CampfireFrame(vClock)], 163, 295, 274, 258);
            VP(19, 575, 562, 251, VInk, VGold);
            VT(37, 599, 526, 64, $"도착 회복    HP  {run.RestBefore}  →  {run.RestAfter}", 28, VGold);
            VT(39, 673, 522, 119, "한 번 더 쉬거나 장비를 손볼 수 있습니다.\n공격력은 이번 항해 동안 유지됩니다.", 22);
            VB(24, 850, 552, 84, "체력 포션 사용", () => Go(Leaf.Supplies));
            VB(24, 946, 552, 84, "가방", () => VOpenRunes(Leaf.Main, false));
            // 같은 무게의 선택이라 같은 크기로 나란히 둔다.
            VB(24, 1085, 268, 88, "공격력 +10%", () => Done(run.Rest(true), "이번 항해의 공격력이 10% 올랐습니다"));
            VB(308, 1085, 268, 88, "HP 추가 회복  30%", () => Done(run.Rest(false), $"현재 HP {run.Hp} / {run.MaxHp}"));
        }

        private void VResume()
        {
            bool fighting = battle != null;
            VPic(VSky(run.Floor), 0, 100, 600, 1100, ScaleMode.ScaleAndCrop);
            VC(0, 100, 600, 1100, new Color(0, .04f, .1f, .72f));
            VHeader("항해 일지", null, VDiff[run.Difficulty]);
            VPic(vRun.CoverCrest, 187, 158, 226, 216, ScaleMode.ScaleToFit, VGold);
            VP(23, 417, 554, 332, VInk, VMint);
            VT(37, 445, 526, 65, fighting ? "진행 중인 전투를 이어하시겠습니까?" : "항해를 이어하시겠습니까?", 27);
            VT(42, 531, 516, 55, fighting ? $"{run.Floor}층   ·   {battle.Turn}턴    /    남은 이동 {battle.Moves}회" :
                $"{VFloorName}    ·    {VWhere()}", 25, VGold);
            VT(40, 596, 520, 56, $"마지막 전투 완료  {run.CompletedFloor}층    ·    보유 {run.Gold} 골드", 22, VMute);
            bool inFight = fighting || vMapPreview;
            VT(38, 655, 524, 67, inFight ? "전투를 마친 뒤에 항해를 정산할 수 있습니다." :
                "항해를 중단해도 확정한 거래와 보상은 유지됩니다.", 20, VMint);
            VB(24, 760, 552, 84, "이어하기", () => { paused = false; Go(); }, true);
            if (fighting)
            {
                VB(24, 856, 552, 84, "이전 지도 보기", VPrevious);
            }
            else if (vMapPreview)
            {
                VB(24, 856, 552, 84, "진행 중인 전투 복원", () => { Restore(); Go(Leaf.Continue); });
            }
            VB(24, 952, 552, 84, "항해 중단  ·  메인으로", () => { SaveGame(); Go(Leaf.Home); });
            // 되돌릴 수 없는 버튼은 위 버튼과 떨어뜨린다.
            VB(24, 1076, 552, 84, "항해 종료 후 정산", () => Go(Leaf.ConfirmExit), false, !inFight, VRed);
        }

        // 보스 앞 휴식은 층에 넣지 않으므로 직전 층수 대신 이름을 보여 준다.
        private string VFloorName => run.BeforeBoss ? "보스 앞" : $"{run.Floor}층";

        private string VWhere() => run.Phase switch
        {
            VoyagePhase.FirstChoice => "첫 무기 선택",
            VoyagePhase.Reward or VoyagePhase.Relic or VoyagePhase.Claim => "보상과 획득 처리",
            VoyagePhase.Shop or VoyagePhase.Carry => "상점",
            VoyagePhase.Rest => "휴식",
            VoyagePhase.Event => "이벤트",
            _ => "항로 지도"
        };

        private void VSettlement(bool confirm)
        {
            int gold = confirm ? run.Gold : run.SettledGold;
            int converted = confirm ? run.Conversion(false) : run.Converted;
            int amount = confirm ? converted + run.Performance : run.Earned;
            VPic(vRun.Lobby, 0, 0, 600, 481, ScaleMode.ScaleAndCrop);
            StoryTip? tip = VTip();
            // 안내는 보석 표시 아래에 두고 그만큼 그림을 줄인다.
            VPic(confirm ? vRun.Treasure : run.Defeated ? vBattle.Defeat : vBattle.Victory,
                98, tip.HasValue ? 184 : 106, 404, tip.HasValue ? 170 : 234);
            VGemChip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 21, 92, 558, 84);
            }
            VP(21, 365, 558, 583, VSlate, VGold);
            int bonus = confirm ? run.PendingMilestoneGems : run.MilestoneBonus;
            amount += bonus;
            if (!confirm && run.Defeated)
            {
                VDefeatSummary(gold, converted, amount, bonus);
            }
            else
            {
                VT(42, 399, 516, 72, confirm ? "항해를 마치시겠습니까?" : run.Cleared ? "항해 완주  ·  정산 완료" : "항해 정산 완료", 33, VGold);
                VT(38, 494, 524, 50, $"{VDiff[run.Difficulty]}    ·    도달 {run.Reached}층", 25);
                VT(39, 542, 522, 40, VMilestoneLine(bonus), 21, VGold);
                VT(39, 585, 522, 57, $"보유 잔액     {gold:N0}  골드", 24);
                VT(39, 652, 522, 57, $"잔액 전체 환산    {converted}   +   도달 보상    {run.Performance}", 22, VMute);
                VC(53, 740, 495, 2, VLine);
                VPic(vUi.Gem, 127, 772, 64, 78);
                VT(193, 768, 313, 84, $"보석   +{amount:N0}", 37, VMint);
                if (!confirm)
                {
                    VMilestoneRuneLine(866);
                }
                if (confirm)
                {
                    VT(38, 859, 524, 55, "미확정 보상과 항해 전용 물품은 사라집니다.", 21);
                }
            }
            if (confirm)
            {
                VB(24, 979, 552, 84, "계속 항해", () => { paused = false; Go(); });
                VFoot("정산 확정", () => Done(run.Settle(false)));
            }
            else
            {
                if (run.LastLoadout > 0)
                {
                    int cost = run.StartCost(VLastWeapon);
                    string label = cost == 0 ? "같은 무기로 다시 출항" : $"같은 무기로 다시 출항  ·  보석 {cost}";
                    if (run.Coins < cost)
                    {
                        label = $"보석 {cost} 부족  ·  컬렉션에서 고르기";
                    }
                    // 보석은 되돌릴 수 없으므로 쓰는 출항만 한 번 더 묻는다.
                    bool ask = cost > 0 && run.Coins >= cost;
                    VB(24, 979, 552, 84, label, ask ? () => Go(Leaf.ConfirmSail) : VRetry, false, !vReadOnly);
                }
                VFoot("항구로 돌아가기", () => Done(run.Home()));
            }
        }

        private void VDefeatSummary(int gold, int converted, int amount, int bonus)
        {
            VT(42, 382, 516, 60, "패배  ·  일부 정산", 33, VGold);
            VT(38, 450, 524, 42, $"{VDiff[run.Difficulty]}    ·    도달 {run.Reached}층", 25);

            int goal = Mathf.Min(Voyage.FinalFloor, (run.Reached / Voyage.SectionFloors + 1) * Voyage.SectionFloors);
            VT(39, 516, 522, 40, goal > run.Reached ? $"{goal}층까지 {goal - run.Reached}층 남음" : $"{goal}층 도전 중 패배", 26, VMint);
            VC(60, 578, 480, 12, VInk);
            VC(60, 578, 480 * Mathf.Clamp01(run.Reached / (float)Voyage.FinalFloor), 12, VMint);
            for (int i = 0; i < Voyage.MilestoneCount; i++)
            {
                int floor = Voyage.MilestoneFloor(i);
                float x = 60 + 480f * floor / Voyage.FinalFloor;
                VC(x - 3, 573, 6, 22, floor == goal ? VGold : VLine);
                VT(x - 40, 596, 70, 28, $"{floor}층", 21, floor == goal ? VGold : VMute);
            }

            VT(39, 668, 522, 40, $"보유 잔액     {gold:N0}  골드", 24);
            VT(39, 714, 522, 36, $"잔액의 70% 환산    {converted}   +   도달 보상    {run.Performance}", 22, VMute);
            VC(53, 772, 495, 2, VLine);
            VPic(vUi.Gem, 127, 794, 64, 78);
            VT(193, 790, 313, 84, $"보석   +{amount:N0}", 37, VMint);
            VT(39, 892, 522, 40, VMilestoneLine(bonus), 21, VGold);
            VMilestoneRuneLine(628);
        }

        private void VMilestoneRuneLine(float y)
        {
            if (run.MilestoneRunes.Count > 0)
            {
                VT(39, y, 522, 36, "첫 통과 룬  ·  " + string.Join(", ", run.MilestoneRunes.ConvertAll(VRuneName)),
                    19, VMint);
            }
        }

        // 취소를 앞 화면의 재출항 버튼 자리에 두어 연타가 결제로 이어지지 않게 한다.
        private void VConfirmSail()
        {
            int cost = run.StartCost(VLastWeapon);
            VPic(VSky(1), 0, 100, 600, 1100, ScaleMode.ScaleAndCrop);
            VC(0, 100, 600, 1100, new Color(0, .04f, .1f, .72f));
            VHeader("출항 확인", null, VDiff[run.Difficulty]);
            VPic(vRun.GemRelaunch, 187, 158, 226, 216);
            VP(23, 417, 554, 332, VInk, VMint);
            VT(37, 445, 526, 65, $"보석 {cost}개를 쓰고 출항할까요?", 27);
            VT(42, 531, 516, 55, VName(new Product { Kind = ProductKind.Weapon, Code = VLastWeapon }), 25, VGold);
            VT(40, 596, 520, 56, $"보석    {run.Coins:N0}  →  {run.Coins - cost:N0}", 24, VMint);
            VT(38, 655, 524, 67, "출항한 뒤에는 보석을 돌려받을 수 없습니다.", 20, VMute);
            VB(24, 979, 552, 84, "취소", () => Go());
            VFoot($"출항  ·  보석 {cost}", VRetry, run.Phase == VoyagePhase.Result && run.Coins >= cost);
        }

        private string VMilestoneLine(int bonus)
        {
            string got = bonus > 0 ? $"첫 도달 보석 +{bonus}   ·   " : "";
            int next = run.NextMilestone;
            return got + (next < 0 ? "층 첫 도달 보상을 모두 받았습니다" :
                $"다음 목표 {Voyage.MilestoneFloor(next)}층 · 보석 {Voyage.MilestoneGems(next)}");
        }
    }
}
