using System;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        // 회복량, 성과·환산 계수는 1219 §12~16의 미정 시험값이다.
        // 2026-12-22 사용자 결정: 다음 난이도는 현재 난이도를 완주해야 열린다(Settle).
        // 2026-12-21 사용자 결정: 30층 보스의 보상을 확정하면 항해를 완주로 끝내고 정산한다.
        public const int FinalFloor = 30;
        public bool Cleared;
        // 이번 정산이 다음 난이도를 새로 열었는지다. 다음 출항에서 지운다. 이전 저장은 false다.
        public bool OpenedDifficulty;
        public int Performance => Reached / 2 * (Difficulty + 1);
        public bool Active => Phase != VoyagePhase.Port && Phase != VoyagePhase.Result;
        public int Reached;
        // 전투 복구를 거절해도 이미 거래를 마친 기착지로 다시 들어가지 않는다.
        public int Frontier;
        public int Branch;
        public int PreviousBranch;
        public StopKind PreviousStop;
        // 2026-12-23 사용자 결정: 보스 앞에서는 층에 넣지 않는 휴식을 반드시 거친다.
        // 휴식을 마친(들어간) 보스 층이다. 기록이 없는 이전 저장은 0이라 보스 앞 지도에서 휴식을 거친다.
        public int GateFloor;
        public bool RestGate => Phase == VoyagePhase.Map && IsBossFloor(NextFloor) && GateFloor != NextFloor;
        /// <summary>보스 앞 휴식에 들어간 뒤부터 보스에 들어가기 전까지다. 층수는 직전 층 그대로다.</summary>
        public bool BeforeBoss => Active && GateFloor == NextFloor;

        // 동일 저장에서 같은 행동을 복구할 때 보상과 상점 추첨 결과가 달라지지 않는다.
        private int Draw(int count)
        {
            uint n = unchecked((uint)RandomState * 1664525u + 1013904223u);
            RandomState = unchecked((int)n);
            return (int)(((ulong)n * (uint)count) >> 32);
        }

        private bool Commit()
        {
            TransactionId++;
            return true;
        }

        /// <summary>
        /// 출항에 쓸 시드. 1층에 들어가지 않고 정산한 항해가 있으면 그 지도를 다시 쓴다.
        /// 출항과 정산만 되풀이해 유리한 지도를 고르지 못하게 한다.
        /// </summary>
        public int SailSeed(int fresh) => TutorialDone && RunId > 0 && Reached == 0 ? Seed : fresh;

        public bool Start(int seed, int difficulty = 0, int code = 2)
        {
            if (Phase != VoyagePhase.Port || difficulty < 0 || difficulty > UnlockedDifficulty ||
                !Owns(code) || Coins < StartCost(code) ||
                (!TutorialDone && (code != 2 || difficulty != 0)))
            {
                return false;
            }

            // 같은 지도로 다시 나갈 때 난수까지 되감으면 항구 강화와 뽑기의 결과를 되풀이할 수 있다.
            bool sameMap = TutorialDone && RunId > 0 && Reached == 0 && seed == Seed;
            KeepRecord();
            Coins -= StartCost(code);
            RunId++;
            ChartRule = NewChartRule;
            // 첫 항해와 10층 보스를 이기기 전에는 보스가 수문장뿐이다. 필드가 생기기 전의 기록은 도달 층으로 본다.
            RosterRule = TutorialDone && (GateBeaten || BestFloor > SectionFloors) ? 2 : 1;
            RosterSet = NewRosterSet;
            drawnFloor = 0;
            PendingAd = 0;
            LastLoadout = code * RegistryCells + 1;
            MilestoneBonus = 0;
            Seed = seed;
            if (!sameMap)
            {
                RandomState = seed;
                RuneState = seed ^ RuneSalt;
            }
            Difficulty = difficulty;
            Reached = 0;
            Frontier = 0;
            GateFloor = 0;
            Floor = 0;
            CompletedFloor = 0;
            Branch = 0;
            PreviousBranch = 0;
            Stop = StopKind.Normal;
            PreviousStop = Stop;
            Gold = 0;
            Hp = MaxHp;
            Ads = new[] { 3, 3, 3 };
            FillSockets();
            var first = new VoyageWeapon { Code = code, Sockets = new RuneSockets(StartSockets(code)) };
            Weapons.Add(first);
            // 항구에서 정해 둔 보관함 룬을 시작 무기에 끼운다.
            Pouch.RestoreStart(code % 12, first.Sockets);
            MilestoneRunes.Clear();
            Defeated = false;
            Cleared = false;
            OpenedDifficulty = false;
            SettledGold = 0;
            Converted = 0;
            Earned = 0;
            Steps.Clear();
            ToMap();
            return TutorialDone ? Commit() : Enter(0);
        }

        public static bool IsBossFloor(int floor) => floor % 10 == 0;

        public bool Enter(int index)
        {
            if (Phase != VoyagePhase.Map || index < 0 || index >= Routes.Length)
            {
                return false;
            }

            // 층, 지나온 칸, Frontier는 그대로 둔다. 휴식을 마치면 같은 보스 선택지를 다시 낸다.
            // 전투에서 지도로 돌아온 뒤에는 GateFloor가 남아 있어 휴식을 되풀이하지 않는다.
            if (RestGate)
            {
                GateFloor = NextFloor;
                Stop = StopKind.Rest;
                ArriveAtRest();
                return Commit();
            }

            // 층과 칸 종류를 바꾸기 전에 지금 위치에서 이어지는 칸을 정한다.
            int node = NodeOf(index);
            PreviousBranch = Branch;
            PreviousStop = Stop;
            Branch = index;
            Stop = Routes[index];
            Floor = NextFloor;
            Frontier = 0;
            Reached = Math.Max(Reached, Floor);
            BestFloor = Math.Max(BestFloor, Floor);
            KeepRecord();
            Remember(node);

            switch (Stop)
            {
                case StopKind.Shop:
                    OpenShop();
                    break;
                case StopKind.Rest:
                    ArriveAtRest();
                    break;
                case StopKind.Event:
                    Phase = VoyagePhase.Event;
                    break;
                default:
                    Phase = VoyagePhase.Fight;
                    break;
            }
            return Commit();
        }

        private void ArriveAtRest()
        {
            RestBefore = Hp;
            Recover(20 + Bonus(16, 10));
            RestAfter = Hp;
            Phase = VoyagePhase.Rest;
        }

        // 전투 진입부터 승패 확정까지 Runner가 전투 중 변화분을 별도 기록한다.
        // 지도 복귀 시 지나온 상점·휴식 거래와 난이도 해금은 되돌리지 않는다.
        public bool BackToMap()
        {
            if (Phase != VoyagePhase.Fight)
            {
                return false;
            }
            Frontier = Floor - 1;
            Floor = CompletedFloor;
            Stop = PreviousStop;
            Branch = PreviousBranch;
            Phase = VoyagePhase.Map;
            return Commit();
        }

        public bool Win()
        {
            if (Phase != VoyagePhase.Fight || Hp <= 0)
            {
                return false;
            }

            CompletedFloor = Floor;
            GateBeaten |= Stop == StopKind.Boss && Floor == SectionFloors;
            ClearFightEffects();
            Selected = -1;
            Packs.Clear();
            DrawPack();
            Phase = TutorialDone ? VoyagePhase.Reward : VoyagePhase.FirstChoice;
            return Commit();
        }

        public bool ChooseFirst(int code)
        {
            if (Phase != VoyagePhase.FirstChoice || TutorialDone || (code != 0 && code != 10))
            {
                return false;
            }

            AcquireWeapon(code, Weapons.Count);
            GrantStarterRunes();
            TutorialDone = true;
            Phase = VoyagePhase.Reward;
            return Commit();
        }

        private void Recover(int percent)
        {
            Hp = Math.Min(MaxHp, Hp + MaxHp * percent / 100);
        }

        public bool Rest(bool enhance)
        {
            if (Phase != VoyagePhase.Rest)
            {
                return false;
            }
            if (enhance)
            {
                RestPower += 10;
            }
            else
            {
                Recover(30);
            }
            ToMap();
            return Commit();
        }

        public bool UsePotion(int index)
        {
            if ((Phase != VoyagePhase.Shop && Phase != VoyagePhase.Rest) || PendingAd != 0 ||
                index < 0 || index >= Potions.Length || Potions[index] != 0 || Hp >= MaxHp)
            {
                return false;
            }
            Recover(30);
            Potions[index] = -1;
            return Commit();
        }

        public bool Discard(int index)
        {
            if (!Active || Phase == VoyagePhase.Fight || Phase == VoyagePhase.Claim || PendingAd != 0 ||
                index < 0 || index >= Potions.Length || Potions[index] < 0)
            {
                return false;
            }
            Potions[index] = -1;
            return Commit();
        }

        /// <summary>confirmed는 메인 무기를 내리며 획득 룬이 파편 예정이 되는 것을 확인받았는지다.</summary>
        public bool Swap(int a, int b, bool confirmed = false)
        {
            if (!Active || Phase == VoyagePhase.Fight || PendingAd != 0 ||
                a < 0 || b < 0 || a >= Weapons.Count || b >= Weapons.Count || a == b)
            {
                return false;
            }
            FillSockets();
            if ((a == 0 || b == 0) &&
                Pouch.Demote(Weapons[0].Sockets, RuneScene.Voyage, confirmed) != RuneResult.Done)
            {
                return false;
            }
            VoyageWeapon first = Weapons[a];
            Weapons[a] = Weapons[b];
            Weapons[b] = first;
            return Commit();
        }

        public int Conversion(bool defeat)
        {
            // 2026-12-21 사용자 결정: 패배는 잔액의 70%만 환산 대상이다. 환율은 시험값이다.
            int balance = defeat ? (int)((long)Gold * 70 / 100) : Gold;
            return (int)((long)balance * (10 + Difficulty * 2) / 100);
        }

        // 난이도별로 10·20·30층에 처음 닿은 보상. 정산할 때 한 번만 준다. 수치는 시험값이다.
        public const int MilestoneCount = 3;
        public static int MilestoneFloor(int index) => SectionFloors * (index + 1);
        public static int MilestoneGems(int index) => 5 * (index + 1);
        // 도달했어도 정산하기 전에는 받은 것이 아니다.
        public bool MilestonePaid(int index) => (Milestones & MilestoneBit(index)) != 0;
        private int MilestoneBit(int index) => 1 << (Difficulty * MilestoneCount + index);

        /// <summary>지금 항해를 정산하면 더 받는 첫 도달 보석.</summary>
        public int PendingMilestoneGems
        {
            get
            {
                int gems = 0;
                for (int i = 0; Active && i < MilestoneCount; i++)
                {
                    if (Reached >= MilestoneFloor(i) && (Milestones & MilestoneBit(i)) == 0)
                    {
                        gems += MilestoneGems(i);
                    }
                }
                return gems;
            }
        }

        /// <summary>현재 난이도에서 아직 닿지 않은 다음 보상 순서. 남은 것이 없으면 -1이다.</summary>
        public int NextMilestone
        {
            get
            {
                for (int i = 0; i < MilestoneCount; i++)
                {
                    if ((Milestones & MilestoneBit(i)) == 0 && !(Active && Reached >= MilestoneFloor(i)))
                    {
                        return i;
                    }
                }
                return -1;
            }
        }

        public const int DifficultyCount = 4;

        /// <summary>해당 난이도에서 확인할 수 있는 최고 도달 층. 0은 기록 없음이다.</summary>
        public int BestReach(int difficulty)
        {
            int best = DifficultyBest?.Length == DifficultyCount ? DifficultyBest[difficulty] : 0;
            for (int i = 0; i < MilestoneCount; i++)
            {
                if ((Milestones & (1 << (difficulty * MilestoneCount + i))) != 0)
                {
                    best = Math.Max(best, MilestoneFloor(i));
                }
            }
            if (RunId > 0 && difficulty == Difficulty)
            {
                best = Math.Max(best, Reached);
            }
            return best;
        }

        // 30층 도달 보상과 해금은 완주의 증거가 아니다. 2026-12-22 전에는 10층 도달로 열렸다.
        public bool ClearedAt(int difficulty) => (DifficultyClears & (1 << difficulty)) != 0 ||
            (!Active && Cleared && difficulty == Difficulty);

        // 다음 출항이 난이도·도달 층·완주 표시를 덮기 전에도 불러야 한다. 값은 줄이지 않는다.
        private void KeepRecord()
        {
            if (RunId <= 0)
            {
                return;
            }
            if (DifficultyBest?.Length != DifficultyCount)
            {
                DifficultyBest = new int[DifficultyCount];
            }
            DifficultyBest[Difficulty] = BestReach(Difficulty);
            if (ClearedAt(Difficulty))
            {
                DifficultyClears |= 1 << Difficulty;
            }
        }

        public bool Settle(bool defeat)
        {
            // 2026-12-21 사용자 결정: 전투 중에는 자발 정산을 받지 않는다. 패배 정산은 전투에서만 일어난다.
            if (!Active || RunId == SettlementId || defeat != (Phase == VoyagePhase.Fight))
            {
                return false;
            }

            Cleared = !defeat && CompletedFloor >= FinalFloor;
            OpenedDifficulty = Cleared && UnlockedDifficulty == Difficulty && Difficulty < 3;
            if (OpenedDifficulty)
            {
                UnlockedDifficulty++;
            }
            Defeated = defeat;
            SettlementId = RunId;
            Floor = Reached;
            Frontier = 0;
            SettledGold = Gold;
            Converted = Conversion(defeat);
            Earned = Converted + Performance;
            MilestoneBonus = PendingMilestoneGems;
            for (int i = 0; i < MilestoneCount; i++)
            {
                if (Reached >= MilestoneFloor(i))
                {
                    Milestones |= MilestoneBit(i);
                }
            }
            BestFloor = Math.Max(BestFloor, Reached);
            Coins += Earned + MilestoneBonus;
            Gold = 0;
            Fever = 0;
            Hp = 0;
            RestPower = 0;
            ClearFightEffects();
            ShopDeal = 0;
            PendingAd = 0;
            Selected = -1;
            Buying = -1;
            GoldRefreshes = 0;
            Potions = new[] { -1, -1, -1 };
            Relics.Clear();
            RelicHistory.Clear();
            FillSockets();
            // [0]이 메인 무기다. 가방과 항해 무기의 룬이 보관함으로 돌아온다.
            Pouch.Settle(Weapons.ConvertAll(w => w.Sockets));
            GrantMilestoneRunes();
            Weapons.Clear();
            Carried.Clear();
            Stock.Clear();
            Packs.Clear();
            Routes = Array.Empty<StopKind>();
            Steps.Clear();
            Phase = VoyagePhase.Result;
            FinishUpdate();
            KeepRecord();
            return Commit();
        }

        public bool Home()
        {
            if (Phase != VoyagePhase.Result)
            {
                return false;
            }
            Phase = VoyagePhase.Port;
            return Commit();
        }
    }
}
