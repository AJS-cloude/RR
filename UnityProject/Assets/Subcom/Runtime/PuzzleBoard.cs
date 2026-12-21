using System;
using System.Collections.Generic;

namespace Subcom
{
    /// <summary>교환 판정・3매치 탐색·제거·낙하를 담당하는 Unity 비의존 보드입니다.</summary>
    public sealed class PuzzleBoard
    {
        public const int Size = 6;
        public const int Height = 5;
        public const int ColorCount = 5;
        private readonly int[,] cells;
        private readonly Random random;
        private readonly bool squares;
        private long moveId;
        private long rewardId;
        private int cascade;
        public int Width { get; }
        public int Rows { get; }
        public int Colors { get; }
        public event Action<TileClear> Cleared;
        public event Action<TileClear> LineCleared;
        public int this[int x, int y] => cells[x, y];

        public PuzzleBoard(int seed) : this(seed, Size, Height, ColorCount)
        {
        }

        /// <summary>한 수 비교 도해의 8×8 판입니다. 시드는 낙하 보충부터 사용합니다.</summary>
        public static PuzzleBoard CreateComparison(int seed)
        {
            string[] rows =
            {
                "14302303",
                "04141143",
                "10040224",
                "34201233",
                "12032421",
                "41003033",
                "11422322",
                "23431021"
            };
            var cells = new int[8, 8];
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < rows[y].Length; x++)
                {
                    cells[x, y] = rows[y][x] - '0';
                }
            }

