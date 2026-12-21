using System;

namespace Subcom.Realtime
{
    /// <summary>같은 노드에 다시 들어갈 때 동일한 상품을 생성합니다.</summary>
    public sealed class Market
    {
        public sealed class Offer
        {
            public Gear Weapon;
            public int Relic = -1;
            public int Potion = -1;
            public int Grade;
            public int Price;
            public bool Sold;
            public bool Refreshed;
        }

        public readonly Offer[] Stock;
        private readonly RunProgress run;
        private readonly bool prize;
        public bool FreeUsed { get; private set; }
        public bool Claimed { get; private set; }
        private static readonly int[,] GradeOdds =
        {
            { 50, 80, 94, 99 }, { 35, 65, 86, 97 }, { 25, 55, 79, 95 },
            { 15, 43, 71, 92 }, { 10, 35, 63, 87 }
        };
        private static readonly int[,] TierOdds =
        {
            { 100, 100 }, { 70, 100 }, { 35, 80 }, { 15, 55 }, { 5, 35 }
        };

        private static int Roll(Random random, int[,] odds, int region)
        {
            int result = 0;
            int roll = random.Next(100);
            while (result < odds.GetLength(1) && roll >= odds[region, result])
            {
                result++;
            }

            return result;
        }

        internal Market(RunProgress owner, bool reward, int refreshSeed = 0)
        {
            run = owner;
            prize = reward;
            var random = new Random(run.Seed + run.Stage * 79 + run.Path[run.Floor] + refreshSeed);
            int region = Math.Min(4, run.Region);
            Stock = new Offer[prize ? 3 : 4];
            int first = random.Next(12);
            for (int i = 0; i < Stock.Length; i++)
            {
                int grade = Math.Max(prize ? 1 : 0, Roll(random, GradeOdds, region));
                var offer = new Offer { Grade = grade };
                Stock[i] = offer;
                if (!prize && i < 2)
                {
                    offer.Weapon = new Gear
                    {
                        Code = random.Next(12) + 12 * Roll(random, TierOdds, region),
                        Grade = grade,
                        Element = (Element)random.Next(5)
                    };
                    offer.Weapon.Appraise(run.Region);
                    offer.Price = offer.Weapon.Price;
                }
                else
                {
                    // 특수 보상은 상점 전용 무기를 제외하고 미보유 유물을 우선합니다.
                    bool relic = prize || i == 2;
                    if (relic)
                    {
                        for (int k = 0; k < 12; k++)
                        {
                            int id = (first + k) % 12;
                            if (run.Relics[id] == 0 && !Array.Exists(Stock, o => o != null && o.Relic == id))
                            {
                                offer.Relic = id;
                                break;
                            }
                        }
                    }

                    if (offer.Relic < 0)
                    {
                        offer.Potion = (first + i) % 7;
                    }

                    if (!prize)
                    {
                        offer.Price = RunProgress.Round(Gear.Prices[grade] * (1 + .15 * run.Region) * (offer.Potion >= 0 ? .5 : 1));
                    }
                }
            }
        }

        private bool Available(int index) => !prize && !run.FirstVoyage && run.Market == this && !run.Settled &&
            index >= 0 && index < Stock.Length && !Stock[index].Sold;

        public bool CanRefresh(int index) => Available(index) && !Stock[index].Refreshed;

        public bool CanClaimFree(int index) => Available(index) && !FreeUsed &&
            run.FreePurchases < 3 && Stock[index].Grade <= 2 && CanReceive(Stock[index]);

        private bool CanReceive(Offer item)
        {
            if (item.Weapon != null)
            {
                return run.Equipped < 6 || run.Weapons.Count - run.Equipped < 3;
            }

            return item.Relic >= 0 ? run.Relics[item.Relic] == 0 : run.Potions.Count < 3;
        }

        // 갱신과 무료는 서로 다른 완료 신호만 소비합니다. 취소·실패 시 재화와 한도를 유지합니다.
        public bool Refresh(int index, bool completed)
        {
            if (!completed || !CanRefresh(index))
            {
                return false;
            }

            Stock[index] = new Market(run, false, 104729 * (index + 1)).Stock[index];
            Stock[index].Refreshed = true;
            return true;
        }

        public bool ClaimFree(int index, bool completed)
        {
            if (!completed || !CanClaimFree(index) || !Purchase(index, true))
            {
                return false;
            }

            FreeUsed = true;
            run.FreePurchases++;
            return true;
        }

        public bool Buy(int index) => Purchase(index, false);

        private bool Purchase(int index, bool free)
        {
            if (run.Market != this || run.Settled || Claimed || (prize && !run.Completed) ||
                index < 0 || index >= Stock.Length)
            {
                return false;
            }

            Offer item = Stock[index];
            if (item.Sold || (!free && run.Gold < item.Price) || !CanReceive(item))
            {
                return false;
            }

            if (item.Weapon != null)
            {
                if (run.Equipped < 6)
                {
                    run.Weapons.Insert(run.Equipped++, item.Weapon);
                }
                else if (run.Weapons.Count < 9)
                {
                    run.Weapons.Add(item.Weapon);
                }
                else
                {
                    return false;
                }
            }
            else if (item.Relic >= 0 && run.Relics[item.Relic] == 0)
            {
                run.Relics[item.Relic] = item.Grade + 1;
            }
            else if (item.Potion >= 0 && run.Potions.Count < 3)
            {
                run.Potions.Add(item.Grade * 7 + item.Potion);
            }
            else
            {
                return false;
            }

            if (item.Weapon != null)
            {
                item.Weapon.Free = free;
            }

            if (!free)
            {
                run.SpendGold(item.Price);
            }
            item.Sold = true;
            Claimed = prize;
            return true;
        }

        public bool SkipFullReward()
        {
            if (!prize || !run.Completed || Claimed || run.Market != this ||
                run.Potions.Count < 3 || Array.Exists(Stock, o => o.Relic >= 0))
            {
                return false;
            }

            Claimed = true;
            return true;
        }
    }
}
