using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>매치는 모양 하나만 없앤다. 겹치는 후보 중에서는 높은 모양만 남기고 나머지 칸은 판에 둔다.</summary>
    internal sealed class TurnBoard
    {
        private readonly Element[] cells;
        private readonly bool[] seals;
        private readonly int size;
        public readonly List<int> Removed = new List<int>();
        public readonly List<RuneShape> Shapes = new List<RuneShape>();
        public readonly List<Element> Elements = new List<Element>();

        public TurnBoard(Element[] cells, bool[] seals, int size)
        {
            this.cells = cells;
            this.seals = seals;
            this.size = size;
        }

        public void Exchange(int a, int b)
        {
            Element temp = cells[a];
            cells[a] = cells[b];
            cells[b] = temp;
        }

        public bool Adjacent(int a, int b)
        {
            return a >= 0 && b >= 0 && a < cells.Length && b < cells.Length &&
                Math.Abs(a % size - b % size) + Math.Abs(a / size - b / size) == 1;
        }

        private int Count(int start, int stride, int available)
        {
            int count = 0;
            while (count < available && cells[start + (count + 1) * stride] == cells[start])
            {
                count++;
            }
            return count;
        }

        private bool IsSquare(int i)
        {
            return cells[i] == cells[i + 1] && cells[i] == cells[i + size] &&
                cells[i] == cells[i + size + 1];
        }

        public bool CanPlace(int i)
        {
            int x = i % size;
            int y = i / size;
            return Count(i, -1, x) < 2 && Count(i, -size, y) < 2 &&
                (x == 0 || y == 0 || !IsSquare(i - size - 1));
        }

        private bool MakesMatch(int i, Element? required)
        {
            if (required.HasValue && cells[i] != required.Value)
            {
                return false;
            }
            int x = i % size;
            int y = i / size;
            return Count(i, -1, x) + Count(i, 1, size - x - 1) >= 2 ||
                Count(i, -size, y) + Count(i, size, size - y - 1) >= 2 ||
                (x > 0 && y > 0 && IsSquare(i - size - 1)) ||
                (x + 1 < size && y > 0 && IsSquare(i - size)) ||
                (x > 0 && y + 1 < size && IsSquare(i - 1)) ||
                (x + 1 < size && y + 1 < size && IsSquare(i));
        }

        public bool Find(out int a, out int b, Element? required = null, RuneShape? shape = null)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                if (seals[i])
                {
                    continue;
                }
                for (int direction = 0; direction < 2; direction++)
                {
                    int j = i + (direction == 0 ? 1 : size);
                    if (j >= cells.Length || !Adjacent(i, j) || seals[j] || cells[i] == cells[j])
                    {
                        continue;
                    }
                    Exchange(i, j);
                    bool ok = MakesMatch(i, required) || MakesMatch(j, required);
                    if (ok && shape.HasValue)
                    {
                        Scan();
                        ok = Shapes.Contains(shape.Value);
                    }
                    Exchange(i, j);
                    if (ok)
                    {
                        a = i;
                        b = j;
                        return true;
                    }
                }
            }
            a = -1;
            b = -1;
            return false;
        }

        public bool Scan()
        {
            Removed.Clear();
            Elements.Clear();
            Shapes.Clear();
            List<Candidate> candidates = Candidates();
            candidates.Sort(Compare);
            bool[] taken = new bool[cells.Length];
            foreach (Candidate candidate in candidates)
            {
                if (Array.Exists(candidate.Cells, i => taken[i]))
                {
                    continue;
                }
                foreach (int i in candidate.Cells)
                {
                    taken[i] = true;
                    Removed.Add(i);
                }
                Shapes.Add(candidate.Shape);
                Elements.Add(cells[candidate.Cells[0]]);
            }
            return Removed.Count != 0;
        }

        // 후보: 최대 가로·세로 3칸 이상 줄, 2×2, 한 칸을 공유하는 가로·세로 줄의 합(T자·L자).
        // 두 절반이 서로 다른 평행한 줄에 속한 2×2는 뺀다. 2×3처럼 붙은 두 줄은 직선 두 번이다.
        private List<Candidate> Candidates()
        {
            var result = new List<Candidate>();
            List<Candidate> rows = Lines(1);
            List<Candidate> columns = Lines(size);
            result.AddRange(rows);
            result.AddRange(columns);
            foreach (Candidate row in rows)
            {
                foreach (Candidate column in columns)
                {
                    int cross = row.Cells[0] / size * size + column.Cells[0] % size;
                    int across = Array.IndexOf(row.Cells, cross);
                    int down = Array.IndexOf(column.Cells, cross);
                    if (across < 0 || down < 0)
                    {
                        continue;
                    }
                    // 만나는 칸이 어느 한 줄의 가운데면 T자, 두 줄 모두의 끝이면 L자다.
                    bool middle = (across > 0 && across < row.Cells.Length - 1) ||
                        (down > 0 && down < column.Cells.Length - 1);
                    var joined = new List<int>(row.Cells);
                    foreach (int i in column.Cells)
                    {
                        if (i != cross)
                        {
                            joined.Add(i);
                        }
                    }
                    joined.Sort();
                    result.Add(new Candidate(middle ? RuneShape.Tee : RuneShape.Elbow, joined.ToArray()));
                }
            }
            bool[] inRow = Covered(rows);
            bool[] inColumn = Covered(columns);
            for (int i = 0; i < cells.Length; i++)
            {
                if (i % size + 1 < size && i / size + 1 < size && IsSquare(i) &&
                    !(inRow[i] && inRow[i + size]) && !(inColumn[i] && inColumn[i + 1]))
                {
                    result.Add(new Candidate(RuneShape.Square, new[] { i, i + 1, i + size, i + size + 1 }));
                }
            }
            return result;
        }

        private bool[] Covered(List<Candidate> lines)
        {
            bool[] result = new bool[cells.Length];
            foreach (Candidate line in lines)
            {
                foreach (int i in line.Cells)
                {
                    result[i] = true;
                }
            }
            return result;
        }

        // stride 1은 가로줄, size는 세로줄이다. 각 줄의 첫 칸에서 한 번만 만든다.
        private List<Candidate> Lines(int stride)
        {
            var result = new List<Candidate>();
            for (int i = 0; i < cells.Length; i++)
            {
                int position = stride == 1 ? i % size : i / size;
                if (position > 0 && cells[i - stride] == cells[i])
                {
                    continue;
                }
                int length = 1 + Count(i, stride, size - position - 1);
                if (length < 3)
                {
                    continue;
                }
                int[] line = new int[length];
                for (int j = 0; j < length; j++)
                {
                    line[j] = i + j * stride;
                }
                RuneShape shape = length >= 5 ? RuneShape.Long : length == 4 ? RuneShape.Four : RuneShape.Three;
                result.Add(new Candidate(shape, line));
            }
            return result;
        }

        // 높은 모양이 먼저다. 같으면 낮은 칸 번호부터 차례로 견준다.
        private static int Compare(Candidate a, Candidate b)
        {
            int order = b.Shape.CompareTo(a.Shape);
            for (int i = 0; order == 0 && i < a.Cells.Length && i < b.Cells.Length; i++)
            {
                order = a.Cells[i].CompareTo(b.Cells[i]);
            }
            return order != 0 ? order : b.Cells.Length.CompareTo(a.Cells.Length);
        }

        private readonly struct Candidate
        {
            public readonly RuneShape Shape;
            // 오름차순이다.
            public readonly int[] Cells;

            public Candidate(RuneShape shape, int[] cells)
            {
                Shape = shape;
                Cells = cells;
            }
        }
    }
}
