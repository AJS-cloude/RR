using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    /// <summary>항구 상점. 보석으로 강화 재료와 희귀 이하 장비를 판다. RR-PORTSHOP-1224이며 수치는 시험값이다.</summary>
    public sealed partial class Voyage
    {
        public const int PortItems = 3;
        public const int PortAdLimit = 3;
        public const int MaterialPack = 20;
        public const int MaterialPackCost = 20;
        public const int MaterialPackLimit = 2;
        private const int DayLimit = 1_000_000;
        private static readonly int[] PortPrices = { 15, 30, 60 };

        // 이전 저장에는 없어 0과 빈 목록으로 읽고, 상점을 처음 열 때 채운다.
        // 마지막으로 상품을 바꾼 날. 화면이 기기 날짜로 센 일수를 넘긴다.
        public int PortDay;
        // 진열을 바꿀 때마다 오른다. 구매 요청이 지금 진열에 대한 것인지 확인하는 번호로도 쓴다.
        public int PortStockId;
        public List<Outfit> PortGear = new List<Outfit>();
        public bool[] PortSold = new bool[PortItems];
        public int PortPacks;
        public int PortAdsUsed;

        public bool PortOpen => TutorialDone && Phase == VoyagePhase.Port;
        public static int PortPrice(Outfit gear) => PortPrices[gear.Grade];
        public bool CanPortAd => PortOpen && PortStockId > 0 && PortAdsUsed < PortAdLimit;

        /// <summary>
        /// 상점을 연다. 날이 바뀌었으면 상품과 구매 한도를 새로 채우고 true를 돌려준다. 이때만 저장하면 된다.
        /// 날짜를 앞당기는 것은 서버 없이 막을 수 없지만 상품이 유료라 공짜로 얻는 것은 없다.
        /// </summary>
        public bool OpenPortShop(int today)
        {
            if (!PortOpen || PendingAd != 0 || today <= 0 || today > DayLimit || today == PortDay)
            {
                return false;
            }
            if (today < PortDay)
            {
                // 하루 차이는 시간대 이동일 수 있어 그대로 둔다. 잘못 맞춘 먼 날짜는 기준만 되돌려 상점이 멈추지 않게 한다.
                if (today == PortDay - 1)
                {
                    return false;
                }
                PortDay = today;
                return Commit();
            }
            PortDay = today;
            PortPacks = 0;
            PortAdsUsed = 0;
            DrawPortGear();
            PortRunesBought = 0;
            PortRuneSold = false;
            DrawPortRune();
            return Commit();
        }

        // 항해와 강화가 쓰는 난수를 건드리지 않아, 상점을 열거나 사도 다음 강화 결과가 달라지지 않는다.
        private void DrawPortGear()
        {
            PortStockId++;
            int kept = RandomState;
            RandomState = unchecked((int)((uint)Seed * 0x9E3779B9u ^ (uint)PortStockId * 0xC2B2AE35u));
            // 가까운 번호끼리 첫 값이 비슷하지 않게 몇 번 섞는다.
            for (int i = 0; i < 3; i++)
            {
                Draw(1);
            }
            PortGear.Clear();
            int socketState = RandomState ^ RuneSalt;
            // 다섯 부위 중 서로 다른 세 부위를 진열한다.
            int[] slots = { 0, 1, 2, 3, 4 };
            for (int i = 0; i < PortItems; i++)
            {
                int pick = i + Draw(slots.Length - i);
                (slots[i], slots[pick]) = (slots[pick], slots[i]);
                int roll = Draw(100);
                Outfit gear = DrawOutfit(slots[i], roll < 60 ? 0 : roll < 90 ? 1 : 2);
                gear.Sockets = new RuneSockets(RuneRules.RollGearSockets(gear.Slot, gear.Grade, ref socketState));
                PortGear.Add(gear);
            }
            PortSold = new bool[PortItems];
            RandomState = kept;
        }

        public bool CanBuyPortGear(int slot) => PortOpen && PendingAd == 0 && slot >= 0 && slot < PortGear.Count &&
            !PortSold[slot] && Coins >= PortPrice(PortGear[slot]);

        public bool CanBuyMaterials => PortOpen && PendingAd == 0 && PortStockId > 0 && PortPacks < MaterialPackLimit &&
            Coins >= MaterialPackCost && Materials <= WealthLimit - MaterialPack;

        /// <summary>stockId는 확인 화면을 열 때의 진열 번호다. 그 사이 상품이 바뀌었으면 거부한다.</summary>
        public bool BuyPortGear(int stockId, int slot)
        {
            if (stockId != PortStockId || !CanBuyPortGear(slot))
            {
                return false;
            }
            Outfit gear = PortGear[slot];
            Coins -= PortPrice(gear);
            PortSold[slot] = true;
            Outfit bought = CopyGear(gear);
            bought.Locked = new bool[bought.Options.Length];
            Inventory.Add(bought);
            return Commit();
        }

        /// <summary>bought는 확인 화면을 열 때까지 산 묶음 수다. 같은 요청이 두 번 오면 두 번째를 거부한다.</summary>
        public bool BuyMaterials(int stockId, int bought)
        {
            if (stockId != PortStockId || bought != PortPacks || !CanBuyMaterials)
            {
                return false;
            }
            Coins -= MaterialPackCost;
            Materials += MaterialPack;
            PortPacks++;
            return Commit();
        }

        private bool ValidPort()
        {
            return PortDay >= 0 && PortDay <= DayLimit && PortStockId >= 0 && PortStockId <= CounterLimit &&
                (uint)PortPacks <= MaterialPackLimit && (uint)PortAdsUsed <= PortAdLimit &&
                PortSold?.Length == PortItems && PortGear != null &&
                (uint)PortRunesBought <= PortRuneLimit &&
                (uint)PortRune <= RuneRules.CodeCount && (PortRune == 0 || RuneRules.TierOf(PortRune - 1) <= 2) &&
                PortGear.Count == (PortStockId == 0 ? 0 : PortItems) &&
                PortGear.TrueForAll(gear => ValidGear(gear) && EmptySockets(gear) && !gear.Granted &&
                    gear.Grade < PortPrices.Length &&
                    PortGear.FindIndex(other => other?.Slot == gear.Slot) == PortGear.IndexOf(gear));
        }

        // 상점 값만 어긋난 기록은 상점만 비우고 나머지 진행을 살린다.
        private void FitPort()
        {
            if (ValidPort())
            {
                return;
            }
            PortDay = 0;
            PortStockId = 0;
            PortGear = new List<Outfit>();
            PortSold = new bool[PortItems];
            PortPacks = 0;
            PortAdsUsed = 0;
            PortRune = 0;
            PortRuneSold = false;
            PortRunesBought = 0;
            // 비운 상점을 기다리는 광고가 남으면 기록 전체가 거부된다.
            if (Phase == VoyagePhase.Port)
            {
                PendingAd = 0;
            }
        }
    }
}
