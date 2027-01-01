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
        private static readonly Rect FightFeverRect = new(356, 322, 236, 80);
        // 남은 이동을 보이는 칸. 재배치가 있으면 칸 전체가 섞기 버튼이다.
        private static readonly Rect FightShuffleRect = new(252, 322, 100, 80);
        private static readonly Rect FightEndRect = new(424, 1114, 164, 84);

        private static Rect FightPotionRect(int i) => new(12 + i * 80, 1116, 76, 80);
        // 스킬 도식이 들어가게 높였다. 위의 상태 칸을 16 올리고 판과 소모품 줄을 16 내려 자리를 만든다.
        private static Rect FightWeaponRect(int i) => new(12 + i * 96, 408, 96, 112);
        // 칸 그림. 판정은 옆 칸과 붙어 있고 그림만 조금 작다.
        private static Rect FightWeaponFrame(int i) => new(FightWeaponRect(i).x + 2, FightWeaponRect(i).y + 1, 92, 110);

        private static Rect FightSlotShapeRect(int i) => new(FightWeaponRect(i).x + 8, FightWeaponRect(i).y + 44, 80, 42);

        // 긴 화면(세로 여유 40 이상)에서는 판을 화면 폭 600까지 넓히고 남는 여유만 전장에 더한다.
        private float FightBoardSize => FightExtraHeight >= 40 ? 600 : 560;
        // 판 위쪽 표시(상태 띠, 무기, 이동·FEVER)가 내려가는 양. 판 아래의 소모품 줄은 FightExtraHeight만큼 내려간다.
        private float FightUpperShift => FightExtraHeight - (FightBoardSize - 560);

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
            GUI.matrix = old * Matrix4x4.Translate(Vector3.up * FightUpperShift);
            try
            {
                DrawFightLife();
                DrawFightWeapons();
                DrawFightMeter();
                GUI.matrix = old * Matrix4x4.Translate(Vector3.up * FightExtraHeight);
                DrawFightSupply();
            }
            finally
            {
                GUI.matrix = old;
            }
            DrawFightTip();
            DrawFightBoard();
            if (fightEvent?.Kind == Kind.FeverStart)
            {
                FightBox(new Rect(121, FightBoardRect.y + 31, 358, 85), new Color(0.09f, 0.04f, 0.18f, 0.89f), 12);
                FightText(new Rect(20, FightBoardRect.y + 15, 560, 116), "FEVER!", 68, FightGold);
            }
            DrawFightReleaseBanner();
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
            DrawFightHover(Point());
        }

        private void DrawFightHeader()
        {
            int turn = fightEvent?.Turn ?? battle.Turn;
            int wave = fightEvent?.Wave ?? battle.Wave;
            string side = "내 차례";
            if (battle.Training)
            {
                side = "훈련 섬";
            }
            else if (battle.TutorialStep >= 0)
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
            else if (battle.Enemies[0].SemiElite)
            {
                // 준정예는 지도에서 알 수 없으므로 들어온 때부터 이름을 보인다.
                side = battle.Enemies[0].Name;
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
            // 훈련 섬은 항해의 층이 아니므로 층수를 보이지 않는다.
            if (battle.Training)
            {
                FightText(new Rect(10, 0, 80, 53), "연습", 21, FightGold);
            }
            else
            {
                FightIcon("Medal", 10, 2, 50);
                FightText(new Rect(12, 3, 47, 46), battle.Floor.ToString(), 21, FightGold);
                FightText(new Rect(60, 0, 28, 53), "층", 21, FightGold);
            }
            FightText(new Rect(93, 0, 97, 53), $"{turn}턴", 22, FightGrey);
            FightText(new Rect(188, 0, 176, 53), $"◆ {side} ◆", 23, fightEnemyTurn ? FightCoral : FightAqua);
            DrawFightHelpButton();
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
            // 상태·이동·FEVER를 한 덩어리로 그린다. 오른쪽 두 칸의 내용은 DrawFightMeter가 올린다.
            float y = FightStatusRect.y;
            FightBox(new Rect(0, y, 600, FightStatusRect.height), FightNavy);
            FightBox(new Rect(0, y, 600, 2), FightGold);
            FightIcon("Heart", 10, y + 10, 32);
            FightText(new Rect(46, y + 4, 100, 38), $"{hp} / {battle.MaxHp}", 23, FightCream);
            FightGauge(new Rect(46, y + 44, 100, 7), "LifeFill", hp / (float)battle.MaxHp);
            FightIcon("Shield", 152, y + 10, 28);
            FightText(new Rect(182, y + 4, 64, 44), $"방어 {armor}", 21, FightAqua);
            if (danger)
            {
                FightBox(new Rect(8, y + 54, 236, 34), new Color32(100, 32, 53, 255), 6);
                FightIcon("Warning", 12, y + 57, 28);
            }
            string prefix = danger ? "위험 · " : "";
            FightText(new Rect(44, y + 54, 196, 34), $"{prefix}예상 피해 {damage}", 22, damage == 0 ? FightAqua : FightCoral);
        }

        private void DrawFightWeapons()
        {
            for (int i = 0; i < 6; i++)
            {
                Rect slot = FightWeaponRect(i);
                float x = slot.x;
                float top = slot.y;
                TurnWeapon weapon = i < battle.Weapons.Length ? battle.Weapons[i] : null;
                string frame = weapon == null ? "SlotEmpty" : "SlotT" + weapon.Tier;
                GUI.DrawTexture(FightWeaponFrame(i), FightImage(frame));
                FightText(new Rect(x + 5, top + 3, 17, 23), (i + 1).ToString(), 17, FightGrey);
                if (weapon == null)
                {
                    continue;
                }
                bool skill = weapon.Required > 0;
                int ammo = fightEvent?.Ammo?[i] ?? weapon.Ammo;
                int charge = fightEvent?.Charge?[i] ?? weapon.Charge;
                string amount = weapon.Capacity == 0 ? "∞" : $"{ammo}/{weapon.Capacity}";
                Color ink = ammo == 0 && weapon.Capacity > 0 ? FightCoral : FightCream;
                FightPicture(fightGear.WeaponIcon(weapon.Code), skill ? new Rect(x + 6, top + 3, 42, 38)
                    : new Rect(x + 19, top + 10, 58, 52));
                FightText(skill ? new Rect(x + 45, top + 23, 48, 21) : new Rect(x + 8, top + 76, 80, 26), amount,
                    skill ? 17 : 20, ink);
                if (skill)
                {
                    // 흰 칸으로 그린 발동 모양과 충전 횟수. 타일 색과 상관없이 모양만 맞추면 찬다.
                    DrawFightShape(weapon.Shape, FightSlotShapeRect(i), 20, Color.white);
                    FightText(new Rect(x + 4, top + 87, 88, 22), $"충전 {charge}/{weapon.Required}", 19, FightGold);
                }
                if (fightEvent?.Slot == i && (fightEvent.Kind == Kind.Basic || fightEvent.Kind == Kind.Skill))
                {
                    FightPicture(FightImage("Chosen"), slot);
                }
                if (fightEvent?.Kind == Kind.Rune && fightEvent.Element == Realtime.Element.Wind && weapon.Capacity > 0)
                {
                    FightPicture(FightImage("Complete"), slot);
                }
            }
        }

        private void DrawFightMeter()
        {
            int moves = fightEvent?.Moves ?? battle.Moves;
            int fever = fightEvent?.Fever ?? battle.Fever;
            bool ready = battle.CanFever && FightReady;
            Rect cell = FightShuffleRect;
            bool shuffle = battle.Shuffles > 0;
            if (shuffle)
            {
                FightFrame("Tray", cell);
            }
            // 섞기 표시가 있으면 두 줄을 위로 올려 겹치지 않게 한다.
            float lift = shuffle ? 0 : 12;
            string title = FightBurst ? "이동 ∞" : "남은 이동";
            string count = FightBurst ? $"{moves}회 보존" : $"{moves}회";
            FightText(new Rect(cell.x + 4, cell.y + 4 + lift, cell.width - 8, 24), title, 18, FightAqua);
            FightText(new Rect(cell.x + 4, cell.y + 29 + lift, cell.width - 8, 26), count, FightBurst ? 18 : 26, FightAqua);
            if (shuffle)
            {
                FightIcon("Shuffle", cell.x + 22, cell.y + 55, 22);
                FightText(new Rect(cell.x + 48, cell.y + 54, 34, 24), battle.Shuffles.ToString(), 18, FightCream);
            }
            Rect burst = FightFeverRect;
            if (ready)
            {
                FightFrame("Burst", burst, 14, 32);
                FightIcon("FeverReady", burst.x + 6, burst.y + 10, 30);
            }
            string right = FightBurst ? $"{FightSeconds:0.0}초" : $"{fever} / 150";
            if (ready)
            {
                right = "발동  150/150";
            }
            FightText(new Rect(burst.x + 38, burst.y + 8, 70, 36), "FEVER", 23, FightGold);
            FightText(new Rect(burst.x + 110, burst.y + 8, 118, 36), right, 22, FightCream);
            FightGauge(new Rect(burst.x + 14, burst.y + 54, 208, 10), "FeverFill",
                FightBurst ? FightSeconds / battle.FeverLength : fever / 150f);
        }

        private void DrawFightSupply()
        {
            for (int i = 0; i < 5; i++)
            {
                Rect area = FightPotionRect(i);
                FightFrame("Tray", area, 15);
                if (i >= battle.Potions.Length)
                {
                    FightIcon("Lock", area.x + 21, area.y + 23, 34);
                    continue;
                }
                int item = battle.Potions[i];
                if (item < 0)
                {
                    FightText(area, "+", 24, FightGrey);
                    continue;
                }
                FightIcon(VFlasks[item], area.x + 8, area.y + 10, 60);
                if (!FightReady || !battle.CanUsePotion(i))
                {
                    // 자물쇠는 열리지 않은 칸에만 쓴다. 지금 쓸 수 없는 포션은 어둡게만 한다.
                    FightBox(area, new Color(0, 0, 0, 0.55f), 9);
                }
            }
            string label = fightEnemyTurn ? "적 행동 중" : "턴 종료";
            FightButton(FightEndRect, FightBurst ? "FEVER" : label, FightReady && battle.CanEnd);
        }
    }
}
