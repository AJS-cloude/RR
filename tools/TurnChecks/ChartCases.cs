using System;
using System.Collections.Generic;
using System.Linq;

namespace Subcom.Turns
{
    // 지도 연결의 상한(규칙 5)과, 이전 규칙의 연결이 바뀌지 않았는지 검사한다.
    public static class ChartCases
    {
        public static void Run()
        {
            int crowded = 0;
            for (int seed = -2000; seed < 8000; seed++)
            {
                for (int first = 1; first <= Voyage.FinalFloor; first += Voyage.SectionFloors)
                {
                    Capped(seed, first);
                    foreach (int rule in new[] { 0, 1, 4 })
                    {
                        SeaSection old = Voyage.Chart(seed, first, rule);
                        Frozen(seed, first, rule, old);
                        crowded += Enumerable.Range(0, Voyage.SectionFloors - 1)
                            .Any(i => Incoming(old, i).Max() > 3) ? 1 : 0;
                    }
                }
            }
            // 상한이 없던 규칙에는 실제로 쏠린 지도가 있어야 검사에 뜻이 있다.
            Check(crowded > 0, "crowded coverage");
        }

        private static void Capped(int seed, int first)
        {
            SeaSection section = Voyage.Chart(seed, first, 5);
            for (int i = 0; i < Voyage.SectionFloors - 1; i++)
            {
                string label = $"seed={seed} floor={first + i}";
                int[][] links = section.Links[i];
                Check(links.Length == section.Stops[i].Length, "links " + label);
                int reached = -1;
                foreach (int[] targets in links)
                {
                    Check(targets.Length >= 1 && targets.Length <= 2, "out " + label);
                    Check(targets[0] >= Math.Max(0, reached) && targets[0] <= reached + 1 &&
                        (targets.Length == 1 || targets[1] == targets[0] + 1), "cross " + label);
                    reached = targets[targets.Length - 1];
                }
                Check(reached == section.Stops[i + 1].Length - 1, "reach " + label);
                Check(Incoming(section, i).All(n => n >= 1 && n <= 3), "incoming " + label);
            }
            // 보스 앞 휴식 줄은 9번째 층의 모든 칸에서 선을 받는다.
            Check(section.Stops[Voyage.SectionFloors - 2].Length <= 3, $"gate seed={seed} first={first}");
        }

        private static int[] Incoming(SeaSection section, int floor)
        {
            var result = new int[section.Stops[floor + 1].Length];
            foreach (int[] targets in section.Links[floor])
            {
                foreach (int target in targets)
                {
                    result[target]++;
                }
            }
            return result;
        }

        // 상한을 넣기 전의 연결 방식을 그대로 옮긴 것이다. 진행 중인 항해의 지도라 바꾸지 않는다.
        private static void Frozen(int seed, int first, int rule, SeaSection section)
        {
            uint state = unchecked((uint)seed * 0x9E3779B9u ^ (uint)first * 0x85EBCA6Bu);
            state = state == 0 ? 1u : state;
            int Roll(int count)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (int)(state % (uint)count);
            }
            int[] middle = { 3, 4, 5, 5, 4, 3 };
            int previous = 0;
            for (int i = 0; i < Voyage.SectionFloors; i++)
            {
                int count;
                if (Voyage.IsBossFloor(first + i))
                {
                    count = 1;
                }
                else if (i == 0)
                {
                    count = first == 1 ? 1 : 1 + Roll(2);
                }
                else if (rule >= 2 && i >= 3)
                {
                    count = middle[i - 3];
                }
                else
                {
                    count = 2 + Roll(Math.Min(Voyage.MaxNodes, previous * 2) - 1);
                }
                string label = $"old seed={seed} floor={first + i} rule={rule}";
                Check(section.Stops[i].Length == count, "count " + label);
                int reached = -1;
                for (int node = 0; node < previous; node++)
                {
                    int left = previous - 1 - node;
                    var options = new List<int[]>();
                    for (int low = Math.Max(0, reached); low <= Math.Min(count - 1, reached + 1); low++)
                    {
                        for (int high = low; high <= Math.Min(count - 1, low + 1); high++)
                        {
                            if (high >= count - 1 - left * 2)
                            {
                                options.Add(low == high ? new[] { low } : new[] { low, high });
                            }
                        }
                    }
                    int[] picked = options[Roll(options.Count)];
                    Check(section.Links[i - 1][node].SequenceEqual(picked), "link " + label);
                    reached = picked[picked.Length - 1];
                }
                previous = count;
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
