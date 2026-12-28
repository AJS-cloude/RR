using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    /// <summary>10층 구간 지도 한 장. 배열의 0번이 First층이다.</summary>
    public sealed class SeaSection
    {
        public int First;
        public StopKind[][] Stops;
        // Links[층][칸]은 다음 층에서 이어지는 칸 번호다. 구간 마지막 층은 다음 구간의 첫 층 전체로 이어진다.
        public int[][][] Links;
    }

    public sealed partial class Voyage
    {
        /// <summary>지도 한 장에 보여 주는 층 수. 1~10, 11~20, 21~30층이 각각 한 구간이다.</summary>
        public const int SectionFloors = 10;
        public const int MaxNodes = 5;
        /// <summary>새 항해에 적용하는 지도 규칙 번호. 진행 중인 항해는 저장한 번호의 지도를 그대로 쓴다.</summary>
        public const int NewChartRule = 5;
        /// <summary>규칙 5부터 한 칸에 아래층에서 들어오는 선의 상한.</summary>
        public const int MaxIncoming = 3;
        private const int CappedRule = 5;

        // 규칙 2부터 구간의 4~9번째 층은 칸 수를 고정한다. 규칙 3은 칸 배치가 2와 같고 이벤트와 특수 전투의 종류를 나눈다.
        // 규칙 4는 따뜻한 구름을 더하고, 한 항해에서 만난 이벤트가 모두 나올 때까지 겹치지 않게 한다.
        // 규칙 5는 들어오는 선을 MaxIncoming개로 제한한다. 난수를 쓰는 횟수는 같아 규칙 4 이하의 지도는 그대로다.
        private static readonly int[] MiddleCounts = { 3, 4, 5, 5, 4, 3 };

        // 2026-12-22 사용자 결정의 구간별 상한. 상한은 목표가 아니며 실제 수는 구간마다 무작위로 섞는다.
        public const int MaxShops = 4;
        public const int MaxEvents = 3;
        public const int MaxElites = 4;
        public const int MaxSpecials = 4;

        // 지나온 층에서 들어간 칸 번호. Steps[0]이 1층이며 기록이 없는 층은 -1이다.
        public List<int> Steps = new List<int>();

        [NonSerialized] private SeaSection chart;
        [NonSerialized] private int chartSeed;
        [NonSerialized] private int chartRule;

        public static int SectionStart(int floor) => (floor - 1) / SectionFloors * SectionFloors + 1;

        /// <summary>
        /// 구간 지도는 시드와 구간만으로 정하므로 저장하지 않으며 전투·보상·상점의 난수 순서를 쓰지 않는다.
        /// 생성 방식을 바꾸면 진행 중인 항해의 지도가 달라진다.
        /// </summary>
        public static SeaSection Chart(int seed, int floor, int rule = NewChartRule)
        {
            int first = SectionStart(floor);
            uint state = unchecked((uint)seed * 0x9E3779B9u ^ (uint)first * 0x85EBCA6Bu);
            state = state == 0 ? 1u : state;

            var section = new SeaSection
            {
                First = first,
                Stops = new StopKind[SectionFloors][],
                Links = new int[SectionFloors][][]
            };
            int previous = 0;
            for (int i = 0; i < SectionFloors; i++)
            {
                int count;
                if (IsBossFloor(first + i))
                {
                    count = 1;
                }
                else if (i == 0)
                {
                    // 첫 항해의 1층은 한 칸이다. 뒤 구간은 이전 보스에서 한두 칸으로 갈라진다.
                    count = first == 1 ? 1 : 1 + Roll(ref state, 2);
                }
                else if (rule >= 2 && i >= 3)
                {
                    count = MiddleCounts[i - 3];
                }
                else
                {
                    // 칸마다 두 곳까지만 이어지므로 앞 층의 두 배를 넘길 수 없다.
                    count = 2 + Roll(ref state, Math.Min(MaxNodes, previous * 2) - 1);
                }
                section.Stops[i] = new StopKind[count];
                if (IsBossFloor(first + i))
                {
                    section.Stops[i][0] = StopKind.Boss;
                }
                if (i > 0)
                {
                    section.Links[i - 1] = Connect(ref state, previous, count, rule >= CappedRule);
                }
                previous = count;
            }
            section.Links[SectionFloors - 1] = new[] { Array.Empty<int>() };

            // 휴식은 구간의 3·6·9번째 층에만 한 칸씩 둔다.
            for (int i = 2; i < SectionFloors - 1; i += 3)
            {
                section.Stops[i][Roll(ref state, section.Stops[i].Length)] = StopKind.Rest;
            }
            Mix(ref state, section);
            if (rule >= 1 && first == 1)
            {
                DelayHardStops(section);
            }
            return section;
        }

        // 2·3층의 정예·특수 전투는 4~9층의 일반전 칸과 맞바꾼다. 난수를 더 쓰지 않아 나머지 칸은 그대로다.
        private static void DelayHardStops(SeaSection section)
        {
            for (int i = 1; i <= 2; i++)
            {
                for (int node = 0; node < section.Stops[i].Length; node++)
                {
                    StopKind kind = section.Stops[i][node];
                    if (kind == StopKind.Elite || kind == StopKind.Special)
                    {
                        section.Stops[i][node] = StopKind.Normal;
                        if (!MoveLater(section, kind, true))
                        {
                            MoveLater(section, kind, false);
                        }
                    }
                }
            }
        }

        private static bool MoveLater(SeaSection section, StopKind kind, bool apart)
        {
            for (int i = 3; i < SectionFloors - 1; i++)
            {
                int node = Array.IndexOf(section.Stops[i], StopKind.Normal);
                if (node >= 0 && !(apart && Array.IndexOf(section.Stops[i], kind) >= 0))
                {
                    section.Stops[i][node] = kind;
                    return true;
                }
            }
            return false;
        }

        private static int Roll(ref uint state, int count)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (int)(state % (uint)count);
        }

        // 위쪽 칸의 순서대로 이어지는 범위를 정해 선이 교차하지 않고 모든 칸에 들어오는 길이 있게 한다.
        private static int[][] Connect(ref uint state, int from, int to, bool capped)
        {
            var links = new int[from][];
            int reached = -1;
            // reached 칸에 들어온 선의 수. 뒤의 칸이 함께 쓸 수 있는 곳은 이 칸뿐이다.
            int load = 0;
            for (int i = 0; i < from; i++)
            {
                int left = from - 1 - i;
                var options = new List<int[]>();
                for (int low = Math.Max(0, reached); low <= Math.Min(to - 1, reached + 1); low++)
                {
                    for (int high = low; high <= Math.Min(to - 1, low + 1); high++)
                    {
                        // 남은 칸이 두 곳씩 이어도 끝까지 닿을 수 없는 선택은 버린다.
                        bool open = capped ?
                            !(low == reached && load >= MaxIncoming) &&
                                CanFinish(left, high, high == reached ? load + 1 : 1, to) :
                            high >= to - 1 - left * 2;
                        if (open)
                        {
                            options.Add(low == high ? new[] { low } : new[] { low, high });
                        }
                    }
                }
                links[i] = options[Roll(ref state, options.Count)];
                int top = links[i][links[i].Length - 1];
                load = top == reached ? load + 1 : 1;
                reached = top;
            }
            return links;
        }

        // 남은 left칸이 상한을 지키며 마지막 칸까지 이을 수 있는지 본다. 칸 수가 5 이하라 모두 따라가 본다.
        private static bool CanFinish(int left, int reached, int load, int to)
        {
            if (left == 0)
            {
                return reached == to - 1;
            }
            for (int low = reached; low <= Math.Min(to - 1, reached + 1); low++)
            {
                if (low == reached && load >= MaxIncoming)
                {
                    continue;
                }
                for (int high = low; high <= Math.Min(to - 1, low + 1); high++)
                {
                    if (CanFinish(left - 1, high, high == reached ? load + 1 : 1, to))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // 1과 상한은 드물고 가운데 수가 자주 나온다.
        private static int Amount(ref uint state, int max) => 1 + (Roll(ref state, max * 2 - 2) + 1) / 2;

        // 종류마다 한 칸을 먼저 놓고 나머지는 순서를 섞어, 칸이 모자랄 때 특정 종류만 빠지지 않게 한다.
        private static void Mix(ref uint state, SeaSection section)
        {
            var first = new List<StopKind> { StopKind.Shop, StopKind.Event, StopKind.Elite, StopKind.Special };
            int[] limits = { MaxShops, MaxEvents, MaxElites, MaxSpecials };
            var rest = new List<StopKind>();
            for (int i = 0; i < limits.Length; i++)
            {
                for (int n = Amount(ref state, limits[i]); n > 1; n--)
                {
                    rest.Add(first[i]);
                }
            }
            Shuffle(ref state, first);
            Shuffle(ref state, rest);

            int room = 0;
            for (int i = 1; i < SectionFloors - 1; i++)
            {
                room += section.Stops[i].Length;
            }
            // 일반전이 지도의 바탕으로 남도록 특수한 칸은 절반까지만 놓는다.
            room = Math.Max(first.Count, room / 2);
            first.AddRange(rest);
            for (int i = 0; i < first.Count && i < room; i++)
            {
                Place(ref state, section, first[i]);
            }
        }

        private static void Shuffle(ref uint state, List<StopKind> kinds)
        {
            for (int i = kinds.Count - 1; i > 0; i--)
            {
                int other = Roll(ref state, i + 1);
                (kinds[i], kinds[other]) = (kinds[other], kinds[i]);
            }
        }

        // 첫 층을 제외한 일반전 칸에 놓는다. 한 층에 같은 종류를 겹치지 않고, 가능하면 길로 이어진 칸도 피한다.
        private static void Place(ref uint state, SeaSection section, StopKind kind)
        {
            var open = new List<(int floor, int node)>();
            var apart = new List<(int floor, int node)>();
            for (int i = 1; i < SectionFloors - 1; i++)
            {
                if (Array.IndexOf(section.Stops[i], kind) >= 0)
                {
                    continue;
                }
                for (int node = 0; node < section.Stops[i].Length; node++)
                {
                    if (section.Stops[i][node] != StopKind.Normal)
                    {
                        continue;
                    }
                    open.Add((i, node));
                    if (!Touches(section, i, node, kind))
                    {
                        apart.Add((i, node));
                    }
                }
            }
            List<(int floor, int node)> slots = apart.Count > 0 ? apart : open;
            if (slots.Count > 0)
            {
                (int floor, int node) slot = slots[Roll(ref state, slots.Count)];
                section.Stops[slot.floor][slot.node] = kind;
            }
        }

        private static bool Touches(SeaSection section, int floor, int node, StopKind kind)
        {
            foreach (int next in section.Links[floor][node])
            {
                if (section.Stops[floor + 1][next] == kind)
                {
                    return true;
                }
            }
            for (int i = 0; i < section.Links[floor - 1].Length; i++)
            {
                if (section.Stops[floor - 1][i] == kind && Array.IndexOf(section.Links[floor - 1][i], node) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>해당 층이 속한 구간의 지도. 화면에서 반복해 읽으므로 마지막 한 장을 보관한다.</summary>
        public SeaSection ChartAt(int floor)
        {
            if (chart == null || chartSeed != Seed || chartRule != ChartRule || chart.First != SectionStart(floor))
            {
                chart = Chart(Seed, floor, ChartRule);
                chartSeed = Seed;
                chartRule = ChartRule;
            }
            return chart;
        }

        public StopKind[] MapStops(int floor) => ChartAt(floor).Stops[floor - SectionStart(floor)];

        public int Step(int floor) => floor >= 1 && floor <= Steps.Count ? Steps[floor - 1] : -1;

        /// <summary>해당 층에서 서 있는 칸. 기록이 없는 이전 저장은 들어간 종류의 칸으로 정한다.</summary>
        public int Position(int floor)
        {
            StopKind[] stops = MapStops(floor);
            int step = Step(floor);
            if (step >= 0 && step < stops.Length)
            {
                return step;
            }
            int same = floor == Floor ? Array.IndexOf(stops, Stop) : -1;
            return same >= 0 ? same : stops.Length / 2;
        }

        /// <summary>다음 층에서 연결을 따라 갈 수 있는 칸 번호.</summary>
        public int[] NextNodes()
        {
            int next = NextFloor;
            if (next == SectionStart(next))
            {
                var all = new int[MapStops(next).Length];
                for (int i = 0; i < all.Length; i++)
                {
                    all[i] = i;
                }
                return all;
            }
            int from = Position(next - 1);
            return ChartAt(next - 1).Links[next - 1 - SectionStart(next - 1)][from];
        }

        /// <summary>저장한 선택지가 지금 지도의 연결과 같은지 여부. 이전 방식의 저장은 다를 수 있다.</summary>
        public bool OnChart
        {
            get
            {
                int[] nodes = NextNodes();
                if (Routes.Length != nodes.Length)
                {
                    return false;
                }
                StopKind[] stops = MapStops(NextFloor);
                for (int i = 0; i < nodes.Length; i++)
                {
                    if (Routes[i] != stops[nodes[i]])
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        /// <summary>선택지가 놓이는 다음 층의 칸. 이전 저장의 선택지는 같은 종류의 칸에 대응시킨다.</summary>
        public int NodeOf(int choice)
        {
            if (OnChart)
            {
                return NextNodes()[choice];
            }
            StopKind[] stops = MapStops(NextFloor);
            int same = Array.IndexOf(stops, Routes[choice]);
            return same >= 0 ? same : Math.Min(choice, stops.Length - 1);
        }

        private void Remember(int node)
        {
            while (Steps.Count < Floor)
            {
                Steps.Add(-1);
            }
            Steps[Floor - 1] = node;
        }

        private void ToMap()
        {
            Phase = VoyagePhase.Map;
            int[] nodes = NextNodes();
            StopKind[] stops = MapStops(NextFloor);
            Routes = new StopKind[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                Routes[i] = stops[nodes[i]];
            }
        }
    }
}
