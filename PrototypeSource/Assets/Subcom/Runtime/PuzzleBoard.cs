using System;
using System.Collections.Generic;

namespace Subcom
{
    public readonly struct TileClear
    {
        public readonly int Color;
        public readonly int Count;
        public TileClear(int color, int count) { Color = color; Count = count; }
    }

    // Proposal only: tap orthogonally connected groups of at least three.
    // Row zero is the top; no automatic cascades.
    public sealed class PuzzleBoard
    {
        public const int Size = 6;
        public const int ColorCount = 5;
        private readonly int[,] cells = new int[Size, Size];
        private readonly Random random;
        public event Action<TileClear> Cleared;
        public int this[int x, int y] => cells[x, y];

        public PuzzleBoard(int seed)
        {
            random = new Random(seed);
            Shuffle();
        }

        // Deterministic fixtures and future saved-board loading; copies caller data.
        public PuzzleBoard(int[,] initial, int seed)
        {
            if (initial == null || initial.GetLength(0) != Size || initial.GetLength(1) != Size)
                throw new ArgumentException("Expected a 6 x 6 board.");
            random = new Random(seed);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (initial[x, y] < 0 || initial[x, y] >= ColorCount)
                        throw new ArgumentException("Tile color must be 0..4.");
                    cells[x, y] = initial[x, y];
                }
        }

        public void Shuffle()
        {
            // Experimental reroll, not a permutation of existing tiles.
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) cells[x, y] = random.Next(ColorCount);
            EnsureMove();
        }

        public bool TryClear(int x, int y)
        {
            if (!Inside(x, y)) return false;
            List<int> group = Group(x, y);
            if (group.Count < 3) return false;
            int color = cells[x, y];
            foreach (int index in group) cells[index % Size, index / Size] = -1;
            for (int column = 0; column < Size; column++)
            {
                int write = Size - 1;
                for (int row = Size - 1; row >= 0; row--)
                    if (cells[column, row] >= 0) cells[column, write--] = cells[column, row];
                while (write >= 0) cells[column, write--] = random.Next(ColorCount);
            }
            EnsureMove();
            Cleared?.Invoke(new TileClear(color, group.Count));
            return true;
        }

        public bool HasMove()
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++) if (Group(x, y).Count >= 3) return true;
            return false;
        }

        private void EnsureMove()
        {
            if (!HasMove()) cells[1, 0] = cells[2, 0] = cells[0, 0];
        }

        private List<int> Group(int x, int y)
        {
            var result = new List<int>();
            var queue = new Queue<int>();
            var seen = new bool[Size * Size];
            int color = cells[x, y];
            queue.Enqueue(y * Size + x);
            while (queue.Count > 0)
            {
                int index = queue.Dequeue();
                if (seen[index]) continue;
                seen[index] = true;
                int cx = index % Size, cy = index / Size;
                if (cells[cx, cy] != color) continue;
                result.Add(index);
                if (cx > 0) queue.Enqueue(index - 1);
                if (cx < Size - 1) queue.Enqueue(index + 1);
                if (cy > 0) queue.Enqueue(index - Size);
                if (cy < Size - 1) queue.Enqueue(index + Size);
            }
            return result;
        }

        private static bool Inside(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Size;
    }
}
