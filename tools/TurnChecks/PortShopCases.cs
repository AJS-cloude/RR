using System;
using System.Collections.Generic;
using System.Linq;
using static Subcom.Turns.ProgressCases;

namespace Subcom.Turns
{
    /// <summary>항구 상점의 갱신, 구매, 광고, 저장 검사. 번호는 RR-PORTSHOP-1224의 AC다.</summary>
    public static class PortShopCases
    {
        public static void Run()
        {
            Days();
            Purchases();
            Advertisements();
            RandomOrder();
            Damaged();
            DamagedWhileAd();
            Shares();
        }

        private static Voyage Port(int coins = 500)
        {
            return new Voyage { TutorialDone = true, Coins = coins, Seed = 77, RandomState = 1234 };
        }

        private static string Goods(Voyage run) => string.Join("|", run.PortGear.Select(g =>
            g.Slot + ":" + g.Grade + ":" + string.Join(",", g.Options))) + "#" + run.PortStockId;

        private static void Days()
        {
            Check(!new Voyage().OpenPortShop(100), "첫 승리 전에는 닫혀 있음");
            Check(!NewRun().OpenPortShop(100), "항해 중에는 닫혀 있음");
            Voyage run = Reload(Port());
            Check(run.IsValid() && run.PortGear.Count == 0 && !run.CanBuyMaterials, "이전 저장은 빈 상점");
            Check(run.OpenPortShop(100) && run.PortGear.Count == 3 && run.IsValid(), "첫 진열");
            string goods = Goods(run);
            Check(!run.OpenPortShop(100) && Goods(Reload(run)) == goods, "같은 날과 재시작은 같은 상품");
            Check(run.BuyMaterials(run.PortStockId, 0) && run.BuyPortGear(run.PortStockId, 1), "구매");
            Check(!run.OpenPortShop(99) && run.PortDay == 100, "하루 전은 시간대 이동으로 보고 그대로");
            Check(run.OpenPortShop(90) && run.PortDay == 90 && Goods(run) == goods && run.PortPacks == 1 && run.PortSold[1],
                "날짜를 되돌려도 상품과 한도는 그대로");
            Check(run.OpenPortShop(91) && Goods(run) != goods && run.PortPacks == 0 && !run.PortSold.Contains(true), "다음 날 갱신");
            Check(!run.OpenPortShop(0) && !run.OpenPortShop(int.MaxValue) && run.IsValid(), "이상한 날짜 거부");
        }

