namespace Subcom.Turns
{
    // 준정예·정예·보스의 구성. 저장하지 않고 항해 시드, 층, 지나온 칸으로 다시 계산하며
    // 전투·보상·상점의 난수 순서를 쓰지 않는다. 수치는 시험값(2026-12-28 승인)이다.
    public sealed partial class Voyage
    {
        public const int SemiFirstFloor = 4;
        public const int SemiPercent = 15;
        public const int SemiPerSection = 2;

        // Variety의 칸 번호 중 지도에 없는 것을 뽑기마다 하나씩 쓴다.
        private const int BossDraw = MaxNodes;
        private const int SemiDraw = MaxNodes;
        private const int SemiKindDraw = MaxNodes + 1;

        // 출항할 때 정한다. 0은 이전에 출항한 항해(이전 구성), 1은 보스가 수문장뿐, 2는 보스를 뽑는다.
        public int RosterRule;
        // 10층 보스를 이긴 적이 있다.
        public bool GateBeaten;
        // 출항할 때 정한다. 0은 속성 정예 3종과 폭풍방패의 새 능력이 없던 때 출항한 항해다.
        public int RosterSet;
        public const int NewRosterSet = 1;

        public int EnemyRule => RosterRule == 0 ? 2 : RosterSet == 0 ? 3 : TurnBattle.NewTraits;

        /// <summary>지금 들어와 있는 전투의 특별한 적. 없으면 None이다.</summary>
        public TurnRole FoeRole
        {
            get
            {
                if (!Active || RosterRule == 0)
                {
                    return TurnRole.None;
                }
                switch (Stop)
                {
                    case StopKind.Normal: return SemiAt(Floor);
                    case StopKind.Elite: return EliteFoe();
                    case StopKind.Boss: return BossAt(Floor);
                    default: return TurnRole.None;
                }
            }
        }

        /// <summary>10·20층은 수문장과 폭풍방패가 겹치지 않게 서고 30층은 수문장이다. 수문장은 None이다.</summary>
        public TurnRole BossAt(int floor)
        {
            if (RosterRule < 2 || floor >= FinalFloor)
            {
                return TurnRole.None;
            }
            bool stormFirst = Variety(0, BossDraw, 2) == 1;
            return (floor == SectionFloors) == stormFirst ? TurnRole.StormShield : TurnRole.None;
        }

        public static string BossName(TurnRole role) => role == TurnRole.StormShield ? "폭풍방패" : "수문장";

        /// <summary>
        /// 그 층의 일반전에 서는 준정예. 구간에서 아래층부터 두 층까지만 뽑히므로
        /// 어느 길로 가도 구간당 횟수를 넘지 않고 따로 저장하지 않는다.
        /// </summary>
        public TurnRole SemiAt(int floor)
        {
            if (RosterRule == 0 || !SemiRolled(floor))
            {
                return TurnRole.None;
            }
            int earlier = 0;
            for (int below = SectionStart(floor); below < floor; below++)
            {
                earlier += SemiRolled(below) ? 1 : 0;
            }
            if (earlier >= SemiPerSection)
            {
                return TurnRole.None;
            }
            // 구름선장은 11층부터 선다.
            return floor > SectionFloors && Variety(floor, SemiKindDraw, 2) == 1 ? TurnRole.Captain : TurnRole.Lancer;
        }

        private bool SemiRolled(int floor) =>
            floor >= SemiFirstFloor && !IsBossFloor(floor) && Variety(floor, SemiDraw, 100) < SemiPercent;

        // 구간의 목록을 시드로 섞은 순서에서 이 구간에 지나온 정예 수만큼 뒤의 것. None은 정예 전사다.
        private TurnRole EliteFoe()
        {
            var list = new System.Collections.Generic.List<TurnRole>
            {
                TurnRole.None, TurnRole.ThunderArcher, TurnRole.Lighthouse, TurnRole.DrumMerchant
            };
            if (Floor > SectionFloors)
            {
                list.Add(TurnRole.MossTree);
                list.Add(TurnRole.Jailer);
            }
            // 뒤에 더해야 이전에 출항한 항해의 섞는 순서가 그대로다.
            if (RosterSet >= 1)
            {
                list.Add(TurnRole.LightningKnight);
                list.Add(TurnRole.AshGiant);
                list.Add(TurnRole.RageGeneral);
            }
            TurnRole[] order = list.ToArray();
            uint state = unchecked((uint)Seed * 0x9E3779B9u ^ (uint)SectionStart(Floor) * 0x85EBCA6Bu ^ 0x5F356495u);
            state = state == 0 ? 1u : state;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int other = Roll(ref state, i + 1);
                (order[i], order[other]) = (order[other], order[i]);
            }
            int past = 0;
            for (int floor = SectionStart(Floor); floor < Floor; floor++)
            {
                StopKind[] stops = MapStops(floor);
                int step = Step(floor);
                past += step >= 0 && step < stops.Length && stops[step] == StopKind.Elite ? 1 : 0;
            }
            return order[past % order.Length];
        }
    }
}
