using System.Collections.Generic;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly string[] FightPotionNames = { "체력", "탄약", "정화", "공격", "방어" };
        private static readonly string[] FightPotionInfo =
        {
            "최대 HP의 30%를 회복합니다.",
            "각 무기의 최대 탄약 중 50%를 장전합니다.",
            "모든 해로운 효과와 타일 봉인을 해제합니다.",
            "이번 턴 공격력이 30% 오릅니다. 중복 사용은 불가합니다.",
            "최대 HP의 20%만큼 방어도를 얻습니다."
        };
        private float FightDialogY => 348 + FightExtraHeight / 2;
        private Rect FightDialogLeft => new(78, FightDialogY + 384, 214, 84);
        private Rect FightDialogRight => new(307, FightDialogY + 384, 214, 84);
        private Rect FightDialogClose => new(130, FightDialogY + 384, 340, 84);
        private Rect FightCalmRect => new(88, FightDialogY + 204, 424, 58);
        private Rect FightSuspendRect => new(88, FightDialogY + 280, 424, 65);
        private Rect FightRateRect(int value) => new(87 + 147 * (value - 1), FightDialogY + 113, 132, 65);
        private Rect FightDetailShapeRect => new(230, FightDialogY + 84, 276, 104);

        private void HandleFightDialog(Vector2 point)
        {
            bool left = FightDialogLeft.Contains(point);
            bool right = FightDialogRight.Contains(point);
            if (FightDialogHover(point).HasValue)
            {
                Chime(Sfx.Tap);
            }
            switch (FightOverlay)
            {
                case FightPopup.Pause:
                    if (left)
                    {
                        paused = false;
                        vTapLock = vClock + VTapGuard;
                    }
                    else if ((right || FightSuspendRect.Contains(point)) && !battle.Finished)
                    {
                        // 정보 창 위에서 일시정지한 경우, 이어하기 직후 시간이 흐르지 않게 닫고 나간다.
                        fightPopup = FightPopup.None;
                        if (!battle.Training)
                        {
                            SuspendFight();
                        }
                        else if (right)
                        {
                            LeaveTraining();
                        }
                        else
                        {
                            FinishTraining();
                        }
                    }
                    else if (FightCalmRect.Contains(point))
                    {
                        fightCalm = !fightCalm;
                        SaveGame();
                    }
                    else
                    {
                        for (int speedChoice = 1; speedChoice <= 3; speedChoice++)
                        {
                            if (FightRateRect(speedChoice).Contains(point))
                            {
                                SetFightSpeed(speedChoice);
                            }
                        }
                    }
                    break;
                case FightPopup.Fever:
                    if (left)
                    {
                        FightStartFever();
                    }
                    else if (right)
                    {
                        FightEndTurn();
                    }
                    break;
                case FightPopup.End:
                    if (left || right)
                    {
                        fightPopup = FightPopup.None;
                        if (right)
                        {
                            FightEndTurn();
                        }
                    }
                    break;
                case FightPopup.Potion:
                    if (left)
                    {
                        fightPopup = FightPopup.None;
                    }
                    else if (right && battle.CanUsePotion(fightDetail))
                    {
                        fightPopup = FightPopup.None;
                        FightUsePotion(fightDetail);
                    }
                    break;
                default:
                    if (FightCloseRect.Contains(point))
                    {
                        fightPopup = FightPopup.None;
                    }
                    break;
            }
        }

        private void DrawFightDialog()
        {
            float y = FightDialogY;
            FightBox(new Rect(0, 0, 600, 1200 + FightExtraHeight), new Color(0.01f, 0.03f, 0.1f, 0.72f));
            if (FightOverlay == FightPopup.Help)
            {
                DrawFightHelp();
                return;
            }
            FightFrame("Panel", new Rect(42, y, 516, 508), 25);
            Rect heading = new(79, y + 25, 442, 65);
            Rect body = new(83, y + 109, 434, 246);
            switch (FightOverlay)
            {
                case FightPopup.Pause:
                    FightText(heading, "일시정지", 31, FightGold);
                    for (int i = 1; i <= 3; i++)
                    {
                        bool available = i < 3 || tripleUnlocked;
                        FightButton(FightRateRect(i), available ? $"×{i}" : "×3 잠금", available, speed == i);
                    }
                    FightButton(FightCalmRect, fightCalm ? "동작 줄이기  켜짐" : "동작 줄이기  꺼짐", true, false);
                    // 전투 중 자발 정산은 없다. 두 버튼 모두 기록을 남기고 항해 일지로 나간다.
                    // 훈련은 남길 기록이 없으므로 건너뛰거나 항구로 나간다.
                    FightButton(FightSuspendRect, battle.Training ? "훈련 건너뛰기" : "기록을 남기고 중단", !battle.Finished, false);
                    FightButton(FightDialogLeft, "계속하기");
                    FightButton(FightDialogRight, battle.Training ? "항구로" : "항해 일지", !battle.Finished, false);
                    break;
                case FightPopup.End:
                    FightText(heading, "턴을 종료할까요?", 29, FightGold);
                    FightText(body, $"남은 이동 {battle.Moves}회   ·   예상 피해 {battle.ExpectedDamage}\n\n사용하지 않은 이동은 사라집니다.", 22, FightCream, true);
                    FightButton(FightDialogLeft, "계속하기", true, false);
                    FightButton(FightDialogRight, "턴 종료");
                    break;
                case FightPopup.Fever:
                    FightText(heading, "FEVER 준비 완료", 30, FightGold);
                    FightIcon("FeverReady", 259, y + 93, 82);
                    bool feverTip = FightTip() == StoryTip.Fever;
                    FightText(new Rect(75, y + 180, 450, 166), FeverPromptText(feverTip), feverTip ? 19 : 21,
                        FightCream, true);
                    FightButton(FightDialogLeft, "FEVER 발동");
                    FightButton(FightDialogRight, "턴 종료", true, false);
                    break;
                case FightPopup.Potion:
                    int potion = battle.Potions[fightDetail];
                    FightText(heading, FightPotionNames[potion] + " 포션", 30, FightGold);
                    FightIcon(VFlasks[potion], 251, y + 90, 98);
                    FightText(new Rect(80, y + 201, 440, 84), FightPotionInfo[potion], 22, FightCream, true);
                    FightText(new Rect(80, y + 296, 440, 50), battle.PotionBlock(fightDetail), 22, FightCoral, true);
                    FightButton(FightDialogLeft, "취소", true, false);
                    FightButton(FightDialogRight, "사용", battle.CanUsePotion(fightDetail));
                    break;
                case FightPopup.Weapon:
                    DrawFightWeaponDetail(heading);
                    DrawFightInfoTimer();
                    FightButton(FightDialogClose, "계속하기");
                    break;
                case FightPopup.Enemy:
                    TurnEnemy enemy = battle.Enemies[fightDetail];
                    string condition = string.IsNullOrEmpty(enemy.Status) ? "상태 이상 없음" : enemy.Status;
                    FightText(heading, $"{enemy.Name}   HP {enemy.Hp}/{enemy.MaxHp}", 26, FightGold);
                    FightText(body, $"{enemy.Intent}  ·  {enemy.Ready}턴\n\n{enemy.Details}\n\n{condition}", 20, FightCream, true);
                    DrawFightInfoTimer();
                    FightButton(FightDialogClose, "계속하기");
                    break;
                case FightPopup.Status:
                    string buff = battle.AttackBoost ? "공격 강화 중" : "공격 강화 없음";
                    FightText(heading, "규루의 전투 상태", 29, FightGold);
                    FightText(body, $"HP {battle.Hp} / {battle.MaxHp}   ·   방어 {battle.Armor}\n대지 약화 {battle.Earth}%   ·   예상 피해 {battle.ExpectedDamage}\n" +
                        $"{buff}  {battle.PlayerStatus}\n\n1개당 물 방어 +{battle.WaterArmor} · 바람 장전 10%\n" +
                        $"대지 약화 5% · 번개 전체 {battle.LightningDamage} · 화염 단일 {battle.FireDamage}", 20, FightCream, true);
                    FightButton(FightDialogClose, "계속하기");
                    break;
            }
        }

        // FEVER 확인창의 본문. 처음 보는 안내가 있으면 규루의 설명을 덧붙인다.
        private string FeverPromptText(bool withTip)
        {
            string prompt = "마지막 이동으로 150 / 150을 채웠습니다.\n지금 발동하거나 다음 턴까지 보관하세요.";
            if (!withTip)
            {
                return prompt;
            }
            return prompt + $"\n{VSpoken("tip.fever", 0)}\n{FillFever(StoryBook.Line("tip.fever", 1))}" +
                $"\n{StoryBook.Line("tip.fever.prompt")}";
        }

        // 정보 창이 하단 표시를 가리므로 본문과 버튼 사이에 FEVER 남은 시간이나 남은 이동을 보인다.
        private void DrawFightInfoTimer()
        {
            Rect line = new(81, FightDialogY + 354, 438, 28);
            if (battle.InFever)
            {
                FightText(line, $"FEVER 남은 시간 {FightSeconds:0.0}초", 20, FightGold);
            }
            else
            {
                FightText(line, $"남은 이동 {battle.Moves}회", 20, FightAqua);
            }
        }

        private void DrawFightWeaponDetail(Rect heading)
        {
            TurnWeapon weapon = battle.Weapons[fightDetail];
            FightText(heading, $"{fightDetail + 1}번  ·  {weapon.Name}  T{weapon.Tier}", 26, FightGold);
            if (weapon.Required > 0)
            {
                FightPicture(fightGear.WeaponIcon(weapon.Code), new Rect(96, FightDialogY + 86, 100, 100));
                DrawFightShape(weapon.Shape, FightDetailShapeRect, 34, Color.white);
            }
            else
            {
                FightPicture(fightGear.WeaponIcon(weapon.Code), new Rect(249, FightDialogY + 82, 102, 102));
            }
            string ammo = weapon.Capacity == 0 ? "탄약 무제한" : $"잔탄 {weapon.Ammo}/{weapon.Capacity} · {battle.AmmoCost(weapon)}발씩";
            string skill = "스킬 없음";
            if (weapon.Required > 0)
            {
                skill = $"{weapon.SkillInfo}\n충전 {weapon.Charge}/{weapon.Required}  ·  모양 하나에 +1\n잔탄이 없어도 스킬이 발동합니다.";
            }
            FightText(new Rect(81, FightDialogY + 191, 438, 163), $"{weapon.AttackInfo} · {ammo}\n{FightRuneText(fightDetail)}\n{skill}", 20, FightCream, true);
        }

        // 전투 무기는 항해 무기와 순서가 같다. 훈련은 항해 무기를 쓰지 않는다.
        private string FightRuneText(int index)
        {
            if (battle.Training || VRuneCount(run.Weapons[index].Sockets) == 0)
            {
                return "";
            }
            int[] ids = run.Weapons[index].Sockets.Ids;
            var names = new List<string>();
            for (int i = 0; i < ids.Length; i++)
            {
                Rune rune = run.Pouch.Find(ids[i]);
                if (rune != null)
                {
                    names.Add(RuneRules.ElementNames[(int)rune.Element] + (i == 0 ? "(주)" : ""));
                }
            }
            return $"룬  {string.Join("·", names)}\n룬은 전투가 끝난 뒤에 바꿀 수 있어요.\n";
        }
    }
}
