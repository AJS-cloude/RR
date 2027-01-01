using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    // 룬 도움말(? 버튼·타일 길게 누르기)과 무기 스킬 모양 도식.
    public sealed partial class TurnVoyage
    {
        // 배속 판정 왼쪽의 도움말 버튼. 판정은 배속·일시정지와 같은 80×80이다.
        private static readonly Rect FightHelpRect = new(367, 3, 68, 49);
        private static readonly Rect FightHelpHit = new(360, 0, 80, 80);
        private const float FightHelpCorner = 14;
        private const float FightHoldSeconds = 0.5f;
        // 도움말에 늘어놓는 순서.
        private static readonly Element[] FightHelpRunes =
            { Element.Fire, Element.Lightning, Element.Water, Element.Earth, Element.Wind };
        // Element 순서. 룬 그림의 바탕색과 맞춘다.
        private static readonly Color[] FightRuneColors =
        {
            new(0.3f, 0.86f, 0.6f), new(0.3f, 0.62f, 1f), new(0.82f, 0.55f, 0.28f),
            new(1f, 0.36f, 0.26f), new(1f, 0.83f, 0.2f)
        };
        // RuneShape 순서. '#'이 룬 칸이다.
        private static readonly string[][] FightShapePatterns =
        {
            new[] { "###" },
            new[] { "####" },
            new[] { "##", "##" },
            new[] { "#####" },
            new[] { "###", ".#.", ".#." },
            new[] { "#..", "#..", "###" }
        };
        private static readonly string[] FightShapeLabels = { "3개", "4개", "2×2", "5개+", "T", "L" };

        // 누른 채 가만히 있던 시간. 한 번이라도 끌면 -1로 두어 그 누름에서는 창을 열지 않는다.
        private float fightHold;

        private Rect FightHelpPanel => new(30, FightDialogY - 240, 540, 952);
        private Rect FightHelpClose => new(130, FightHelpPanel.y + 852, 340, 84);
        // 정보 창의 '계속하기'. 도움말만 판이 커서 버튼이 더 아래에 있다.
        private Rect FightCloseRect => FightOverlay == FightPopup.Help ? FightHelpClose : FightDialogClose;

        /// <summary>
        /// 타일을 끌지 않고 누르고 있으면 도움말을 연다. FEVER의 조작 시간과 첫 전투의 조작 안내는 방해하지 않는다.
        /// </summary>
        private void TickFightHold(float dt, Vector2 point)
        {
            if (!fightTracking || fightPressed < 0 || fightHold < 0 || !FightReady || battle.InFever ||
                battle.FeverPrompt || FightLessonNow != FightLesson.None)
            {
                return;
            }
            // 끌기 판정(DragDestination)과 같은 거리다.
            if ((point - fightOrigin).sqrMagnitude >= 18 * 18)
            {
                fightHold = -1;
                return;
            }
            // 한 프레임이 길게 멈춰도 짧은 누름이 길게 누르기가 되지 않게 한다.
            fightHold += Mathf.Min(dt, 0.1f);
            if (fightHold < FightHoldSeconds)
            {
                return;
            }
            // 손을 뗄 때 교환·선택으로 처리하지 않는다.
            fightTracking = false;
            fightPressed = -1;
            int chosen = fightChosen;
            ShowFightDetails(FightPopup.Help);
            fightChosen = chosen;
        }

        private void DrawFightHelpButton()
        {
            FightBox(FightHelpRect, FightGold, FightHelpCorner);
            FightBox(new Rect(FightHelpRect.x + 3, FightHelpRect.y + 3, FightHelpRect.width - 6,
                FightHelpRect.height - 6), FightNavy, 11);
            FightText(FightHelpRect, "?", 38, FightGold);
        }

        // 한 단어 효과. Element 순서.
        private static readonly string[] FightRuneWords = { "장전", "방어", "약화", "공격", "광역" };

        private string FightRuneValue(Element element)
        {
            switch (element)
            {
                case Element.Fire:
                    return $"1개당 한 적 피해 {battle.FireDamage}";
                case Element.Lightning:
                    return $"1개당 모든 적 피해 {battle.LightningDamage}";
                case Element.Water:
                    return $"1개당 방어 +{battle.WaterArmor}";
                case Element.Earth:
                    return $"1개당 적 공격 -5% (최대 {Math.Min(100, 50 + battle.Bonuses.EarthCapBonus)}%)";
                default:
                    return "1개당 모든 탄창 +10%";
            }
        }

        private void DrawFightHelp()
        {
            Rect panel = FightHelpPanel;
            float top = panel.y;
            FightFrame("Panel", panel, 25);
            FightText(new Rect(60, top + 18, 480, 48), "타일 도움말", 32, FightGold);
            for (int i = 0; i < FightHelpRunes.Length; i++)
            {
                Element element = FightHelpRunes[i];
                float y = top + 72 + i * 66;
                FightBox(new Rect(50, y, 500, 62), FightInk, 10);
                FightIcon(VRunes[(int)element], 58, y + 2, 58);
                FightText(new Rect(124, y + 2, 100, 58), FightRuneWords[(int)element], 30,
                    FightRuneColors[(int)element]);
                FightText(new Rect(228, y + 2, 316, 58), FightRuneValue(element), 21, FightCream);
            }
            FightText(new Rect(60, top + 408, 480, 30),
                battle.Bonuses.ChainDouble ? "모양  ·  연쇄의 타일 효과는 2배" : "모양", 24, FightGold);
            for (int i = 0; i < FightShapePatterns.Length; i++)
            {
                Rect area = new(48 + i * 84, top + 442, 80, 50);
                DrawFightShape((RuneShape)i, area, 16, FightCream);
                FightText(new Rect(area.x, top + 494, area.width, 26), FightShapeLabels[i], 20, FightCream);
            }
            DrawFightHelpLines("help.shape", top + 524, FightCream);
            FightText(new Rect(60, top + 610, 480, 30), "FEVER", 24, FightGold);
            DrawFightHelpLines("help.fever", top + 640, FightCream);
            FightText(new Rect(60, top + 704, 480, 30), "적과 차례", 24, FightGold);
            DrawFightHelpLines("help.basics", top + 734, FightCream);
            Rect timer = new(60, top + 824, 480, 26);
            FightText(timer, battle.InFever ? $"FEVER 남은 시간 {FightSeconds:0.0}초" : $"남은 이동 {battle.Moves}회",
                20, battle.InFever ? FightGold : FightAqua);
            FightButton(FightHelpClose, "계속하기");
        }

        private void DrawFightHelpLines(string key, float y, Color color)
        {
            string[] lines = StoryBook.Lines(key);
            for (int i = 0; i < lines.Length; i++)
            {
                FightText(new Rect(50, y + i * 28, 500, 28), lines[i], 21, color);
            }
        }

        // 도식의 칸들. 영역 가운데에 놓고 한 칸은 maxCell을 넘지 않는다.
        private static Rect[] FightShapeTiles(RuneShape shape, Rect area, float maxCell)
        {
            string[] rows = FightShapePatterns[(int)shape];
            int columns = rows[0].Length;
            float size = Mathf.Min(maxCell, area.width / columns, area.height / rows.Length);
            Vector2 origin = area.center - new Vector2(columns, rows.Length) * (size / 2);
            var tiles = new System.Collections.Generic.List<Rect>();
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < columns; x++)
                {
                    if (rows[y][x] == '#')
                    {
                        tiles.Add(new Rect(origin.x + x * size + 1, origin.y + y * size + 1, size - 2, size - 2));
                    }
                }
            }
            return tiles.ToArray();
        }

        private static void DrawFightShape(RuneShape shape, Rect area, float maxCell, Color color)
        {
            foreach (Rect tile in FightShapeTiles(shape, area, maxCell))
            {
                FightBox(tile, color, 3);
            }
        }
    }
}
