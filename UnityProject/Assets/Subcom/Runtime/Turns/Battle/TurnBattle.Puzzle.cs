using System;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class TurnBattle
    {
        private void FillBoard(TurnBoard puzzle)
        {
            do
            {
                for (int i = 0; i < Board.Length; i++)
                {
                    int first = Next(5);
                    for (int color = 0; color < 5; color++)
                    {
                        Board[i] = (Element)((first + color) % 5);
                        if (puzzle.CanPlace(i))
                        {
                            break;
                        }
                    }
                }
            }
            while (!FindHint(puzzle));
        }

        private bool FindHint(TurnBoard puzzle)
        {
            if (TutorialStep == 2)
            {
                return puzzle.Find(out HintA, out HintB, Element.Wind);
            }
            if (Guided)
            {
                return puzzle.Find(out HintA, out HintB, Element.Water);
            }
            return puzzle.Find(out HintA, out HintB);
        }

        private void RefreshBoard()
        {
            TurnBoard puzzle = new TurnBoard(Board, Sealed, Size);
            if (!FindHint(puzzle))
            {
                Reorder(puzzle);
            }
        }

        public bool Shuffle()
        {
            if (Finished || Guided || FeverPrompt || Shuffles <= 0)
            {
                return false;
            }
            Begin();
            Shuffles--;
            TurnBoard puzzle = new TurnBoard(Board, Sealed, Size);
            Reorder(puzzle);
            return true;
        }

        private void Reorder(TurnBoard puzzle)
        {
            // 각 칸에 남은 원소 중 즉시 매치를 만들지 않는 것부터 넣는다.
            int[] counts = new int[5];
            foreach (Element e in Board)
            {
                counts[(int)e]++;
            }
            bool solved = false;
            for (int attempt = 0; attempt < 128 && !solved; attempt++)
            {
                int[] remaining = (int[])counts.Clone();
                for (int i = 0; i < Board.Length; i++)
                {
                    int best = -1;
                    int start = Next(5);
                    for (int j = 0; j < 5; j++)
                    {
                        int color = (start + j) % 5;
                        if (remaining[color] == 0 || (best >= 0 && remaining[color] <= remaining[best]))
                        {
                            continue;
                        }
                        Board[i] = (Element)color;
                        if (puzzle.CanPlace(i))
                        {
                            best = color;
                        }
                    }
                    if (best < 0)
                    {
                        break;
                    }
                    Board[i] = (Element)best;
                    remaining[best]--;
                    if (i == Board.Length - 1)
                    {
                        solved = FindHint(puzzle);
                    }
                }
            }
            if (!solved)
            {
                // 봉인으로 조작 가능한 인접 쌍 자체가 사라진 경우도 복구한다.
                SealTurns = 0;
                Array.Clear(Sealed, 0, Sealed.Length);
                FillBoard(puzzle);
            }
            BoardEvent(TurnEventKind.Shuffle, "재배치", Array.Empty<int>());
        }

        private void BoardEvent(TurnEventKind kind, string text, int[] cells, int depth = 0)
        {
            TurnEvent item = Emit(kind, text, depth);
            item.Cells = cells;
            item.Board = (Element[])Board.Clone();
        }

        public bool Swap(int a, int b)
        {
            if (Finished || FeverPrompt || TutorialStep == 0)
            {
                return false;
            }
            Events.Clear();
            TurnBoard puzzle = new TurnBoard(Board, Sealed, Size);
            // 봉인된 칸은 교환 자체가 없다. 되돌아오는 연출도 내지 않도록 사건을 남기지 않는다.
            if (!puzzle.Adjacent(a, b) || Sealed[a] || Sealed[b])
            {
                return false;
            }
            bool allowed = !Guided || (a == HintA && b == HintB) || (b == HintA && a == HintB);
            if (allowed)
            {
                puzzle.Exchange(a, b);
                if (puzzle.Scan())
                {
                    ResolveSwap(a, b, puzzle);
                    return true;
                }
                puzzle.Exchange(a, b);
            }
            BoardEvent(TurnEventKind.Invalid, "교환 불가", new[] { a, b });
            return false;
        }

        private void ResolveSwap(int a, int b, TurnBoard puzzle)
        {
            Begin();
            focus = -1;
            int before = Fever;
            Hits = 0;
            TotalDamage = 0;
            if (!InFever)
            {
                Moves--;
            }
            if (Guided)
            {
                TutorialStep++;
            }
            BoardEvent(TurnEventKind.Swap, "교환", new[] { a, b });
            int depth = 0;
            do
            {
                BoardEvent(TurnEventKind.Match, depth == 0 ? "매치" : "연쇄", puzzle.Removed.ToArray(), depth);
                ApplyRunes(puzzle, depth > 0);
                // FEVER 중의 무기 충전과 공격은 ApplyRunes가 쌓아 두었다.
                if (!InFever)
                {
                    ChargeWeapons(puzzle);
                    FireWeapons(depth == 0, puzzle);
                }
                Drop(puzzle, depth++);
            }
            while (Hp > 0 && puzzle.Scan());
            protectedNow = false;
            if (ResolveOutcome())
            {
                return;
            }
            RefreshBoard();
            if (Moves == 0 && !InFever)
            {
                if (before < 150 && Fever == 150)
                {
                    FeverPrompt = true;
                }
                else
                {
                    EnemyTurn();
                }
            }
        }

        private void Drop(TurnBoard puzzle, int depth)
        {
            foreach (int i in puzzle.Removed)
            {
                Board[i] = (Element)(-1);
                Sealed[i] = false;
            }
            for (int x = 0; x < Size; x++)
            {
                int dest = Board.Length - Size + x;
                for (int i = dest; i >= 0; i -= Size)
                {
                    if ((int)Board[i] >= 0)
                    {
                        Board[dest] = Board[i];
                        dest -= Size;
                    }
                }
                for (; dest >= 0; dest -= Size)
                {
                    Board[dest] = (Element)Next(5);
                }
            }
            BoardEvent(TurnEventKind.Fall, "낙하", puzzle.Removed.ToArray(), depth);
        }

        private void ApplyRunes(TurnBoard puzzle, bool chain)
        {
            if (!InFever && Fever < 150)
            {
                Fever = Math.Min(150, Fever + puzzle.Removed.Count);
                if (Fever == 150)
                {
                    Emit(TurnEventKind.FeverFull, "FEVER 충전", 150);
                }
            }
            int[] counts = new int[5];
            foreach (int i in puzzle.Removed)
            {
                counts[(int)Board[i]]++;
            }
            // 룬 효과만 두 배다. FEVER 충전과 강타 대응은 깨진 수와 모양 그대로 센다.
            if (chain && Bonuses.ChainDouble)
            {
                for (int i = 0; i < counts.Length; i++)
                {
                    counts[i] *= 2;
                }
            }
            RespondToShape(puzzle);
            if (InFever)
            {
                Hold(counts, puzzle, !chain);
                return;
            }
            ResolveRunes(counts);
        }

        private void ResolveRunes(int[] counts)
        {
            int water =counts[(int)Element.Water] * WaterArmor;
            if (water > 0)
            {
                Armor += water;
                Emit(TurnEventKind.Rune, "방어", water).Element = Element.Water;
            }
            int wind = counts[(int)Element.Wind] * (10 + Bonuses.WindBonus);
            if (wind > 0)
            {
                Reload(wind);
                Emit(TurnEventKind.Rune, "장전", wind).Element = Element.Wind;
            }
            int earth = counts[(int)Element.Earth] * (5 + Bonuses.EarthBonus);
            if (earth > 0)
            {
                Earth = Math.Min(Math.Min(100, 50 + Bonuses.EarthCapBonus), Earth + earth);
                Emit(TurnEventKind.Rune, "약화", Earth).Element = Element.Earth;
            }
            int lightning = counts[(int)Element.Lightning] * LightningDamage;
            if (lightning > 0)
            {
                Emit(TurnEventKind.Rune, "번개", lightning).Element = Element.Lightning;
                for (int i = 0; i < Enemies.Length; i++)
                {
                    HitElement(i, lightning, Element.Lightning);
                }
            }
            int fire = counts[(int)Element.Fire] * FireDamage;
            if (fire > 0 && Hp > 0)
            {
                Emit(TurnEventKind.Rune, "화염", fire).Element = Element.Fire;
                HitElement(PickEnemy(), fire, Element.Fire);
            }
        }
    }
}
