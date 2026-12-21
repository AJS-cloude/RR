using System;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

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

        private void VMap()
        {
            VPic(vRun.Map, 0, 96, 600, 998, ScaleMode.ScaleAndCrop);
            VC(0, 96, 600, 998, new Color(0, .05f, .15f, .26f));
            VHeader($"{VDiff[run.Difficulty]}    {run.Floor}층  ·  항로 선택");
            VStatus(118);
            int next = run.NextFloor;
            int n = run.Routes.Length;
            int selected = Mathf.Clamp(vOption, 0, n - 1);
            string landmark = next > run.Floor + 1 ? $"{next - 1}층까지 거래 유지   ·   다음 항로 {next}층" :
                $"다음 보스   {(next + 9) / 10 * 10}층";
            VT(21, 191, 558, 49, landmark, 23, VGold);
            for (int i = 0; i < n; i++)
            {
                int index = i;
                float center = 300 + (i - (n - 1) / 2f) * 189;
                StopKind stop = run.Routes[i];
                bool active = selected == i;
                Color color = active ? VGold : VMute;
                for (int j = 0; j < 19; j++)
                {
                    float t = j / 19f;
                    VC(Mathf.Lerp(center, 300, t) - 3, 367 + 210 * t, 6, 7, color);
                }
                float cy = active ? 259 + Mathf.Sin(vClock * 3) * 3 : 259;
                if (active)
                {
                    VPic(VI("GuardAura"), center - 99, cy - 37, 198, 198);
                }
                VP(center - 64, cy, 128, 128, VInk, color);
                VPic(VNode(stop), center - 51, cy + 10, 102, 99);
                VP(center - 86, cy + 112, 172, 56, VInk, color);
                VT(center - 79, cy + 112, 158, 56, VStops[(int)stop], 23, color);
                VLink(center - 90, 248, 180, 188, "길" + i, () => vOption = index);
            }
            VP(237, 507, 126, 118, VInk, VMint);
            VPic(vRun.CoverCrest, 250, 515, 100, 90, ScaleMode.ScaleToFit, VMint);
            VP(193, 608, 214, 50, VInk, VMint);
            VT(200, 607, 200, 50, run.Floor > 0 ? $"{run.Floor}층  ·  현재" : "출항 지점", 22, VMint);
            VP(18, 680, 564, 118, VInk, VGold);
            int id = (int)run.Routes[selected];
            VT(38, 685, 524, 50, $"{next}층    {VStops[id]}", 26, VGold);
            VT(35, 735, 530, 52, VBenefits[id], 21, VWhite);
            VC(0, 804, 600, 396, VInk);
            // 진행 중인 전투가 있으면 지도는 살펴보기만 한다. 다시 출발해 전투를 새로 시작할 수 없다.
            VT(18, 804, 564, 42, vMapPreview ? "진행 중인 전투가 있어 지도는 살펴보기만 할 수 있습니다" :
                vArmed >= 0 ? "순서를 바꿀 무기를 누르세요" :
                "무기를 끌어 순서 변경   ·   첫 번째 무기는 규루가 듭니다", 19, VMute);
            VWeaponBar(850, !vMapPreview);
            VB(18, 964, 275, 85, $"유물   {run.Relics.Count}", () => Go(Leaf.Relics));
            VB(306, 964, 275, 85, "소모품", () => Go(Leaf.Supplies));
            if (vMapPreview)
            {
                VFoot("진행 중인 전투로 복귀", ResumeSavedFight);
                return;
            }
            VFoot($"{VStops[id]} 진입", () =>
            {
                vOption = 0;
                Done(run.Enter(selected));
            });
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
            VHeader($"{run.Floor}층  ·  {(rest ? "불빛 쉼터" : "가라앉은 상자")}");
            VStatus(127);
            VPic(rest ? vRun.Campfire[RunArtwork.CampfireFrame(vClock)] : vRun.Treasure, 163, 295, 274, 258);
            VP(19, 575, 562, 251, VInk, VGold);
            VT(37, 599, 526, 64, rest ? $"도착 회복    HP  {run.RestBefore}  →  {run.RestAfter}" : "거센 물살 아래 보물이 보입니다", 28, VGold);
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
                VB(24, 949, 552, 86, "지나치기", () => Done(run.EventChoice(false), "안전하게 물살을 통과했습니다"));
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
                $"{run.Floor}층    ·    {VWhere()}", 25, VGold);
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
            VB(24, 957, 552, 76, "항해 중단  ·  시작 화면으로", () => { SaveGame(); SceneManager.LoadScene("GyuruDeck"); });
            VB(24, 1050, 552, 85, "항해 종료 후 정산", () => Go(Leaf.ConfirmExit), false, !inFight, VRed);
        }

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
                VFoot("항구로 돌아가기", () => Done(run.Home()));
            }
        }
    }
}
