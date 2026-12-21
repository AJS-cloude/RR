using System;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        // 해금 층, 회복량, 성과·환산 계수는 1219 §12~16의 미정 시험값이다.
        public const int UnlockFloor = 10;
        // 2026-12-21 사용자 결정: 30층 보스의 보상을 확정하면 항해를 완주로 끝내고 정산한다.
        public const int FinalFloor = 30;
        public bool Cleared;
        public int Performance => Reached / 2 * (Difficulty + 1);
        public bool Active => Phase != VoyagePhase.Port && Phase != VoyagePhase.Result;
        public int Reached;
        // 전투 복구를 거절해도 이미 거래를 마친 기착지로 다시 들어가지 않는다.
        public int Frontier;
        public int Branch;
        public int PreviousBranch;
        public StopKind PreviousStop;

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

        public bool Start(int seed, int difficulty = 0, int code = 2, Element element = Element.Fire)
        {
            if (Phase != VoyagePhase.Port || difficulty < 0 || difficulty > UnlockedDifficulty ||
                !Known(code, element) || Coins < StartCost(code) ||
                (!TutorialDone && (code != 2 || element != Element.Fire || difficulty != 0)))
            {
                return false;
            }

            Coins -= StartCost(code);
            RunId++;
            Seed = seed;
            RandomState = seed;
            Difficulty = difficulty;
            Reached = 0;
            Frontier = 0;
            Floor = 0;
            CompletedFloor = 0;
            Branch = 0;
            PreviousBranch = 0;
            Stop = StopKind.Normal;
            PreviousStop = Stop;
            Gold = 0;
            Hp = MaxHp;
            Ads = new[] { 3, 3, 3 };
            Weapons.Add(new VoyageWeapon { Code = code, Element = element });
            Defeated = false;
            Cleared = false;
            SettledGold = 0;
            Converted = 0;
            Earned = 0;
            ToMap();
            return TutorialDone ? Commit() : Enter(0);
        }

        private void ToMap()
        {
            Phase = VoyagePhase.Map;
            // 층별 분기를 도착한 항로에서 이어 만들고 다음 선택지를 저장한다.
            if (NextFloor % 10 == 0)
            {
                Routes = new[] { StopKind.Boss };
            }
            else if (NextFloor == 1)
            {
                Routes = new[] { StopKind.Normal };
            }
            else
            {
                StopKind[] pool = { StopKind.Elite, StopKind.Shop, StopKind.Rest, StopKind.Special, StopKind.Event };
                int start = (NextFloor + Branch + Draw(pool.Length)) % pool.Length;
                Routes = new[] { StopKind.Normal, pool[start], pool[(start + 1 + Draw(pool.Length - 1)) % pool.Length] };
            }
        }

        public bool Enter(int index)
        {
            if (Phase != VoyagePhase.Map || index < 0 || index >= Routes.Length)
            {
                return false;
            }

            PreviousBranch = Branch;
            PreviousStop = Stop;
            Branch = index;
            Stop = Routes[index];
            Floor = NextFloor;
            Frontier = 0;
            Reached = Math.Max(Reached, Floor);
            if (Floor >= UnlockFloor && UnlockedDifficulty == Difficulty && Difficulty < 3)
            {
                UnlockedDifficulty++;
            }

            switch (Stop)
            {
                case StopKind.Shop:
                    OpenShop();
                    break;
                case StopKind.Rest:
                    RestBefore = Hp;
                    Recover(20);
                    RestAfter = Hp;
                    Phase = VoyagePhase.Rest;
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

            AcquireWeapon(code, code == 10 ? Element.Wind : Element.Water, Weapons.Count);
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

        public int EventCost => MaxHp / 10;

        public bool EventChoice(bool trade)
        {
            if (Phase != VoyagePhase.Event || (trade && Hp <= EventCost))
            {
                return false;
            }
            if (trade)
            {
                Hp -= EventCost;
                Gold += 50;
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

        public bool Swap(int a, int b)
        {
            if (!Active || Phase == VoyagePhase.Fight || PendingAd != 0 ||
                a < 0 || b < 0 || a >= Weapons.Count || b >= Weapons.Count || a == b)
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

        public bool Settle(bool defeat)
        {
            // 2026-12-21 사용자 결정: 전투 중에는 자발 정산을 받지 않는다. 패배 정산은 전투에서만 일어난다.
            if (!Active || RunId == SettlementId || defeat != (Phase == VoyagePhase.Fight))
            {
                return false;
            }

            Cleared = !defeat && CompletedFloor >= FinalFloor;
            Defeated = defeat;
            SettlementId = RunId;
            Floor = Reached;
            Frontier = 0;
            SettledGold = Gold;
            Converted = Conversion(defeat);
            Earned = Converted + Performance;
            Coins += Earned;
            Gold = 0;
            Fever = 0;
            Hp = 0;
            RestPower = 0;
            PendingAd = 0;
            Selected = -1;
            Buying = -1;
            GoldRefreshes = 0;
            Potions = new[] { -1, -1, -1 };
            Relics.Clear();
            RelicHistory.Clear();
            Weapons.Clear();
            Carried.Clear();
            Stock.Clear();
            Packs.Clear();
            Routes = Array.Empty<StopKind>();
            Phase = VoyagePhase.Result;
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
