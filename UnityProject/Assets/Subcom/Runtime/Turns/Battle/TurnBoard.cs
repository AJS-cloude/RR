using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>직선과 네모에 실제로 참여한 타일만 연결한다.</summary>
    internal sealed class TurnBoard
    {
        private readonly Element[] cells;
        private readonly bool[] seals;
        private readonly int size;
        private readonly int[] horizontal;
        private readonly int[] vertical;
        private readonly bool[] square;
        public readonly List<int> Removed = new List<int>();
        public readonly List<RuneShape> Shapes = new List<RuneShape>();
        public readonly List<Element> Elements = new List<Element>();

        public TurnBoard(Element[] cells, bool[] seals, int size)
        {
            this.cells = cells;
            this.seals = seals;
            this.size = size;
            horizontal = new int[cells.Length];
            vertical = new int[cells.Length];
            square = new bool[cells.Length];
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
            Array.Clear(square, 0, cells.Length);
            for (int i = 0; i < cells.Length; i++)
            {
                int x = i % size;
                int y = i / size;
                horizontal[i] = 1 + Count(i, -1, x) + Count(i, 1, size - x - 1);
                vertical[i] = 1 + Count(i, -size, y) + Count(i, size, size - y - 1);
                if (x + 1 < size && y + 1 < size && IsSquare(i))
                {
                    square[i] = square[i + 1] = square[i + size] = square[i + size + 1] = true;
                }
            }
            for (int i = 0; i < cells.Length; i++)
            {
                int head = Removed.Count;
                Add(i, i);
                if (head == Removed.Count)
                {
                    continue;
                }
                RuneShape best = RuneShape.Three;
                for (; head < Removed.Count; head++)
                {
                    int cell = Removed[head];
                    RuneShape shape = Classify(cell);
                    if (shape > best)
                    {
                        best = shape;
                    }
                    Add(cell, cell - 1);
                    Add(cell, cell + 1);
                    Add(cell, cell - size);
                    Add(cell, cell + size);
                }
                Shapes.Add(best);
                Elements.Add(cells[i]);
            }
            return Removed.Count != 0;
        }

        private void Add(int from, int i)
        {
            if (from != i && !Adjacent(from, i))
            {
                return;
            }
            if (cells[from] != cells[i] || horizontal[i] < 0 ||
                (horizontal[i] < 3 && vertical[i] < 3 && !square[i]))
            {
                return;
            }
            horizontal[i] = -horizontal[i];
            Removed.Add(i);
        }

        private RuneShape Classify(int i)
        {
            int h = -horizontal[i];
            int v = vertical[i];
            if (h >= 3 && v >= 3)
            {
                bool middle = (i % size > 0 && i % size < size - 1 &&
                        cells[i] == cells[i - 1] && cells[i] == cells[i + 1]) ||
                    (i >= size && i + size < cells.Length &&
                        cells[i] == cells[i - size] && cells[i] == cells[i + size]);
                return middle ? RuneShape.Tee : RuneShape.Elbow;
            }
            if (Math.Max(h, v) >= 5)
            {
                return RuneShape.Long;
            }
            if (square[i])
            {
                return RuneShape.Square;
            }
            return Math.Max(h, v) == 4 ? RuneShape.Four : RuneShape.Three;
        }
    }
}
