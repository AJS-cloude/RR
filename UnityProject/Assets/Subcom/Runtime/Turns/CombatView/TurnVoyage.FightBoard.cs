using System;
using Subcom.Realtime;
using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private Rect FightBoardRect => new(20, 520 + FightExtraHeight, 560, 560);
        private readonly int[] fightDrop = new int[64];
        private Element[] fightTiles;
        private int[] fightRemoved;

        private void SetFightBoard(TurnEvent step)
        {
            if (step.Board != null)
            {
                fightTiles = step.Board;
            }
            if (step.Kind == Kind.Match)
            {
                fightRemoved = step.Cells;
            }
            if (step.Kind == Kind.Skill && step.Cells != null)
            {
                // 스킬로 직접 제거한 칸은 룬 효과 없이 다음 낙하에 포함한다.
                int previous = fightRemoved?.Length ?? 0;
                int[] removed = new int[previous + step.Cells.Length];
                fightRemoved?.CopyTo(removed, 0);
                step.Cells.CopyTo(removed, previous);
                fightRemoved = removed;
            }
            if (step.Kind == Kind.Fall)
            {
                fightRemoved = step.Cells;
                int n = battle.Size;
                // 각 열 아래에서부터 빈칸을 세고, 새 타일은 판 밖에서 한 줄씩 내려온다.
                for (int col = 0; col < n; col++)
                {
                    int dst = n * (n - 1) + col;
                    int gaps = 0;
                    for (int i = dst; i >= 0; i -= n)
                    {
                        if (IsCleared(i))
                        {
                            gaps++;
                        }
                        else
                        {
                            fightDrop[dst] = gaps;
                            dst -= n;
                        }
                    }
                    for (; dst >= 0; dst -= n)
                    {
                        fightDrop[dst] = gaps;
                    }
                }
                fightRemoved = null;
            }
            if (step.Kind == Kind.Shuffle)
            {
                fightRemoved = null;
            }
        }

        private bool IsCleared(int cell)
        {
            return fightRemoved != null && Array.IndexOf(fightRemoved, cell) >= 0;
        }

        private Rect FightCellRect(int i)
        {
            int n = battle.Size;
            int x = i % n;
            int y = i / n;
            return Rect.MinMaxRect(x * 560f / n, y * 560f / n, (x + 1) * 560f / n, (y + 1) * 560f / n);
        }

        private void DrawFightBoard()
        {
            Rect board = FightBoardRect;
            if (FightBurst)
            {
                float pulse = fightCalm ? 0.6f : 0.5f + 0.4f * Mathf.Sin(6 * fightClock);
                FightBox(new Rect(6, board.y - 9, 588, 581), new Color(1, 0.36f, 0.12f, pulse), 12);
            }
            FightFrame("Panel", new Rect(10, board.y - 9, 580, 578), 16);
            int n = battle.Size;
            int drag = DragDestination(fightPressed, Point());
            bool guided = battle.TutorialStep == 1 || battle.TutorialStep == 2;
            int seconds = battle.HintSeconds;
            bool idle = seconds > 0 && fightIdle >= seconds;
            bool hint = FightReady && !battle.FeverPrompt && (guided || idle);
            GUI.BeginGroup(board);
            try
            {
                for (int i = 0; i < n * n; i++)
                {
                    Rect box = FightCellRect(i);
                    GUI.DrawTexture(box, FightImage((i % n + i / n) % 2 == 0 ? "Cell" : "CellAlt"));
                }
                if (!FightBoardHidden)
                {
                    for (int i = 0; i < n * n; i++)
                    {
                        DrawFightTile(i, FightCellRect(i), drag, hint);
                    }
                    if (hint)
                    {
                        DrawFightHint(guided);
                    }
                }
                if (FightBoardDimmed)
                {
                    DrawFightBoardLock();
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        // 적 행동을 재생하는 동안에만 판을 가린다. 아군 공격 중의 낙하·연쇄는 그대로 보여 준다.
        private bool FightBoardDimmed => fightEnemyTurn;

        // 창이 열리면 룬을 가린다. FEVER 중의 무기·적 정보 창만 예외다.
        // 일시정지와 FEVER 확인은 fightPopup이 아닌 FightOverlay에만 나타난다.
        private bool FightBoardHidden
        {
            get
            {
                FightPopup popup = FightOverlay;
                bool info = popup == FightPopup.Weapon || popup == FightPopup.Enemy;
                return popup != FightPopup.None && !(info && battle.InFever);
            }
        }

        private void DrawFightBoardLock()
        {
            FightBox(new Rect(0, 0, 560, 560), new Color(.01f, .02f, .07f, .68f));
            FightBox(new Rect(40, 238, 480, 84), new Color(.04f, .08f, .15f, .94f), 12);
            FightText(new Rect(52, 244, 456, 40), "적의 차례", 30, FightCoral);
            FightText(new Rect(52, 284, 456, 32), "지금은 룬을 움직일 수 없습니다", 20, FightCream);
        }

        private static void FightRim(Rect box, float weight, Color tint)
        {
            FightBox(new Rect(box.x, box.y, box.width, weight), tint);
            FightBox(new Rect(box.x, box.yMax - weight, box.width, weight), tint);
            FightBox(new Rect(box.x, box.y, weight, box.height), tint);
            FightBox(new Rect(box.xMax - weight, box.y, weight, box.height), tint);
        }

        private void DrawFightHint(bool guided)
        {
            Rect first = FightCellRect(battle.HintA);
            Rect second = FightCellRect(battle.HintB);
            Rect pair = Rect.MinMaxRect(Mathf.Min(first.x, second.x), Mathf.Min(first.y, second.y),
                Mathf.Max(first.xMax, second.xMax), Mathf.Max(first.yMax, second.yMax));
            if (!guided)
            {
                Color tint = FightAqua;
                tint.a = fightCalm ? 1 : 0.78f + 0.22f * Mathf.Cos(5 * fightClock);
                FightRim(pair, 3, tint);
                return;
            }
            // 첫 항해는 바꿀 두 칸만 밝게 남기고, 일반 힌트와 다른 양방향 화살표를 그린다.
            Color shade = new(0.01f, 0.04f, 0.12f, 0.56f);
            FightBox(new Rect(0, 0, 560, pair.y), shade);
            FightBox(new Rect(0, pair.yMax, 560, 560 - pair.yMax), shade);
            FightBox(new Rect(0, pair.y, pair.x, pair.height), shade);
            FightBox(new Rect(pair.xMax, pair.y, 560 - pair.xMax, pair.height), shade);
            FightRim(pair, 6, FightInk);
            FightRim(pair, 4, FightGold);
            Vector2 center = pair.center;
            bool horizontal = first.y == second.y;
            FightBox(FightCenter(center, 42), FightInk, 20);
            for (int pass = 0; pass < 2; pass++)
            {
                Color tint = pass == 0 ? FightGold : FightCream;
                float width = pass == 0 ? 7 : 3;
                FightBox(new Rect(center.x - (horizontal ? 15 : width / 2), center.y - (horizontal ? width / 2 : 15),
                    horizontal ? 30 : width, horizontal ? width : 30), tint);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    for (int i = -3; i <= 3; i++)
                    {
                        float end = (15 - Mathf.Abs(i * 2)) * sign;
                        Vector2 offset = horizontal ? new Vector2(end, i * 2) : new Vector2(i * 2, end);
                        FightBox(FightCenter(center + offset, width), tint);
                    }
                }
            }
        }

        private void DrawFightTile(int i, Rect cell, int drag, bool hint)
        {
            // 낙하·연쇄가 공격과 함께 진행될 때 판은 판 줄의 사건을 따른다.
            TurnEvent step = fightBoardEvent ?? fightEvent;
            bool matching = IsCleared(i);
            if (matching && step?.Kind != Kind.Match)
            {
                return;
            }
            bool exchanged = (step?.Kind == Kind.Invalid || step?.Kind == Kind.Swap) &&
                step.Cells != null && step.Cells.Length == 2 && (step.Cells[0] == i || step.Cells[1] == i);
            Vector2 center = cell.center;
            float size = cell.width * 0.94f;
            float t = fightBoardEvent != null ? FightBoardFraction : FightFraction;
            if (exchanged)
            {
                int other = step.Cells[0] == i ? step.Cells[1] : step.Cells[0];
                // 모델이 전달한 유효 교환은 도착판, 무효 교환은 출발판이다.
                float factor = step.Kind == Kind.Swap ? 1 - t : Mathf.Sin(Mathf.PI * t) * 0.72f;
                center = Vector2.Lerp(center, FightCellRect(other).center, factor);
            }
            else if (matching)
            {
                size *= Mathf.Clamp01(1.8f - 1.8f * t);
            }
            else if (step?.Kind == Kind.Fall)
            {
                center.y -= fightDrop[i] * cell.width * (1 - t * t);
            }
            else if (step?.Kind == Kind.Shuffle)
            {
                size *= Mathf.Clamp01(2 * t);
            }
            if (size > 1)
            {
                FightPicture(FightImage(FightElements[(int)fightTiles[i]]), FightCenter(center, size));
            }
            if (FightSeals[i])
            {
                FightPicture(FightImage("FreezeOverlay"), cell);
            }
            string frame = null;
            if (matching)
            {
                frame = "Complete";
            }
            else if (exchanged)
            {
                frame = step.Kind == Kind.Invalid ? "Invalid" : "Chosen";
            }
            else if (i == fightChosen || i == fightPressed || i == drag)
            {
                frame = "Chosen";
            }
            else if (hint && (i == battle.HintA || i == battle.HintB))
            {
                frame = "Hint";
            }
            if (frame != null)
            {
                FightPicture(FightImage(frame), cell);
            }
        }
    }
}
