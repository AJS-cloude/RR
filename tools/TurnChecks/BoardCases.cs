using System;
using System.Collections.Generic;
using System.Linq;
using Subcom.Realtime;

namespace Subcom.Turns
{
    // 룬 제거 판정을 TurnBoard와 따로 쓴 정의와 대조한다. 후보(최대 3칸 이상 줄, 2×2, 한 칸을 공유하는
    // 가로·세로 줄의 합) 중 높은 모양, 낮은 칸 번호 순으로 고르고 고른 칸과 겹치는 후보는 버린다.
    // 두 절반이 서로 다른 평행한 줄에 속한 2×2는 후보가 아니다.
    public static class BoardCases
    {
        public static void Run()
        {
            FixedShapes();
            RandomBoards();
            SkillRemovals();
        }

        // 2026-12-28 사용자 확정 예시(1.png)와 2×3 블록. 5×5 판에서 회전·반전 8가지를 모두 본다.
        private static void FixedShapes()
        {
            // 가로 3칸 아래에 두 칸: 2×2만 없어지고 왼쪽 위 한 칸이 남는다.
            Fixed("square over three", new[] { 0, 1, 2, 6, 7 }, RuneShape.Square, _ => new[] { 1, 2, 6, 7 });
            // 세로 3칸, 가운데 행 가로 3칸, 아래 행 한 칸: T자만 없어지고 아래 한 칸이 남는다.
            Fixed("tee over square", new[] { 0, 5, 6, 7, 10, 11 }, RuneShape.Tee, _ => new[] { 0, 5, 6, 7, 10 });
            // 4칸 줄 아래 두 칸도 2×2만 없어진다.
            Fixed("square over four", new[] { 0, 1, 2, 3, 6, 7 }, RuneShape.Square, _ => new[] { 1, 2, 6, 7 });
            // 붙은 두 줄은 2×2가 아니라 직선 두 번이다. 어긋나게 겹친 줄과 2×4도 같다.
            Fixed("two by three", new[] { 0, 1, 2, 5, 6, 7 }, RuneShape.Three, x => x, 2);
            Fixed("staggered", new[] { 0, 1, 2, 6, 7, 8 }, RuneShape.Three, x => x, 2);
            Fixed("two by four", new[] { 0, 1, 2, 3, 5, 6, 7, 8 }, RuneShape.Four, x => x, 2);

            var cells = Background();
            foreach (int i in new[] { 0, 1, 2, 6, 7, 20, 21, 22 })
            {
                cells[i] = 0;
            }
            var puzzle = new TurnBoard(cells, new bool[25], 5);
            Check(puzzle.Scan() && puzzle.Shapes.Count == 2 && puzzle.Removed.Count == 7, "apart");
        }

        // 배경 원소 1~4에는 매치가 없다.
        private static Element[] Background()
        {
            var cells = new Element[25];
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = (Element)(1 + (i % 5 + i / 5) % 4);
            }
            return cells;
        }

        private static void Fixed(string name, int[] planted, RuneShape shape, Func<int[], int[]> expected,
            int count = 1)
        {
            for (int turn = 0; turn < 8; turn++)
            {
                int Move(int i)
                {
                    int x = i % 5;
                    int y = i / 5;
                    if (turn >= 4)
                    {
                        x = 4 - x;
                    }
                    for (int r = 0; r < turn % 4; r++)
                    {
                        (x, y) = (4 - y, x);
                    }
                    return y * 5 + x;
                }
                int[] moved = planted.Select(Move).ToArray();
                int[] removed = expected(planted).Select(Move).ToArray();
                var cells = Background();
                foreach (int i in moved)
                {
                    cells[i] = 0;
                }
                var puzzle = new TurnBoard(cells, new bool[25], 5);
                Check(puzzle.Scan() && puzzle.Shapes.Count == count && puzzle.Shapes.All(s => s == shape) &&
                    new HashSet<int>(removed).SetEquals(puzzle.Removed) && puzzle.Removed.Count == removed.Length,
                    $"{name} turn={turn}");
            }
        }

        private static void RandomBoards()
        {
            var random = new Random(20261228);
            int matched = 0;
            for (int trial = 0; trial < 40000; trial++)
            {
                int size = 5 + trial % 4;
                // 원소 수를 줄이면 2×2·T자·L자가 겹친 모양이 자주 나온다.
                int colors = 2 + trial / 4 % 4;
                var cells = new Element[size * size];
                var seals = new bool[size * size];
                for (int i = 0; i < cells.Length; i++)
                {
                    cells[i] = (Element)random.Next(colors);
                    seals[i] = random.Next(8) == 0;
                }
                Element[] before = (Element[])cells.Clone();
                var puzzle = new TurnBoard(cells, seals, size);
                bool found = puzzle.Scan();
                List<(RuneShape shape, int[] cells)> picked = Picked(cells, size);
                HashSet<int> expected = Union(picked);
                string label = $"trial={trial} size={size} colors={colors}";
                Check(found == (expected.Count > 0), "found " + label);
                Check(puzzle.Removed.Count == expected.Count && expected.SetEquals(puzzle.Removed), "cells " + label);
                Check(cells.SequenceEqual(before), "board kept " + label);
                Check(puzzle.Shapes.Count == picked.Count && puzzle.Elements.Count == picked.Count &&
                    picked.Select(p => $"{p.shape} {cells[p.cells[0]]}").OrderBy(x => x).SequenceEqual(
                        puzzle.Shapes.Select((s, i) => $"{s} {puzzle.Elements[i]}").OrderBy(x => x)), "shapes " + label);
                matched += expected.Count > 0 ? 1 : 0;
            }
            Check(matched > 10000, "coverage " + matched);
        }

