using System;

namespace Subcom.Realtime
{
    public enum NodeKind
    {
        Battle, Elite, Shop, Rest, Bonus, Boss
    }

    /// <summary>각 층의 세 경로를 7열에 배치합니다. 다음 층 연결은 비트로 저장합니다.</summary>
    public sealed class RunMap
    {
        public readonly NodeKind[] Nodes = new NodeKind[28];
        public readonly int[] Columns = new int[28];
        public readonly int[] Links = new int[27];

        public RunMap(int seed)
        {
            var random = new Random(seed);
            for (int row = 0; row < 9; row++)
            {
                int direction = random.Next(2);
                for (int lane = 0; lane < 3; lane++)
                {
                    int i = row * 3 + lane;
                    Columns[i] = lane * 2 + random.Next(2) + (lane == 2 ? 1 : 0);
                    int other = lane == 1 ? direction * 2 : 1;
                    Links[i] = row == 8 ? 1 : (1 << lane) | (1 << other);
                }
            }

            Columns[27] = 3;
            Nodes[27] = NodeKind.Boss;
            // 4·6·8층에 특수 노드를 보장하고 인접 층의 동일 특수 노드를 제한합니다.
            int bonusLane = random.Next(3);
            for (int row = 2; row < 9; row++)
            {
                int forced = random.Next(3);
                for (int lane = 0; lane < 3; lane++)
                {
                    int i = 3 * row + lane;
                    if (row == 8)
                    {
                        Nodes[i] = NodeKind.Shop;
                        continue;
                    }

                    if (lane == forced && row == 2)
                    {
                        Nodes[i] = NodeKind.Rest;
                        continue;
                    }

                    if (row == 2 && lane == (forced + 1 + bonusLane % 2) % 3)
                    {
                        Nodes[i] = NodeKind.Bonus;
                        continue;
                    }

                    if (row % 2 == 1 && lane == forced)
                    {
                        Nodes[i] = NodeKind.Elite;
                        continue;
                    }

                    int roll = random.Next(100);
                    NodeKind kind = NodeKind.Battle;
                    if (roll < 8)
                    {
                        kind = NodeKind.Bonus;
                    }
                    else if (roll < 20)
                    {
                        kind = NodeKind.Rest;
                    }
                    else if (roll < 45 && row >= 4 && row < 7)
                    {
                        kind = NodeKind.Shop;
                    }
                    else if (roll >= 45 && roll < 65 && row % 2 == 1)
                    {
                        kind = NodeKind.Elite;
                    }

                    for (int parent = i - lane - 3; parent < i - lane; parent++)
                    {
                        if ((Links[parent] & (1 << lane)) != 0 && Nodes[parent] == kind)
                        {
                            kind = NodeKind.Battle;
                        }
                    }

                    Nodes[i] = kind;
                }
            }
        }

        public int Reachable(int[] path, int floor, int row)
        {
            if (row < floor)
            {
                return 1 << path[row];
            }

            int mask = floor == 0 ? 7 : Links[(floor - 1) * 3 + path[floor - 1]];
            for (int r = floor; r < row; r++)
            {
                int next = 0;
                for (int lane = 0; lane < 3; lane++)
                {
                    if ((mask & (1 << lane)) != 0)
                    {
                        next |= Links[r * 3 + lane];
                    }
                }

                mask = next;
            }

            return mask;
        }
    }
}
