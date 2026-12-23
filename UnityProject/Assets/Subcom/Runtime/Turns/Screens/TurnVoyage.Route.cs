using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly string[] VStops = { "일반 전투", "정예 전투", "특수 전투", "보스", "상점", "휴식", "이벤트" };
        private static readonly string[] VBenefits =
        {
            "전투 골드  ·  무기 획득 기회", "추가 골드  ·  유물 선택", "최종 웨이브에서 장비 1개와 고급 이상 유물 선택",
            "구간별 패턴  ·  희귀 이상 유물 선택", "무기와 장비, 유물, 소모품", "도착 시 HP 회복 후 선택", "위험을 감수하고 골드 획득"
        };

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
            if (p.y < 850 || p.y >= 946 || p.x < 18 || p.x >= 582)
            {
                return -1;
            }
            int i = (int)((p.x - 18) / 94);
            return i < run.Weapons.Count ? i : -1;
        }

        private void VWeaponBar(float y, bool edit)
        {
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                int left = 18 + i * 94;
                VP(left, y, 89, 93, VSlate, i == vArmed && edit ? VGold : VLine);
                if (i >= run.Weapons.Count)
                {
                    VT(left, y, 89, 90, "+", 37, VLine);
                    continue;
                }
                var w = run.Weapons[i];
                VPic(vEquipment.WeaponIcon(w.Code), left + 5, y + 6, 79, 69);
                VPic(VI(VRunes[(int)w.Element]), left + 52, y + 56, 32, 32);
                VT(left + 5, y + 55, 41, 33, "T" + (1 + w.Code / 12), 18, VGold);
                if (edit)
                {
                    VLink(left, y, 89, 93, "정렬" + i, () =>
                    {
                        if (vArmed >= 0 && vArmed != index)
                        {
                            vMapPreview = false;
                            Done(run.Swap(vArmed, index), "무기 순서를 바꿨습니다");
                        }
                        else
                        {
                            vArmed = vArmed == index ? -1 : index;
                        }
                    });
                }
            }
        }

        private void ResumeSavedFight()
        {
            Restore();
            Go(battle != null ? Leaf.Main : Leaf.Continue);
        }

        private void VCamp()
        {
            bool rest = run.Phase == VoyagePhase.Rest;
            VPic(rest ? vRun.Sanctuary : vRun.Map, 0, 96, 600, 617, ScaleMode.ScaleAndCrop);
            VHeader($"{VFloorName}  ·  {(rest ? "불빛 쉼터" : StoryBook.Line("event.title"))}");
            VStatus(127);
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 19, 199, 562, 90);
            }
            VPic(rest ? vRun.Campfire[RunArtwork.CampfireFrame(vClock)] : vRun.Treasure, 163, 295, 274, 258);
            VP(19, 575, 562, 251, VInk, VGold);
            VT(37, 599, 526, 64, rest ? $"도착 회복    HP  {run.RestBefore}  →  {run.RestAfter}" : StoryBook.Line("event.text"), 28, VGold);
            VT(39, 673, 522, 119, rest ? "한 번 더 쉬거나 장비를 손볼 수 있습니다.\n공격력은 이번 항해 동안 유지됩니다." :
                $"건져 올리면 HP {run.EventCost} 소모  ·  골드 50 획득\n지나치면 현재 상태를 유지합니다.", 22);
            if (rest)
            {
                VB(24, 853, 552, 75, "체력 포션 사용", () => Go(Leaf.Supplies));
                VB(24, 954, 552, 88, "공격력 +10%", () => Done(run.Rest(true), "이번 항해의 공격력이 10% 올랐습니다"));
                VFoot("HP 추가 회복  30%", () => Done(run.Rest(false), $"현재 HP {run.Hp} / {run.MaxHp}"));
            }
            else
            {
                VB(24, 949, 552, 86, "지나치기", () => Done(run.EventChoice(false), StoryBook.Line("event.pass")));
                VFoot("상자 건지기", () => Done(run.EventChoice(true), $"HP -{run.EventCost}    골드 +50"), run.Hp > run.EventCost);
            }
        }

        private void VResume()
        {
            bool fighting = battle != null;
            VPic(vRun.Map, 0, 100, 600, 1100, ScaleMode.ScaleAndCrop);
            VC(0, 100, 600, 1100, new Color(0, .04f, .1f, .52f));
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
            VB(24, 775, 552, 76, "이어하기", () => { paused = false; Go(); }, true);
            if (fighting)
            {
                VB(24, 865, 552, 76, "이전 지도 보기", VPrevious);
            }
            else if (vMapPreview)
            {
                VB(24, 865, 552, 76, "진행 중인 전투 복원", () => { Restore(); Go(Leaf.Continue); });
            }
            VB(24, 957, 552, 76, "항해 중단  ·  메인으로", () => { SaveGame(); Go(Leaf.Home); });
            VB(24, 1050, 552, 85, "항해 종료 후 정산", () => Go(Leaf.ConfirmExit), false, !inFight, VRed);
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
            VPic(confirm ? vRun.Treasure : run.Defeated ? vBattle.Defeat : vBattle.Victory, 98, 106, 404, 234);
            VP(21, 365, 558, 583, VSlate, VGold);
            VT(42, 399, 516, 72, confirm ? "항해를 마치시겠습니까?" : run.Defeated ? "패배  ·  일부 정산" : run.Cleared ? "항해 완주  ·  정산 완료" : "항해 정산 완료", 33, VGold);
            VT(38, 494, 524, 50, $"{VDiff[run.Difficulty]}    ·    도달 {run.Reached}층", 25);
            int bonus = confirm ? run.PendingMilestoneGems : run.MilestoneBonus;
            amount += bonus;
            VT(39, 542, 522, 40, VMilestoneLine(bonus), 19, VGold);
            VT(39, 585, 522, 57, $"보유 잔액     {gold:N0}  골드", 24);
            VT(39, 652, 522, 57, $"{(run.Defeated ? "잔액의 70%" : "잔액 전체")} 환산    {converted}   +   도달 보상    {run.Performance}", 22, VMute);
            VC(53, 740, 495, 2, VLine);
            VPic(vUi.Gem, 127, 772, 64, 78);
            VT(193, 768, 313, 84, $"보석   +{amount:N0}", 37, VMint);
            VT(38, 859, 524, 55, confirm ? "미확정 보상과 항해 전용 물품은 사라집니다." : $"영구 보유    {run.Coins:N0} 보석", 21);
            if (confirm)
            {
                VB(23, 979, 554, 78, "계속 항해", () => { paused = false; Go(); });
                VFoot("정산 확정", () => Done(run.Settle(false)));
            }
            else
            {
                if (run.LastLoadout > 0)
                {
                    int cost = run.StartCost(VLastWeapon);
                    string label = cost == 0 ? "같은 조합으로 다시 출항" : $"같은 조합으로 다시 출항  ·  보석 {cost}";
                    if (run.Coins < cost)
                    {
                        label = $"보석 {cost} 부족  ·  컬렉션에서 고르기";
                    }
                    VB(23, 979, 554, 78, label, VRetry, false, !vReadOnly);
                }
                VFoot("항구로 돌아가기", () => Done(run.Home()));
            }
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
