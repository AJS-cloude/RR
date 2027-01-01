using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>
    /// 룬을 얻는 곳. 전투 보상, 첫 항해, 첫 통과, 항구 상점, 합성과 파편 교환이다.
    /// RR-PLAN-RUNE-1230 7·8절이며 확률·가격·등급은 모두 시험값이다.
    /// </summary>
    public sealed partial class Voyage
    {
        // 기획에 없는 시험값: 항구 상점의 고급 등장 확률(%)과 티어별 보석 값, 10·20·30층 첫 통과 룬의 티어.
        public const int PortRuneAdvancedChance = 25;
        public const int PortRuneLimit = 3;
        private static readonly int[] PortRunePrices = { 10, 30 };
        private static readonly int[] MilestoneRuneTiers = { 2, 3, 3 };

        public static int PortRunePrice(int code) => PortRunePrices[RuneRules.TierOf(code) - 1];

        private int RollElement(ref int state) =>
            (int)RuneRules.Order[RuneRules.Draw(ref state, RuneRules.Order.Length)];

        // 항해가 쓰던 난수(RandomState)는 건드리지 않아 다른 보상의 결과가 달라지지 않는다.
        private void DrawRuneReward(RewardPack pack)
        {
            // 2027-01-01 사용자 결정(A-006): 전투에서는 정예와 보스만 룬을 준다.
            int chance = Stop == StopKind.Boss ? 100 : Stop == StopKind.Elite ? 50 : 0;
            if (RuneRules.Draw(ref RuneState, 100) >= chance)
            {
                return;
            }
            // 마지막 보스는 희귀 이상이다.
            int lowest = Stop == StopKind.Boss && Floor >= FinalFloor ? 3 : 1;
            int tier = RuneRules.RollDropTier(Difficulty, Floor, lowest, ref RuneState);
            int element = RollElement(ref RuneState);
            var rune = new Product
            {
                Kind = ProductKind.Rune, Code = RuneRules.Code((Element)element, tier)
            };
            if (Stop == StopKind.Boss)
            {
                // 서로 다른 원소 두 개 중 하나를 고른다.
                int other = (element + 1 + RuneRules.Draw(ref RuneState, 4)) % 5;
                rune.RuneOther = RuneRules.Code((Element)other, tier) + 1;
            }
            pack.Runes.Add(rune);
        }

        // 원소를 아직 고르지 않았거나 가방이 가득 차면 거짓이며 교체 화면에서 정한다.
        private bool GiveRune(Product rune) => rune.RuneOther == 0 &&
            Pouch.Gain(RuneRules.ElementOf(rune.Code), RuneRules.TierOf(rune.Code), true) != null;

        /// <summary>교체 화면에서 가방에 있는 룬. 순서가 Accept의 번호다.</summary>
        public Rune BagRune(int index)
        {
            foreach (Rune rune in Pouch.Runes)
            {
                if (rune.Place == RunePlace.Bag && index-- == 0)
                {
                    return rune;
                }
            }
            return null;
        }

        // 원소를 고르는 중이면 index 0·1이 후보이고, 아니면 버릴 가방 룬의 순서다.
        private bool AcceptRune(Product rune, int index)
        {
            if (rune.RuneOther > 0)
            {
                if (index > 1)
                {
                    return false;
                }
                rune.Code = index == 0 ? rune.Code : rune.RuneOther - 1;
                rune.RuneOther = 0;
                // 가방에 자리가 없으면 고른 룬을 두고 버릴 룬을 이어서 정한다.
                return GiveRune(rune) ? FinishClaim(true) : Commit();
            }
            if (!GiveRune(rune))
            {
                Rune old = BagRune(index);
                if (old == null || !Pouch.Discard(old.Id, RuneScene.Voyage) || !GiveRune(rune))
                {
                    return false;
                }
            }
            return FinishClaim(true);
        }

        // 첫 항해의 첫 승리. 항구에서 끼워 보도록 항해 획득이 아닌 영구 룬으로 보관함에 넣는다.
        private void GrantStarterRunes()
        {
            Pouch.Grant(Element.Water, 1);
            Pouch.Grant(Element.Lightning, 1);
            StarterRunePending = true;
        }

        /// <summary>세 번째 시작 룬. 화염·바람·대지 중 하나를 항구에서 한 번 고른다.</summary>
        public bool ChooseStarterRune(Element element)
        {
            if (Phase != VoyagePhase.Port || PendingAd != 0 || !StarterRunePending ||
                (element != Element.Fire && element != Element.Wind && element != Element.Earth))
            {
                return false;
            }
            Pouch.Grant(element, 1);
            StarterRunePending = false;
            return Commit();
        }

        // 도달이 아니라 그 층을 이긴 것이 기준이다. 난이도마다 층별로 한 번만 준다.
        private void GrantMilestoneRunes()
        {
            MilestoneRunes.Clear();
            for (int i = 0; i < MilestoneCount; i++)
            {
                if (CompletedFloor >= MilestoneFloor(i) && (RuneMilestones & MilestoneBit(i)) == 0)
                {
                    RuneMilestones |= MilestoneBit(i);
                    Rune rune = Pouch.Grant((Element)RollElement(ref RuneState), MilestoneRuneTiers[i]);
                    MilestoneRunes.Add(RuneRules.Code(rune.Element, rune.Tier));
                }
            }
        }

        // 시드, 날짜, 오늘 산 개수로 정해 다시 열어도 같다. 상점 장비를 바꾸는 광고로는 다시 뽑지 않는다.
        private void DrawPortRune()
        {
            int state = unchecked((int)((uint)Seed * 0x9E3779B9u ^ (uint)PortDay * 0x85EBCA6Bu ^
                (uint)PortRunesBought * 0xC2B2AE35u)) ^ RuneSalt;
            for (int i = 0; i < 3; i++)
            {
                RuneRules.Draw(ref state, 1);
            }
            int tier = RuneRules.Draw(ref state, 100) < PortRuneAdvancedChance ? 2 : 1;
            PortRune = RuneRules.Code((Element)RollElement(ref state), tier) + 1;
        }

        public bool CanBuyPortRune => PortOpen && PendingAd == 0 && PortRune > 0 && !PortRuneSold &&
            Coins >= PortRunePrice(PortRune - 1) && Pouch.Count(RunePlace.Storage) < RunePouch.StorageLimit;

        /// <summary>
        /// stockId와 bought는 확인 화면을 열 때의 진열 번호와 산 개수다. 룬을 사도 진열 번호는 그대로라,
        /// 개수를 함께 봐야 같은 요청이 두 번 왔을 때 다음 룬까지 사지 않는다.
        /// </summary>
        public bool BuyPortRune(int stockId, int bought)
        {
            if (stockId != PortStockId || bought != PortRunesBought || !CanBuyPortRune)
            {
                return false;
            }
            int code = PortRune - 1;
            Coins -= PortRunePrice(code);
            Pouch.Gain(RuneRules.ElementOf(code), RuneRules.TierOf(code), false);
            PortRunesBought++;
            if (PortRunesBought >= PortRuneLimit)
            {
                // 마지막에 산 룬을 품절 카드로 남긴다.
                PortRuneSold = true;
            }
            else
            {
                DrawPortRune();
            }
            return Commit();
        }

        /// <summary>끼우지 않은 같은 원소·티어 5개를 올린다. 항구에서만이며 거부하면 null이다.</summary>
        public Rune MergeRunes(int[] ids)
        {
            if (PendingAd != 0)
            {
                return null;
            }
            // 영웅은 쉬움, 전설은 어려움 30층 완주가 있어야 한다.
            Rune rune = Pouch.Merge(ids, SceneNow, ClearedAt(0), ClearedAt(2), ref Coins, ref RuneState);
            if (rune != null)
            {
                Commit();
            }
            return rune;
        }

        /// <summary>파편을 룬으로 바꾼다. element가 null이면 무작위다.</summary>
        public Rune ExchangeRune(int tier, Element? element)
        {
            if (PendingAd != 0)
            {
                return null;
            }
            Rune rune = Pouch.Exchange(tier, element, SceneNow, ref RuneState);
            if (rune != null)
            {
                Commit();
            }
            return rune;
        }
    }
}
