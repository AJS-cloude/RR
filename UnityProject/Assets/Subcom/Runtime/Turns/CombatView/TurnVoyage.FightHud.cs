using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly Rect FightSpeedRect = new(447, 3, 70, 49);
        private static readonly Rect FightPauseRect = new(532, 3, 55, 49);
        // 판정은 그림보다 넓은 80×80(폭 360dp에서 48dp)이다. 적 판정은 이 아래에서 시작한다.
        private static readonly Rect FightSpeedHit = new(440, 0, 80, 80);
        private static readonly Rect FightPauseHit = new(520, 0, 80, 80);
        private static readonly Rect FightFeverRect = new(294, 460, 292, 50);
        private static readonly Rect FightShuffleRect = new(204, 460, 78, 50);
        private static readonly Rect FightEndRect = new(377, 1100, 204, 79);
        private static readonly string[] FightShapes = { "", "Line4", "Square", "Line5", "ShapeT", "ShapeL" };

        private static Rect FightPotionRect(int i) => new(17 + i * 69, 1105, 66, 67);

        private void DrawFight()
        {
            if (Event.current.type != EventType.Repaint || battle == null)
            {
                return;
            }
            FightBox(new Rect(0, 0, 600, 1200 + FightExtraHeight), FightInk);
            DrawFightField();
            DrawFightHeader();
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.Translate(Vector3.up * FightExtraHeight);
            try
            {
                DrawFightLife();
                DrawFightWeapons();
                DrawFightMeter();
                DrawFightSupply();
            }
            finally
            {
                GUI.matrix = old;
            }
            DrawFightBoard();
            if (fightEvent?.Kind == Kind.FeverStart)
            {
                FightBox(new Rect(121, 551 + FightExtraHeight, 358, 85), new Color(0.09f, 0.04f, 0.18f, 0.89f), 12);
                FightText(new Rect(20, 535 + FightExtraHeight, 560, 116), "FEVER!", 68, FightGold);
            }
            if (FightOverlay != FightPopup.None)
            {
                DrawFightDialog();
                // FEVER 확인창에서도 일시정지는 누를 수 있으므로 딤 위에 다시 그린다.
                if (FightOverlay == FightPopup.Fever)
                {
                    DrawFightPause();
                }
            }
            DrawFightGuide();
            DrawHover(FightGuideHover(Point()));
        }

        private void DrawFightHeader()
        {
            int turn = fightEvent?.Turn ?? battle.Turn;
            int wave = fightEvent?.Wave ?? battle.Wave;
            string side = "내 차례";
            if (battle.TutorialStep >= 0)
            {
                side = "첫 항해";
            }
            else if (battle.Waves > 1)
            {
                side = $"웨이브 {wave}/{battle.Waves}";
            }
            else if (battle.Kind == TurnFight.Boss || battle.Kind == TurnFight.Elite)
            {
                side = battle.Kind == TurnFight.Boss ? "보스전" : "정예전";
            }
            if (fightEnemyTurn)
            {
                side = "적의 차례";
            }
            else if (FightBurst)
            {
                side = "FEVER";
            }
            FightBox(new Rect(0, 0, 600, 56), FightNavy);
            FightBox(new Rect(0, 53, 600, 3), FightGold);
            FightIcon("Medal", 10, 2, 50);
            FightText(new Rect(12, 3, 47, 46), battle.Floor.ToString(), 21, FightGold);
            FightText(new Rect(60, 0, 28, 53), "층", 21, FightGold);
            FightText(new Rect(93, 0, 97, 53), $"{turn}턴", 22, FightGrey);
            FightText(new Rect(197, 0, 206, 53), $"◆  {side}  ◆", 23, fightEnemyTurn ? FightCoral : FightAqua);
            FightFrame("Tray", FightSpeedRect);
            FightText(FightSpeedRect, $"×{speed}", 23, FightCream);
            DrawFightPause();
        }

        private void DrawFightPause()
        {
            FightFrame("Tray", FightPauseRect);
            FightIcon("Pause", 543, 11, 33);
        }

        private void DrawFightLife()
        {
            int hp = fightEvent?.PlayerHp ?? battle.Hp;
            int armor = fightEvent?.Armor ?? battle.Armor;
            int damage = fightEvent?.ExpectedDamage ?? battle.ExpectedDamage;
            bool danger = damage >= hp && hp > 0;
            FightBox(new Rect(0, 304, 600, 54), FightNavy);
            FightBox(new Rect(0, 304, 600, 2), FightGold);
            FightIcon("Heart", 14, 315, 32);
            FightText(new Rect(50, 306, 138, 38), $"{hp} / {battle.MaxHp}", 23, FightCream);
            FightGauge(new Rect(50, 344, 138, 7), "LifeFill", hp / (float)battle.MaxHp);
            FightIcon("Shield", 216, 315, 32);
            FightText(new Rect(252, 306, 112, 51), $"방어 {armor}", 21, FightAqua);
            if (danger)
            {
                FightBox(new Rect(371, 310, 221, 43), new Color32(100, 32, 53, 255), 6);
                FightIcon("Warning", 375, 317, 28);
            }
            string prefix = danger ? "위험 · " : "";
            FightText(new Rect(404, 306, 181, 51), $"{prefix}예상 피해 {damage}", 22, damage == 0 ? FightAqua : FightCoral);
        }

        private void DrawFightWeapons()
        {
            for (int i = 0; i < 6; i++)
            {
                float x = 12 + i * 96;
                TurnWeapon weapon = i < battle.Weapons.Length ? battle.Weapons[i] : null;
                string frame = weapon == null ? "SlotEmpty" : "SlotT" + weapon.Tier;
                GUI.DrawTexture(new Rect(x + 2, 359, 92, 98), FightImage(frame));
                FightText(new Rect(x + 5, 362, 17, 23), (i + 1).ToString(), 17, FightGrey);
                if (weapon == null)
                {
                    continue;
                }
                FightPicture(fightGear.WeaponIcon(weapon.Code), new Rect(x + 16, 360, 63, 63));
                FightIcon(FightElements[(int)weapon.Element], x + 64, 363, 25);
                int ammo = fightEvent?.Ammo?[i] ?? weapon.Ammo;
                int charge = fightEvent?.Charge?[i] ?? weapon.Charge;
                string amount = weapon.Capacity == 0 ? "∞" : $"{ammo}/{weapon.Capacity}";
                float width = weapon.Required == 0 ? 80 : 51;
                FightText(new Rect(x + 8, 416, width, 31), amount, 20, ammo == 0 && weapon.Capacity > 0 ? FightCoral : FightCream);
                if (weapon.Required > 0)
                {
                    FightIcon(FightShapes[(int)weapon.Shape], x + 59, 416, 27);
                    float stride = 75f / weapon.Required;
                    for (int j = 0; j < weapon.Required; j++)
                    {
                        FightGauge(new Rect(x + 11 + j * stride, 446, stride - 2, 6), "SkillFill", j < charge ? 1 : 0);
                    }
                }
                if (fightEvent?.Slot == i && (fightEvent.Kind == Kind.Basic || fightEvent.Kind == Kind.Skill))
                {
                    FightIcon("Chosen", x, 359, 96);
                }
                if (fightEvent?.Kind == Kind.Rune && fightEvent.Element == Realtime.Element.Wind && weapon.Capacity > 0)
                {
                    FightIcon("Complete", x, 359, 96);
                }
            }
        }

        private void DrawFightMeter()
        {
            int moves = fightEvent?.Moves ?? battle.Moves;
            int fever = fightEvent?.Fever ?? battle.Fever;
            bool ready = battle.CanFever && FightReady;
            string left = FightBurst ? $"무제한 ∞  ·  {moves}회 보존" : $"남은 이동  {moves}회";
            FightBox(new Rect(0, 458, 600, 62), FightNavy);
            FightText(new Rect(16, 458, 177, 54), left, 23, FightAqua);
            if (battle.Shuffles > 0)
            {
                FightFrame("Tray", FightShuffleRect);
                FightIcon("Shuffle", 211, 470, 30);
                FightText(new Rect(243, 464, 30, 41), battle.Shuffles.ToString(), 20, FightCream);
            }
            if (ready)
            {
                FightFrame("Burst", FightFeverRect, 14, 32);
                FightIcon("FeverReady", 306, 469, 27);
            }
            string right = FightBurst ? $"{FightSeconds:0.0}초" : $"{fever} / 150";
            if (ready)
            {
                right = "발동  150/150";
            }
            FightText(new Rect(333, 460, 97, 41), "FEVER", 23, FightGold);
            FightText(new Rect(431, 460, 140, 41), right, 20, FightCream);
            FightGauge(new Rect(309, 500, 260, 7), "FeverFill", FightBurst ? FightSeconds / 10f : fever / 150f);
        }

        private void DrawFightSupply()
        {
            for (int i = 0; i < 5; i++)
            {
                Rect area = FightPotionRect(i);
                FightFrame("Tray", area, 15);
                if (i >= battle.Potions.Length)
                {
                    FightIcon("Lock", area.x + 16, area.y + 16, 34);
                    continue;
                }
                int item = battle.Potions[i];
                if (item < 0)
                {
                    FightText(area, "+", 24, FightGrey);
                    continue;
                }
                FightIcon(FightPotionIcons[item], area.x + 6, area.y + 6, 54);
                if (!FightReady || !battle.CanUsePotion(i))
                {
                    FightBox(area, new Color(0, 0, 0, 0.46f), 9);
                    FightIcon("Lock", area.x + 33, area.y + 32, 28);
                }
            }
            string label = fightEnemyTurn ? "적 행동 중" : "턴 종료";
            FightButton(FightEndRect, FightBurst ? "FEVER" : label, FightReady && battle.CanEnd);
        }
    }
}