        private static void Purchases()
        {
            Voyage run = Port(20);
            run.OpenPortShop(100);
            int stock = run.PortStockId;
            Check(run.BuyMaterials(stock, 0) && run.Coins == 0 && run.Materials == 20 && run.PortPacks == 1, "AC-05 재료");
            run.Coins = 19;
            Check(!run.BuyMaterials(stock, 1) && run.Coins == 19 && run.Materials == 20, "AC-06 보석 부족");
            run.Coins = 500;
            Check(!run.BuyMaterials(stock, 0) && run.BuyMaterials(stock, 1) && !run.BuyMaterials(stock, 2) &&
                run.Coins == 480 && run.Materials == 40, "같은 요청과 한도 초과 거부");

            Check(!run.BuyPortGear(stock + 1, 0) && !run.BuyPortGear(stock, -1) && !run.BuyPortGear(stock, 3), "어긋난 요청 거부");
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3] });
            run.Equipped[0] = 0;
            for (int slot = 0; slot < 3; slot++)
            {
                int price = Voyage.PortPrice(run.PortGear[slot]);
                int coins = run.Coins;
                Check(run.BuyPortGear(stock, slot) && !run.BuyPortGear(stock, slot) && run.Coins == coins - price, "AC-07 장비 1회");
                Check(run.Inventory.Count == slot + 2 && run.Inventory[slot + 1].Slot == run.PortGear[slot].Slot &&
                    run.Equipped[0] == 0, "AC-10 보관함 끝");
                run = Reload(run);
                Check(run.IsValid() && run.PortSold[slot], "구매한 상태 복원");
            }
            string goods = Goods(run);
            Check(run.Reroll(3) && Goods(run) == goods, "산 장비를 바꿔도 진열은 그대로");
            for (int grade = 0; grade < 3; grade++)
            {
                // 장비를 사서 분해한 재료가 같은 보석으로 직접 산 재료보다 적어야 한다.
                Check((5 << grade) * Voyage.MaterialPackCost < Voyage.PortPrice(new Outfit { Grade = grade }) * Voyage.MaterialPack,
                    "AC-14 분해 차익 " + grade);
            }
        }

        private static void Advertisements()
        {
            Voyage run = Port();
            Check(!run.CanAd && run.BeginAd() == 0, "열지 않은 상점의 광고");
            run.OpenPortShop(100);
            run.BuyMaterials(run.PortStockId, 0);
            string goods = Goods(run);
            int id = run.BeginAd();
            Check(id > 0 && !run.CanBuyMaterials && !run.CanBuyPortGear(0) && !run.OpenPortShop(101) && Reload(run).IsValid(), "광고 중 거래 금지");
            Check(run.FinishAd(id, false) && Goods(run) == goods && run.PortAdsUsed == 0, "실패하면 횟수 유지");
            for (int i = 1; i <= 3; i++)
            {
                id = run.BeginAd();
                Check(run.FinishAd(id, true) && !run.FinishAd(id, true) && run.PortAdsUsed == i && run.PortPacks == 1 &&
                    Goods(run) != goods && run.IsValid(), "광고는 장비만 바꿈");
                goods = Goods(run);
            }
            Check(run.BeginAd() == 0 && run.Ads.All(n => n == 3), "하루 3회이고 항해의 횟수와 따로 셈");
            Check(run.OpenPortShop(101) && run.CanAd, "다음 날 다시 채움");
            id = run.BeginAd();
            Check(run.Start(5) && run.PendingAd == 0 && !run.FinishAd(id, true) && run.IsValid(), "출항하면 남은 요청을 버림");
        }

        private static void RandomOrder()
        {
            Voyage plain = Port();
            Voyage buyer = Port();
            buyer.OpenPortShop(100);
            Check(buyer.RandomState == plain.RandomState, "AC-15 열기만 해도 난수가 밀리지 않음");
            buyer.BuyPortGear(buyer.PortStockId, 0);
            buyer.FinishAd(buyer.BeginAd(), true);
            Check(buyer.RandomState == plain.RandomState, "AC-09 구매와 광고도 같음");
        }

        private static void Damaged()
        {
            var breaks = new Action<Voyage>[]
            {
                run => run.PortGear.RemoveAt(0), run => run.PortGear[0].Grade = 4, run => run.PortGear = null,
                run => run.PortSold = new bool[1], run => run.PortPacks = 9, run => run.PortPacks = -1,
                run => run.PortAdsUsed = -5, run => run.PortDay = -1, run => run.PortDay = int.MaxValue,
                run => run.PortStockId = 0, run => run.PortGear[1].Slot = run.PortGear[0].Slot,
                run => run.PortGear[0].Slot = RuneRules.GearSlots
            };
            foreach (Action<Voyage> damage in breaks)
            {
                Voyage run = Port(321);
                run.OpenPortShop(100);
                damage(run);
                Check(!run.IsValid(), "망가진 상점 발견");
                run.FitLimits();
                Check(run.IsValid() && run.Coins == 321 && run.PortGear.Count == 0 && run.OpenPortShop(100), "상점만 비우고 나머지는 유지");
            }
        }

        private static void DamagedWhileAd()
        {
            Voyage run = Port(321);
            run.OpenPortShop(100);
            run.TransactionId = 5;
            run.PendingAd = 5;
            Check(run.IsValid(), "광고 대기 중인 상점");
            run.PortPacks = 9;
            run.FitLimits();
            Check(run.IsValid() && run.PendingAd == 0 && run.Coins == 321, "광고 대기 중에 망가져도 상점만 비움");
        }

        private static void Shares()
        {
            var grades = new int[3];
            var slots = new int[RuneRules.GearSlots];
            var seen = new HashSet<string>();
            Voyage run = Port();
            for (int day = 1; day <= 4000; day++)
            {
                run.OpenPortShop(day);
                seen.Add(Goods(run).Split('#')[0]);
                run.PortGear.ForEach(gear => grades[gear.Grade]++);
                run.PortGear.ForEach(gear => slots[gear.Slot]++);
                Check(run.PortGear.Select(gear => gear.Slot).Distinct().Count() == Voyage.PortItems, "부위가 겹치지 않음");
            }
            Check(slots.All(count => count > 2100 && count < 2700), "부위 비율 " + string.Join(",", slots));
            Check(grades[0] > 6900 && grades[0] < 7500 && grades[1] > 3300 && grades[1] < 3900 && grades[2] > 1000 && grades[2] < 1400,
                "등급 비율 " + string.Join(",", grades));
            Check(seen.Count > 300, "상품이 되풀이되지 않음 " + seen.Count);
        }
    }
}