            return new PuzzleBoard(cells, seed, squares: true);
        }

        public PuzzleBoard(int seed, int width, int height, int colorCount = ColorCount, bool squares = false)
        {
            ValidateDimensions(width, height, colorCount);
            Width = width;
            Rows = height;
            Colors = colorCount;
            cells = new int[Width, Rows];
            random = new Random(seed);
            this.squares = squares;
            Shuffle();
        }

        public PuzzleBoard(int[,] initial, int seed, bool squares = false)
        {
            if (initial == null)
            {
                throw new ArgumentNullException(nameof(initial));
            }

            Width = initial.GetLength(0);
            Rows = initial.GetLength(1);
            Colors = ColorCount;
            ValidateDimensions(Width, Rows, Colors);
            cells = (int[,])initial.Clone();
            random = new Random(seed);
            this.squares = squares;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (cells[x, y] < 0 || cells[x, y] >= Colors)
                    {
                        throw new ArgumentException("Invalid color", nameof(initial));
                    }
                }
            }
        }

        private static void ValidateDimensions(int width, int height, int colors)
        {
            if (width < 3 || height < 3 || colors < 3 || colors > ColorCount)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }
        }

        // 기존 모델의 좌표 계약을 유지하고 실제 크기 판정은 Contains로 분리합니다.
        public static bool Inside(int x, int y) => x >= 0 && x < Size && y >= 0 && y < Height;
        public bool Contains(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Rows;

        private void Swap(int sourceX, int sourceY, int targetX, int targetY)
        {
            int previousColor = cells[sourceX, sourceY];
            cells[sourceX, sourceY] = cells[targetX, targetY];
            cells[targetX, targetY] = previousColor;
        }

        /// <summary>인접 교환으로 매치가 생길 때만 확정합니다. 실패하면 원래 배치로 복구합니다.</summary>
        public bool TrySwap(int sourceX, int sourceY, int targetX, int targetY)
        {
            if (!Contains(sourceX, sourceY) || !Contains(targetX, targetY) || Math.Abs(sourceX - targetX) + Math.Abs(sourceY - targetY) != 1 || FindMatches().Count != 0)
            {
                return false;
            }

            Swap(sourceX, sourceY, targetX, targetY);
            var matches = FindMatches();
            if (matches.Contains(sourceY * Width + sourceX) || matches.Contains(targetY * Width + targetX))
            {
                moveId++;
                cascade = 0;
                return true;
            }

            Swap(sourceX, sourceY, targetX, targetY);
            return false;
        }

        private bool IsSquare(int x, int y, int color)
        {
            return squares && x + 1 < Width && y + 1 < Rows &&
                cells[x + 1, y] == color && cells[x, y + 1] == color && cells[x + 1, y + 1] == color;
        }

        // 교차 매치의 중앙 타일을 중복 집계하지 않도록 집합을 사용합니다.
        public List<int> FindMatches()
        {
            var matchedIndices = new HashSet<int>();
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int color = cells[x, y];
                    if (color < 0)
                    {
                        continue;
                    }

                    if (IsSquare(x, y, color))
                    {
                        int index = y * Width + x;
                        matchedIndices.Add(index);
                        matchedIndices.Add(index + 1);
                        matchedIndices.Add(index + Width);
                        matchedIndices.Add(index + Width + 1);
                    }

                    if (x + 2 < Width && cells[x + 1, y] == color && cells[x + 2, y] == color)
                    {
                        int scan = x;
                        while (scan < Width && cells[scan, y] == color)
                        {
                            matchedIndices.Add(y * Width + scan);
                            scan++;
                        }
                    }

                    if (y + 2 < Rows && cells[x, y + 1] == color && cells[x, y + 2] == color)
                    {
                        int scan = y;
                        while (scan < Rows && cells[x, scan] == color)
                        {
                            matchedIndices.Add(scan * Width + x);
                            scan++;
                        }
                    }
                }
            }

            var result = new List<int>(matchedIndices);
            result.Sort();
            return result;
        }

        /// <summary>타일을 제거한 후 같은 색의 연결 그룹별로 보상 이벤트를 한 번씩 보냅니다.</summary>
        public int ClearMatches()
        {
            var matches = FindMatches();
            var pending = new HashSet<int>(matches);
            var rewards = new List<TileClear>();
            while (pending.Count > 0)
            {
                int firstIndex = -1;
                foreach (int index in pending)
                {
                    firstIndex = index;
                    break;
                }

                int color = cells[firstIndex % Width, firstIndex / Width], count = 0;
                var pendingCells = new Queue<int>();
                pendingCells.Enqueue(firstIndex);
                pending.Remove(firstIndex);
                while (pendingCells.Count > 0)
                {
                    int index = pendingCells.Dequeue();
                    count++;
                    int x = index % Width, y = index / Width;
                    int[] adjacent =
                    {
                        index - 1,
                        index + 1,
                        index - Width,
                        index + Width
                    };
                    foreach (int neighborIndex in adjacent)
                    {
                        int neighborX = neighborIndex % Width, neighborY = neighborIndex / Width;
                        if (neighborIndex < 0 || !Contains(neighborX, neighborY) || Math.Abs(neighborX - x) + Math.Abs(neighborY - y) != 1)
                        {
                            continue;
                        }

                        if (pending.Contains(neighborIndex) && cells[neighborX, neighborY] == color)
                        {
                            pending.Remove(neighborIndex);
                            pendingCells.Enqueue(neighborIndex);
                        }
                    }
                }

                rewards.Add(new TileClear(color, count));
            }

            foreach (int index in matches)
            {
                cells[index % Width, index / Width] = -1;
            }

            foreach (var reward in rewards)
            {
                Cleared?.Invoke(reward);
            }

            return matches.Count;
        }

        /// <summary>실시간 시험에서는 최대 직선마다 보상하고, 교차 타일은 한 번만 제거합니다.</summary>
        public int ClearMatchLines()
        {
            var matches = FindMatches();
            var rewards = new List<TileClear>();
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int color = cells[x, y];
                    if (color < 0)
                    {
                        continue;
                    }

                    // 사각형과 직선은 별개 보상이며 제거 집합은 공유합니다.
                    if (IsSquare(x, y, color))
                    {
                        rewards.Add(new TileClear(color, 4, MatchShape.Square, moveId, cascade, rewardId++));
                    }

                    if (x == 0 || cells[x - 1, y] != color)
                    {
                        int length = 1;
                        while (x + length < Width && cells[x + length, y] == color)
                        {
                            length++;
                        }

                        if (length >= 3)
                        {
                            rewards.Add(new TileClear(color, length, MatchShape.Line, moveId, cascade, rewardId++));
                        }
                    }

                    if (y == 0 || cells[x, y - 1] != color)
                    {
                        int length = 1;
                        while (y + length < Rows && cells[x, y + length] == color)
                        {
                            length++;
                        }

                        if (length >= 3)
                        {
                            rewards.Add(new TileClear(color, length, MatchShape.Line, moveId, cascade, rewardId++));
                        }
                    }
                }
            }

            foreach (int index in matches)
            {
                cells[index % Width, index / Width] = -1;
            }

            if (matches.Count > 0)
            {
                cascade++;
            }

            foreach (TileClear reward in rewards)
            {
                LineCleared?.Invoke(reward);
            }

            return matches.Count;
        }

        /// <summary>남은 타일 순서를 유지해 아래로 모으고 빈칸을 채웁니다.</summary>
        public List<TileFall> CollapseAndRefill()
        {
            var falls = new List<TileFall>();
            for (int x = 0; x < Width; x++)
            {
                int destinationRow = Rows - 1;
                for (int y = Rows - 1; y >= 0; y--)
                {
                    if (cells[x, y] >= 0)
                    {
                        int color = cells[x, y];
                        cells[x, destinationRow] = color;
                        falls.Add(new TileFall(x, y, destinationRow, color));
                        destinationRow--;
                    }
                }

                int missing = destinationRow + 1;
                while (destinationRow >= 0)
                {
                    int color = random.Next(Colors);
                    cells[x, destinationRow] = color;
                    falls.Add(new TileFall(x, destinationRow - missing, destinationRow, color));
                    destinationRow--;
                }
            }

            return falls;
        }

        public bool TryFindMove(out int sourceIndex, out int targetIndex)
        {
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (x + 1 < Width && WouldSwapMatch(x, y, x + 1, y))
                    {
                        sourceIndex = y * Width + x;
                        targetIndex = sourceIndex + 1;
                        return true;
                    }

                    if (y + 1 < Rows && WouldSwapMatch(x, y, x, y + 1))
                    {
                        sourceIndex = y * Width + x;
                        targetIndex = sourceIndex + Width;
                        return true;
                    }
                }
            }

            sourceIndex = targetIndex = -1;
            return false;
        }

        private bool WouldSwapMatch(int sourceX, int sourceY, int targetX, int targetY)
        {
            Swap(sourceX, sourceY, targetX, targetY);
            var matches = FindMatches();
            Swap(sourceX, sourceY, targetX, targetY);
            return matches.Contains(sourceY * Width + sourceX) || matches.Contains(targetY * Width + targetX);
        }

        public bool HasMove()
        {
            int sourceIndex, targetIndex;
            return TryFindMove(out sourceIndex, out targetIndex);
        }

        /// <summary>안정된 판에서 교환 한 번으로 만들 수 있는 모양을 확인합니다. 난수와 교환 번호는 유지합니다.</summary>
        public void FindAvailableShapes(out bool line, out bool square)
        {
            line = false;
            square = false;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    CheckShapeSwap(x, y, x + 1, y, ref line, ref square);
                    CheckShapeSwap(x, y, x, y + 1, ref line, ref square);
                    if (line && (square || !squares))
                    {
                        return;
                    }
                }
            }
        }

        private void CheckShapeSwap(int x, int y, int tx, int ty, ref bool line, ref bool square)
        {
            if (!Contains(tx, ty) || cells[x, y] == cells[tx, ty])
            {
                return;
            }

            Swap(x, y, tx, ty);
            CheckShapesAt(x, y, ref line, ref square);
            CheckShapesAt(tx, ty, ref line, ref square);
            Swap(x, y, tx, ty);
        }

        private void CheckShapesAt(int x, int y, ref bool line, ref bool square)
        {
            int color = cells[x, y];
            if (!line)
            {
                line = CountNeighbors(x, y, 1, 0) + CountNeighbors(x, y, -1, 0) >= 3 ||
                    CountNeighbors(x, y, 0, 1) + CountNeighbors(x, y, 0, -1) >= 3;
            }

            for (int row = Math.Max(0, y - 1); squares && !square && row <= y; row++)
            {
                for (int col = Math.Max(0, x - 1); col <= x; col++)
                {
                    if (cells[col, row] == color && IsSquare(col, row, color))
                    {
                        square = true;
                        break;
                    }
                }
            }
        }

        private int CountNeighbors(int x, int y, int dx, int dy)
        {
            int length = 0;
            int color = cells[x, y];
            while (Contains(x + dx, y + dy) && cells[x + dx, y + dy] == color)
            {
                length++;
                x += dx;
                y += dy;
            }

            return length;
        }

        public void Shuffle()
        {
            for (int attempt = 0; attempt < 100; attempt++)
            {
                for (int y = 0; y < Rows; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        int color = random.Next(Colors);
                        while ((x >= 2 && cells[x - 1, y] == color && cells[x - 2, y] == color) || (y >= 2 && cells[x, y - 1] == color && cells[x, y - 2] == color))
                        {
                            color = (color + 1) % Colors;
                        }

                        cells[x, y] = color;
                    }
                }

                if (FindMatches().Count == 0 && HasMove())
                {
                    return;
                }
            }

            // 생성 재시도가 소진되면 교환 가능한 고정 배치로 복구합니다.
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    cells[x, y] = (x + y) % Colors;
                }
            }

            cells[0, 0] = 0;
            cells[1, 0] = 1;
            cells[2, 0] = 0;
            cells[1, 1] = 0;
            cells[2, 1] = 1;
        }
    }
}