        // T3 카빈의 스킬은 매치와 별개로 룬 1개를 더 없앤다. 그 밖의 칸은 매치 칸과 같아야 한다.
        private static void SkillRemovals()
        {
            int extra = 0;
            for (int seed = 1; seed <= 400; seed++)
            {
                TurnWeapon[] weapons = Enumerable.Range(0, 6)
                    .Select(_ => new TurnWeapon(30, Element.Fire, 5)).ToArray();
                TurnBattle b = TurnBattle.Create(seed, seed % 4, 1, TurnFight.Normal, 100, 100, weapons,
                    new[] { 0, 1, 2, 3, 4 }, 0, false);
                b.Enemies = new[]
                {
                    new TurnEnemy { Name = "표적", Hp = 1000000, MaxHp = 1000000, BaseSpeed = 5, Ready = 3 }
                };
                for (int move = 0; move < 8 && b.Swap(b.HintA, b.HintB); move++)
                {
                    var removed = new HashSet<int>();
                    foreach (TurnEvent step in b.Events)
                    {
                        if (step.Kind == TurnEventKind.Match)
                        {
                            HashSet<int> expected = Union(Picked(step.Board, b.Size));
                            Check(expected.SetEquals(step.Cells), $"match seed={seed} move={move}");
                            removed = expected;
                        }
                        else if (step.Kind == TurnEventKind.Skill && step.Cells != null)
                        {
                            Check(step.Cells.Length == 1 && removed.Add(step.Cells[0]), $"skill seed={seed}");
                            extra++;
                        }
                        else if (step.Kind == TurnEventKind.Fall)
                        {
                            Check(removed.SetEquals(step.Cells), $"fall seed={seed} move={move}");
                        }
                    }
                }
            }
            Check(extra > 0, "skill coverage");
        }

        private static HashSet<int> Union(List<(RuneShape shape, int[] cells)> picked)
        {
            return new HashSet<int>(picked.SelectMany(p => p.cells));
        }

        // 후보를 모두 만든 뒤, 남은 것 중 가장 앞서는 하나를 고르고 겹치는 것을 지우기를 반복한다.
        private static List<(RuneShape shape, int[] cells)> Picked(Element[] cells, int size)
        {
            var rows = new List<int[]>();
            var columns = new List<int[]>();
            for (int line = 0; line < size; line++)
            {
                Runs(cells, Enumerable.Range(0, size).Select(x => line * size + x), rows);
                Runs(cells, Enumerable.Range(0, size).Select(y => y * size + line), columns);
            }
            var left = new List<(RuneShape shape, int[] cells)>();
            foreach (int[] run in rows.Concat(columns))
            {
                left.Add((run.Length >= 5 ? RuneShape.Long : run.Length == 4 ? RuneShape.Four : RuneShape.Three, run));
            }
            foreach (int[] row in rows)
            {
                foreach (int[] column in columns)
                {
                    foreach (int cross in row.Intersect(column))
                    {
                        bool end = (cross == row.First() || cross == row.Last()) &&
                            (cross == column.First() || cross == column.Last());
                        left.Add((end ? RuneShape.Elbow : RuneShape.Tee, row.Union(column).OrderBy(i => i).ToArray()));
                    }
                }
            }
            for (int i = 0; i < cells.Length; i++)
            {
                if (i % size == size - 1 || i / size == size - 1)
                {
                    continue;
                }
                int[] square = { i, i + 1, i + size, i + size + 1 };
                bool Held(List<int[]> lines, int a, int b) => lines.Any(run => run.Contains(a) && run.Contains(b));
                bool twoLines = (Held(rows, i, i + 1) && Held(rows, i + size, i + size + 1)) ||
                    (Held(columns, i, i + size) && Held(columns, i + 1, i + size + 1));
                if (!twoLines && square.All(j => cells[j] == cells[i]))
                {
                    left.Add((RuneShape.Square, square));
                }
            }
            var picked = new List<(RuneShape shape, int[] cells)>();
            while (left.Count > 0)
            {
                var best = left.OrderByDescending(p => p.shape)
                    .ThenBy(p => string.Join(",", p.cells.Select(i => i.ToString("D2")))).First();
                picked.Add(best);
                left.RemoveAll(p => p.cells.Intersect(best.cells).Any());
            }
            return picked;
        }

        private static void Runs(Element[] cells, IEnumerable<int> line, List<int[]> runs)
        {
            var run = new List<int>();
            foreach (int i in line.Append(-1))
            {
                if (run.Count > 0 && (i < 0 || cells[i] != cells[run[0]]))
                {
                    if (run.Count >= 3)
                    {
                        runs.Add(run.ToArray());
                    }
                    run.Clear();
                }
                run.Add(i);
            }
        }

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                throw new InvalidOperationException(name);
            }
        }
    }
}
