using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Subcom.Realtime;
using static Subcom.Turns.ProgressCases;

namespace Subcom.Turns
{
    /// <summary>룬 모델 검사. 번호는 RR-PLAN-RUNE-1230의 R-AC다.</summary>
    public static class RuneCases
    {
        private static readonly JsonSerializerOptions SaveOptions = new JsonSerializerOptions
        {
            IncludeFields = true,
            IgnoreReadOnlyProperties = true
        };

        public static void Run()
        {
            SocketCounts();
            Limits();
            Sockets();
            Settlement();
            Replacement();
            StartWeapon();
            Exchanges();
            Merges();
            WeaponBonuses();
            GearBonuses();
            MainWeapon();
            Choices();
            SavedSockets();
            VoyageLink();
            WornInVoyage();
            WeaponRunesInBattle();
            ArmorAndCounter();
            OtherRewardsUnchanged();
            Drops();
            StoredRuneRewards();
            RewardRunes();
            Grants();
            PortRunes();
            Workshop();
            BossRuneSteps();
            FinalBossRunes();
            NextRunesAfterReload();
            PortRuneLostSave();
            RunesWaitForAd();
            SwappedMain();
            FragmentsByTier();
            GearPreview();
            BagLimits();
            StartSocketCounts();
        }

        // 지정한 곳의 전투를 이긴 직후의 항해.
        private static Voyage Victory(int runeState, StopKind stop, int floor = 1, int difficulty = 0)
        {
            Voyage run = NewRun();
            run.RuneState = runeState;
            run.Phase = VoyagePhase.Fight;
            run.Stop = stop;
            run.Floor = run.Reached = floor;
            run.Difficulty = difficulty;
            Check(run.Win(), "드롭 검사의 승리");
            return run;
        }

        private static void Drops()
        {
            const int trials = 4000;
            foreach ((StopKind stop, int chance) in new[]
                { (StopKind.Normal, 0), (StopKind.Elite, 50), (StopKind.Special, 0), (StopKind.Boss, 100) })
            {
                int hit = 0;
                for (int i = 0; i < trials; i++)
                {
                    List<Product> runes = Victory(unchecked(i * (int)0x9E3779B1), stop).Packs[0].Runes;
                    hit += runes.Count;
                    Check(runes.All(x => RuneRules.TierOf(x.Code) <= 2 && (x.RuneOther > 0) == (stop == StopKind.Boss) &&
                        (x.RuneOther == 0 || RuneRules.TierOf(x.RuneOther - 1) == RuneRules.TierOf(x.Code) &&
                         RuneRules.ElementOf(x.RuneOther - 1) != RuneRules.ElementOf(x.Code))), "1층 룬의 모양");
                }
                Check(chance == 0 ? hit == 0 : Math.Abs(hit * 100.0 / trials - chance) < 2.5,
                    $"C8-01·02 {stop} 드롭 확률 {hit}");
            }

            var tiers = new int[RuneRules.MaxTier];
            for (int i = 0; i < trials; i++)
            {
                tiers[RuneRules.TierOf(Victory(unchecked(i * (int)0x9E3779B1), StopKind.Boss, 30, 3)
                    .Packs[0].Runes[0].Code) - 1]++;
            }
            Check(tiers[0] == 0 && tiers[1] == 0 && tiers[2] > tiers[3] && tiers[3] > tiers[4] && tiers[4] > 0,
                "30층 보스는 희귀 이상");

            Voyage first = Victory(77, StopKind.Elite);
            Voyage same = Victory(77, StopKind.Elite);
            Voyage other = Victory(78, StopKind.Elite);
            Check(JsonSerializer.Serialize(first.Packs, SaveOptions) == JsonSerializer.Serialize(same.Packs, SaveOptions),
                "시드 재현");
            Check(first.RandomState == other.RandomState && first.Packs[0].Gold == other.Packs[0].Gold,
                "룬 추첨은 다른 보상의 난수를 쓰지 않음");
        }

        // C8-01. 룬을 뺀 뒤에도 같은 시드의 골드·보석·유물·장비·포션은 그대로다. 기대값은 룬이 나오던 a663d9f에서 잰 값이다.
        // 장비와 무기의 룬 칸 수는 룬 난수를 함께 써서 넣지 않는다.
        private static void OtherRewardsUnchanged()
        {
            foreach ((StopKind stop, uint expected) in new[]
                { (StopKind.Normal, 744040534u), (StopKind.Special, 2463557804u) })
            {
                uint sum = 2166136261;
                void Add(int value) => sum = unchecked((sum ^ (uint)value) * 16777619u);
                for (int seed = 1; seed <= 200; seed++)
                {
                    Voyage run = NewRun(seed);
                    Visit(run, stop);
                    Check(run.Win(), "보상 비교의 승리");
                    RewardPack pack = run.Packs[0];
                    Add(pack.Gold);
                    Add(pack.Coins);
                    pack.Relics.ForEach(Add);
                    foreach (Product item in pack.Items)
                    {
                        Add((int)item.Kind);
                        Add(item.Code);
                        Array.ForEach(item.Gear?.Options ?? Array.Empty<int>(), Add);
                    }
                }
                Check(sum == expected, $"C8-01 {stop} 룬 밖의 보상이 달라짐 {sum}");
            }
        }

        // C8-03. 룬이 나오던 때 저장한 일반전·특수전 보상은 그대로 받는다.
        private static void StoredRuneRewards()
        {
            foreach (StopKind stop in new[] { StopKind.Normal, StopKind.Special })
            {
                Voyage run = Victory(77, stop);
                Check(run.Packs[0].Runes.Count == 0, "새 보상에는 룬이 없음");
                run.Packs[0].Relics.Clear();
                run.Packs[0].Items.Clear();
                run.Packs[0].Runes.Add(new Product
                {
                    Kind = ProductKind.Rune, Code = RuneRules.Code(Element.Fire, 2)
                });
                run = Reload(run);
                Check(run.SelectPack(0) && Reload(run).Pouch.Runes.Count(x =>
                    x.Element == Element.Fire && x.Tier == 2 && x.Place == RunePlace.Bag) == 1, $"C8-03 {stop} 저장된 룬");
            }
        }

        // 룬 하나만 든 묶음을 고르기 직전의 항해.
        private static Voyage Offered(Element element, int? other = null, int held = 0)
        {
            Voyage run = NewRun();
            Visit(run, StopKind.Normal);
            Check(run.Win(), "룬 보상의 승리");
            for (int i = 0; i < held; i++)
            {
                run.Pouch.Gain(Element.Earth, 1, true);
            }
            RewardPack pack = run.Packs[0];
            pack.Items.Clear();
            pack.Relics.Clear();
            pack.Runes = new List<Product>
            {
                new Product
                {
                    Kind = ProductKind.Rune, Code = RuneRules.Code(element, 2),
                    RuneOther = other.HasValue ? RuneRules.Code((Element)other.Value, 2) + 1 : 0
                }
            };
            return run;
        }

        private static void RewardRunes()
        {
            Voyage run = Reload(Offered(Element.Fire));
            Check(run.SelectPack(0) && !run.SelectPack(0) && run.Phase == VoyagePhase.Map, "룬 지급");
            run = Reload(run);
            Check(run.Pouch.Runes.Count == 1 && run.Pouch.Runes[0].Gained &&
                run.Pouch.Runes[0].Place == RunePlace.Bag, "중복 지급 없이 가방");

            run = Offered(Element.Fire, (int)Element.Water);
            Check(run.SelectPack(0) && run.Phase == VoyagePhase.Claim && run.Pouch.Runes.Count == 0, "원소 선택 대기");
            run = Reload(run);
            Check(!run.Accept(2) && run.Accept(1) && run.Phase == VoyagePhase.Map && run.Pouch.Runes.Count == 1 &&
                run.Pouch.Runes[0].Element == Element.Water && !run.Accept(1), "둘 중 하나");

            run = Offered(Element.Fire, (int)Element.Water, RunePouch.BagSpare);
            Check(run.SelectPack(0) && run.Accept(0) && run.Phase == VoyagePhase.Claim && run.Pending.RuneOther == 0,
                "고른 뒤 가방 교체 대기");
            run = Reload(run);
            int old = run.BagRune(2).Id;
            Check(!run.Accept(RunePouch.BagSpare) && run.Accept(2) && run.Pouch.Find(old) == null &&
                run.Pouch.Count(RunePlace.Bag) == RunePouch.BagSpare && run.Pouch.Fragments == 0 &&
                run.Phase == VoyagePhase.Map, "가방 교체");
            Reload(run);

            run = Offered(Element.Wind, null, RunePouch.BagSpare);
            Check(run.SelectPack(0) && run.Phase == VoyagePhase.Claim && run.Decline() &&
                run.Pouch.Count(RunePlace.Bag) == RunePouch.BagSpare && run.Phase == VoyagePhase.Map, "룬 포기");
        }

        private static void Grants()
        {
            var run = new Voyage();
            Check(run.Start(9) && run.Win() && run.ChooseFirst(10), "첫 승리");
            Check(run.Pouch.Runes.Select(x => x.Element).SequenceEqual(new[] { Element.Water, Element.Lightning }) &&
                run.Pouch.Runes.All(x => x.Tier == 1 && !x.Gained && x.Place == RunePlace.Storage) &&
                run.StarterRunePending && !run.ChooseStarterRune(Element.Fire), "시작 룬 두 개");
            run = Reload(run);
            Check(run.Settle(false) && run.Home() && !run.ChooseStarterRune(Element.Water) &&
                run.ChooseStarterRune(Element.Fire) && !run.ChooseStarterRune(Element.Wind) &&
                run.Pouch.Runes.Count == 3, "세 번째는 한 번");

            Voyage voyage = NewRun();
            voyage.Floor = voyage.Reached = 10;
            voyage.CompletedFloor = 9;
            Check(voyage.Settle(false) && voyage.MilestoneRunes.Count == 0 && voyage.Home(), "도달만으로는 없음");
            Check(voyage.Start(2), "다시 출항");
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = 20;
            Check(voyage.Settle(false) && !voyage.Settle(false) && voyage.MilestoneRunes.Count == 2 &&
                voyage.Pouch.Runes.Select(x => x.Tier).SequenceEqual(new[] { 2, 3 }), "첫 통과 룬");
            voyage = Reload(voyage);
            Check(voyage.Home() && voyage.Start(3) && voyage.MilestoneRunes.Count == 0, "새 항해에서 안내 초기화");
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = 20;
            Check(voyage.Settle(false) && voyage.MilestoneRunes.Count == 0 && voyage.Pouch.Runes.Count == 2,
                "같은 층은 한 번");
        }

        // 항구 상점의 룬. 하루 세 개를 한 개씩 산다.
        private static void PortRunes()
        {
            const int gems = 200;
            var run = new Voyage { TutorialDone = true, Coins = gems };
            Check(run.OpenPortShop(100) && run.PortRune > 0 && RuneRules.TierOf(run.PortRune - 1) <= 2, "오늘의 룬");
            int rune = run.PortRune;
            int ad = run.BeginAd();
            Check(!run.BuyPortRune(run.PortStockId, 0) && run.FinishAd(ad, true) && run.PortRune == rune &&
                run.PortRunesBought == 0, "광고는 룬 유지");
            run = Reload(run);

            int spent = 0;
            for (int bought = 0; bought < Voyage.PortRuneLimit; bought++)
            {
                rune = run.PortRune;
                spent += Voyage.PortRunePrice(rune - 1);
                Check(run.PortRunesBought == bought && !run.PortRuneSold && run.CanBuyPortRune, $"C8-04 {bought}개 산 뒤");
                Check(!run.BuyPortRune(run.PortStockId - 1, bought) && !run.BuyPortRune(run.PortStockId, bought + 1),
                    "다른 진열이나 다른 개수의 요청");
                Voyage reopened = Reload(run);
                Check(run.BuyPortRune(run.PortStockId, bought) && !run.BuyPortRune(run.PortStockId, bought),
                    "C8-05 연달아 두 번 눌러도 한 번");
                Check(run.Coins == gems - spent && run.Pouch.Runes.Count == bought + 1 &&
                    run.Pouch.Runes[bought].Place == RunePlace.Storage &&
                    RuneRules.Code(run.Pouch.Runes[bought].Element, run.Pouch.Runes[bought].Tier) == rune - 1,
                    "C8-04 진열한 룬을 한 번 지급");
                Check(reopened.PortRune == rune && reopened.BuyPortRune(reopened.PortStockId, bought) &&
                    reopened.PortRune == run.PortRune, "C8-06 다시 열어도 같은 차례");
                run = Reload(run);
                if (bought + 1 < Voyage.PortRuneLimit)
                {
                    rune = run.PortRune;
                    ad = run.BeginAd();
                    Check(run.FinishAd(ad, true) && run.PortRune == rune && run.PortRunesBought == bought + 1,
                        "C8-06 광고로 장비를 바꿔도 룬은 같음");
                }
            }
            Check(run.PortRuneSold && !run.CanBuyPortRune && !run.BuyPortRune(run.PortStockId, Voyage.PortRuneLimit) &&
                run.Coins == gems - spent && run.Pouch.Runes.Count == Voyage.PortRuneLimit, "C8-04 품절");

            foreach (int wrong in new[] { -1, Voyage.PortRuneLimit + 1 })
            {
                Voyage counted = Reload(run);
                counted.PortRunesBought = wrong;
                Check(!counted.IsValid(), "산 개수의 범위");
                counted.FitLimits();
                Check(counted.IsValid() && counted.PortRunesBought == 0 && counted.PortStockId == 0 &&
                    counted.Pouch.Runes.Count == Voyage.PortRuneLimit, "어긋난 개수는 상점만 비움");
            }
            Voyage broken = Reload(run);
            broken.PortRune = 99;
            broken.FitLimits();
            Check(broken.IsValid() && broken.PortRune == 0 && broken.Pouch.Runes.Count == Voyage.PortRuneLimit,
                "어긋난 룬 진열은 상점만 비움");
            Check(!run.OpenPortShop(100) && run.OpenPortShop(101) && !run.PortRuneSold && run.PortRunesBought == 0,
                "C8-04 다음 날 다시 세 개");

            // 하루 한 개였던 기록. 산 개수가 없어 0으로 읽지만 그날은 품절이고 다음 날부터 세 개다.
            Voyage old = Reload(run);
            old.PortRuneSold = true;
            old = Reload(old);
            Check(!old.CanBuyPortRune && !old.BuyPortRune(old.PortStockId, 0) && old.OpenPortShop(102) &&
                old.CanBuyPortRune && old.PortRunesBought == 0, "업데이트한 날의 품절 기록");

            while (run.Pouch.Gain(Element.Fire, 1, false) != null)
            {
            }
            Check(!run.CanBuyPortRune && !run.BuyPortRune(run.PortStockId, 0), "보관함이 가득 참");

            // 첫 번째 룬은 하루 한 개이던 때와 같다. 기대값은 a663d9f에서 잰 값이다.
            int advanced = 0;
            uint sum = 2166136261;
            for (int day = 200; day < 1200; day++)
            {
                run.OpenPortShop(day);
                advanced += RuneRules.TierOf(run.PortRune - 1) - 1;
                sum = unchecked((sum ^ (uint)run.PortRune) * 16777619u);
            }
            Check(Math.Abs(advanced - 10 * Voyage.PortRuneAdvancedChance) < 60, $"고급 등장 {advanced}");
            Check(sum == 4028748163u, $"첫 번째 룬이 달라짐 {sum}");

            // 둘째·셋째도 확률은 같고 첫째를 그대로 되풀이하지 않는다.
            var later = new int[Voyage.PortRuneLimit];
            int repeated = 0;
            for (int day = 200; day < 1200; day++)
            {
                var port = new Voyage { TutorialDone = true, Coins = gems };
                port.OpenPortShop(day);
                int first = port.PortRune;
                for (int i = 1; i < Voyage.PortRuneLimit; i++)
                {
                    Check(port.BuyPortRune(port.PortStockId, i - 1), "둘째·셋째 룬");
                    later[i] += RuneRules.TierOf(port.PortRune - 1) - 1;
                    repeated += port.PortRune == first ? 1 : 0;
                }
            }
            Check(later.Skip(1).All(x => Math.Abs(x - 10 * Voyage.PortRuneAdvancedChance) < 60) && repeated < 400,
                $"둘째·셋째 룬 {string.Join(",", later)} {repeated}");
        }

        // 항구의 합성·교환과 도감.
        private static void Workshop()
        {
            var run = new Voyage { TutorialDone = true, Coins = 100 };
            int[] rare = Five(run.Pouch, Element.Fire, 3);
            Check(run.MergeRunes(rare) == null && run.Coins == 100, "R-AC04 쉬움 미완주");
            run.DifficultyClears = 1;
            Rune hero = run.MergeRunes(rare);
            Check(hero != null && hero.Tier == 4 && run.Coins == 80 && run.Pouch.Runes.Count == 1, "합성");
            run.Pouch.Fragments = 10;
            Check(run.ExchangeRune(1, null) != null && run.Pouch.Fragments == 5, "교환");
            run = Reload(run);
            int codex = run.Pouch.Codex;
            Check((codex & 1 << RuneRules.Code(Element.Fire, 3)) != 0 &&
                (codex & 1 << RuneRules.Code(hero.Element, 4)) != 0 &&
                run.Pouch.Dismantle(hero.Id, RuneScene.Port) && run.Pouch.Codex == codex, "도감은 남음");
            run.Pouch.Fragments = 5;
            Check(run.Start(8) && run.ExchangeRune(1, null) == null && run.MergeRunes(new int[5]) == null,
                "항해 중에는 거부");

            // S5 거래 중복: 같은 요청을 다시 보내도 보석·파편·룬·거래 번호가 그대로다.
            var port = new Voyage { TutorialDone = true, Coins = 100 };
            int[] common = Five(port.Pouch, Element.Water, 1);
            Check(port.MergeRunes(common) != null && port.Coins == 95, "일반 합성");
            port = Reload(port);
            int deals = port.TransactionId;
            Check(port.MergeRunes(common) == null && port.Coins == 95 && port.Pouch.Runes.Count == 1 &&
                port.TransactionId == deals, "쓴 재료로 다시 합성할 수 없음");
            port.Pouch.Fragments = 5;
            Check(port.ExchangeRune(1, null) != null && port.ExchangeRune(1, null) == null &&
                port.Pouch.Fragments == 0 && port.Pouch.Runes.Count == 2 && port.TransactionId == deals + 1,
                "파편은 한 번만 씀");
            port = Reload(port);
            Check(port.Pouch.Runes.Count == 2 && port.Pouch.Runes.TrueForAll(x => x.Place == RunePlace.Storage) &&
                port.Coins == 95, "합성·교환 뒤 복원");
        }

        // S5 중단 복원: 보스 묶음은 유물, 원소, 가방 교체를 차례로 고른다. 단계마다 다시 읽어도 한 번만 받는다.
        private static void BossRuneSteps()
        {
            Voyage run = Victory(77, StopKind.Boss, 10);
            // 10층에서 나오지 않는 티어로 가방을 채워 받은 룬과 구별한다.
            for (int i = 0; i < RunePouch.BagSpare; i++)
            {
                run.Pouch.Gain(Element.Earth, RuneRules.MaxTier, true);
            }
            RewardPack pack = run.Packs[0];
            Check(pack.Relics.Count > 0 && pack.Runes.Count == 1 && pack.Runes[0].RuneOther > 0, "보스 묶음의 유물과 룬");
            int other = pack.Runes[0].RuneOther - 1;
            int gold = run.Gold + pack.Gold;

            run = Reload(run);
            Check(run.SelectPack(0) && run.Phase == VoyagePhase.Relic && run.Gold == gold, "묶음 확정");
            run = Reload(run);
            int deals = run.TransactionId;
            Check(!run.SelectPack(0) && !run.Accept(1) && run.Gold == gold && run.TransactionId == deals,
                "유물을 고르기 전");
            Check(run.ChooseRelic(-1) && run.Phase == VoyagePhase.Claim && run.Pending.Kind == ProductKind.Rune &&
                run.Pending.RuneOther > 0 && run.Pouch.Runes.Count == RunePouch.BagSpare, "원소 선택 대기");
            run = Reload(run);
            Check(!run.ChooseRelic(-1) && run.Accept(1) && run.Phase == VoyagePhase.Claim &&
                run.Pending.Code == other && run.Pending.RuneOther == 0 &&
                run.Pouch.Runes.Count == RunePouch.BagSpare, "원소를 고른 뒤 교체 대기");
            run = Reload(run);
            deals = run.TransactionId;
            Check(run.Accept(0) && !run.Accept(0) && run.Phase == VoyagePhase.Map &&
                run.TransactionId == deals + 1 && run.Gold == gold, "교체는 한 번");
            run = Reload(run);
            Check(run.Pouch.Count(RunePlace.Bag) == RunePouch.BagSpare && run.Pouch.Fragments == 0 &&
                run.Pouch.Runes.Count(x => RuneRules.Code(x.Element, x.Tier) == other && x.Gained) == 1,
                "고른 룬 하나만 가방에");
        }

        // 30층 보스의 룬을 받으면 바로 정산한다. 받은 룬과 첫 통과 룬 셋이 한 번씩 보관함에 남는다.
        private static void FinalBossRunes()
        {
            Voyage run = Victory(77, StopKind.Boss, Voyage.FinalFloor);
            Check(run.SelectPack(0) && run.ChooseRelic(-1) && run.Phase == VoyagePhase.Claim, "마지막 보스의 원소 선택");
            run = Reload(run);
            int code = run.Pending.Code;
            Check(RuneRules.TierOf(code) >= 3 && run.Accept(0) && run.Phase == VoyagePhase.Result && run.Cleared &&
                !run.Accept(0) && !run.Settle(false), "받으면 정산");
            run = Reload(run);
            Check(run.Pouch.Runes.Count == 4 && run.MilestoneRunes.Count == 3 && run.Pouch.Fragments == 0 &&
                run.Pouch.Runes.TrueForAll(x => x.Place == RunePlace.Storage && !x.Gained && !x.Marked) &&
                RuneRules.Code(run.Pouch.Runes[0].Element, run.Pouch.Runes[0].Tier) == code, "룬 넷이 보관함에");
            Check(run.Home() && run.Start(78), "다시 출항");
            run.Floor = run.Reached = run.CompletedFloor = Voyage.FinalFloor;
            Check(run.Settle(false) && run.MilestoneRunes.Count == 0 && Reload(run).Pouch.Runes.Count == 4,
                "첫 통과 룬은 다시 주지 않음");
        }

        // 룬 난수(RuneState)도 저장한다. 다시 열어도 다음 룬이 같아야 원하는 룬이 나올 때까지 되돌릴 수 없다.
        private static void NextRunesAfterReload()
        {
            string Rewards(Voyage run)
            {
                var drawn = new List<string>();
                for (int i = 0; i < 6; i++)
                {
                    Visit(run, StopKind.Elite);
                    Check(run.Win(), "다음 룬의 승리");
                    drawn.Add(string.Join(",", run.Packs[0].Runes.Select(x => x.Code)));
                    Check(run.SelectPack(0) && (run.Phase != VoyagePhase.Relic || run.ChooseRelic(-1)), "묶음 받기");
                    int steps = 0;
                    while (run.Phase == VoyagePhase.Claim)
                    {
                        CheckSteps(ref steps, ClaimLimit, "다음 룬의 보상 반복");
                        Check(run.Pending.Kind == ProductKind.Equipment ? run.Accept(1) : run.Decline(), "보상 정리");
                    }
                }
                return string.Join("/", drawn);
            }

            string Port(Voyage run)
            {
                run.Pouch.Fragments = 30;
                Rune merged = run.MergeRunes(Five(run.Pouch, Element.Water, 1));
                var drawn = new List<Element> { merged.Element };
                for (int i = 0; i < 6; i++)
                {
                    drawn.Add(run.ExchangeRune(1, null).Element);
                }
                return string.Join(",", drawn);
            }

            Voyage voyage = NewRun();
            voyage.RuneState = 77;
            Voyage reopened = Reload(voyage);
            string expected = Rewards(voyage);
            Check(expected.Any(char.IsDigit) && Rewards(reopened) == expected, "다시 읽은 뒤의 보상 룬이 같음");

            var port = new Voyage { TutorialDone = true, Coins = 100, RuneState = 77 };
            reopened = Reload(port);
            expected = Port(port);
            Check(Port(reopened) == expected, "다시 읽은 뒤의 합성·교환 룬이 같음");
        }

        // 룬을 산 뒤의 저장이 실패하고 앱이 꺼지면 사기 전 기록으로 돌아간다. 보석과 룬이 함께 돌아가고 같은 룬을 한 번만 산다.
        // 실제 쓰기 실패와 재시도는 TurnVoyageSceneTests.RuneBoughtDuringFailedSaveIsWrittenOnce가 본다.
        private static void PortRuneLostSave()
        {
            var run = new Voyage { TutorialDone = true, Coins = 100 };
            Check(run.OpenPortShop(100), "룬 진열");
            Voyage saved = Reload(run);
            int rune = run.PortRune;
            Check(run.BuyPortRune(run.PortStockId, 0), "저장하지 못한 구매");
            Check(saved.Coins == 100 && saved.PortRunesBought == 0 && saved.Pouch.Runes.Count == 0 && saved.PortRune == rune,
                "사기 전 기록");
            Check(saved.BuyPortRune(saved.PortStockId, 0) && !saved.BuyPortRune(saved.PortStockId, 0) &&
                JsonSerializer.Serialize(saved, SaveOptions) == JsonSerializer.Serialize(run, SaveOptions),
                "다시 사도 한 번 산 것과 같음");
        }

        // 광고 응답을 기다리는 동안의 룬 거래는 모두 거부하고 아무것도 바꾸지 않는다.
        private static void RunesWaitForAd()
        {
            var port = new Voyage { TutorialDone = true, Coins = 100, StarterRunePending = true };
            port.Pouch.Fragments = 50;
            int[] common = Five(port.Pouch, Element.Water, 1);
            Check(port.OpenPortShop(100), "항구 상점");
            int ad = port.BeginAd();
            string before = JsonSerializer.Serialize(port, SaveOptions);
            Check(ad > 0 && port.MergeRunes(common) == null, "광고 대기 중 합성 거부");
            Check(port.ExchangeRune(1, null) == null && port.ExchangeRune(1, Element.Fire) == null, "광고 대기 중 교환 거부");
            Check(!port.ChooseStarterRune(Element.Fire), "광고 대기 중 시작 룬 거부");
            Check(!port.CanBuyPortRune && !port.BuyPortRune(port.PortStockId, 0), "광고 대기 중 룬 구매 거부");
            Check(JsonSerializer.Serialize(port, SaveOptions) == before && port.IsValid(), "항구의 거부는 기록을 바꾸지 않음");
            Check(port.FinishAd(ad, false) && port.MergeRunes(common) != null && port.ExchangeRune(1, null) != null &&
                port.ChooseStarterRune(Element.Fire) && port.BuyPortRune(port.PortStockId, 0), "광고가 끝나면 가능");

            Voyage run = Offered(Element.Fire);
            run.Weapons.Add(new VoyageWeapon { Code = 2, Sockets = new RuneSockets(1) });
            Rune worn = run.Pouch.Gain(Element.Wind, 1, true);
            Rune held = run.Pouch.Gain(Element.Earth, 1, true);
            Check(run.SocketWeapon(0, 0, worn.Id) == RuneResult.Done, "광고 전 장착");
            ad = run.BeginAd();
            before = JsonSerializer.Serialize(run, SaveOptions);
            Check(ad > 0 && !run.SelectPack(0), "광고 대기 중 룬 묶음 거부");
            Check(run.SocketWeapon(0, 1, held.Id) == RuneResult.Refused && !run.UnsocketWeapon(0, 0),
                "광고 대기 중 무기 룬 거부");
            Check(!run.Swap(0, 1, true), "광고 대기 중 순서 바꾸기 거부");
            Check(JsonSerializer.Serialize(run, SaveOptions) == before && run.IsValid(), "항해의 거부는 기록을 바꾸지 않음");
            Check(run.FinishAd(ad, false) && run.SelectPack(0) && run.Pouch.Runes.Count == 3, "광고가 끝나면 지급");
        }

        // R-AC16 순서 바꾸기. 표시된 룬은 빼도 파편이 되고, 다시 메인에 올린 채 정산하면 가진다.
        private static void SwappedMain()
        {
            Voyage Swapped(out Rune rune)
            {
                Voyage run = NewRun();
                run.Registered[5] = true;
                run.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
                run.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
                Rune gained = run.Pouch.Gain(Element.Fire, 2, true);
                Check(run.SocketWeapon(0, 0, gained.Id) == RuneResult.Done, "메인에 끼움");
                Check(run.Pouch.DemotedRunes(run.Weapons[0].Sockets).SequenceEqual(new[] { gained }), "잃을 수 있는 룬");
                Check(!run.SwapNeedsConfirm(1, 2) && run.SwapNeedsConfirm(0, 2) && run.SwapNeedsConfirm(2, 0),
                    "메인이 내려갈 때만 확인");
                string before = JsonSerializer.Serialize(run, SaveOptions);
                Check(!run.Swap(2, 0) && JsonSerializer.Serialize(run, SaveOptions) == before, "확인 전에는 그대로");
                Check(run.Swap(2, 0, true) && gained.Marked && !run.SwapNeedsConfirm(0, 2), "확인하면 파편 예정");
                run = Reload(run);
                rune = run.Pouch.Find(gained.Id);
                return run;
            }

            Voyage pulled = Swapped(out Rune loose);
            Check(pulled.UnsocketWeapon(2, 0) && loose.Marked && loose.Place == RunePlace.Bag, "빼도 표시는 남음");
            Check(pulled.Settle(false) && pulled.Pouch.Find(loose.Id) == null &&
                pulled.Pouch.Fragments == RunePouch.FragmentValue(2), "R-AC16 빼고 정산하면 파편");

            Voyage back = Swapped(out Rune kept);
            Check(back.Swap(0, 2) && back.Settle(false) && back.Pouch.Fragments == 0 &&
                kept.Place == RunePlace.Storage && !kept.Marked && !kept.Gained, "R-AC16 다시 메인에 두면 보유");
        }

        // C7-04. 보조 무기에 끼운 획득 룬은 정산에서 티어의 파편 값이 되고 다시 켜도 같다.
        private static void FragmentsByTier()
        {
            var expected = new[] { 1, 5, 25, 75, 225 };
            for (int tier = 1; tier <= RuneRules.MaxTier; tier++)
            {
                Voyage run = NewRun();
                run.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
                Rune gained = run.Pouch.Gain(Element.Fire, tier, true);
                Check(run.SocketWeapon(1, 0, gained.Id) == RuneResult.NeedsConfirm &&
                    run.SocketWeapon(1, 0, gained.Id, true) == RuneResult.Done, "보조 무기에 끼움");
                Check(run.Settle(false) && !run.Settle(false) &&
                    Reload(run).Pouch.Fragments == expected[tier - 1], $"C7-04 T{tier} 파편 {run.Pouch.Fragments}");
            }
        }

        // R-AC10. 장비 미리보기는 실제로 바꾼 결과와 같고(자동으로 켜지는 짝·공명 포함) 기록을 바꾸지 않는다.
        private static void GearPreview()
        {
            string Values(RuneGearBonus bonus) => JsonSerializer.Serialize(bonus, SaveOptions);

            var run = new Voyage { TutorialDone = true };
            for (int slot = 0; slot < RuneRules.GearSlots; slot++)
            {
                run.Inventory.Add(new Outfit { Slot = slot, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3],
                    Sockets = new RuneSockets(3) });
                Check(run.Equip(slot), "착용");
            }
            var order = new[] { Element.Water, Element.Lightning, Element.Water, Element.Water, Element.Fire,
                Element.Wind, Element.Earth, Element.Water, Element.Fire, Element.Lightning };
            bool paired = false;
            bool resonated = false;
            for (int i = 0; i < order.Length; i++)
            {
                Rune rune = run.Pouch.Gain(order[i], i % RuneRules.MaxTier + 1, false);
                int item = i % RuneRules.GearSlots;
                int index = i / RuneRules.GearSlots;
                string before = JsonSerializer.Serialize(run, SaveOptions);
                int pairs = run.WornBonus.Pairs.Count;
                bool resonance = run.WornBonus.Resonance.HasValue;
                RuneGearBonus preview = run.PreviewGear(item, index, rune.Id);
                Check(JsonSerializer.Serialize(run, SaveOptions) == before, "미리보기는 기록을 바꾸지 않음");
                Check(run.SocketGear(item, index, rune.Id) == RuneResult.Done &&
                    Values(run.WornBonus) == Values(preview), $"끼운 뒤와 같음 {i}");
                paired |= preview.Pairs.Count > pairs;
                resonated |= preview.Resonance.HasValue && !resonance;
            }
            Check(paired && resonated, "자동으로 켜진 짝과 공명을 보았음");

            Rune other = run.Pouch.Gain(Element.Earth, 5, false);
            RuneGearBonus swapped = run.PreviewGear(0, 0, other.Id);
            Check(run.SocketGear(0, 0, other.Id) == RuneResult.Done && Values(run.WornBonus) == Values(swapped), "바꿔 끼우기");
            RuneGearBonus removed = run.PreviewGear(0, 0, 0);
            Check(run.UnsocketGear(0, 0) && Values(run.WornBonus) == Values(removed), "빼기");
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 0, Options = new[] { 0 }, Locked = new bool[1],
                Sockets = new RuneSockets(1) });
            Check(Values(run.PreviewGear(run.Inventory.Count - 1, 0, other.Id)) == Values(run.WornBonus) &&
                Values(run.PreviewGear(0, 9, other.Id)) == Values(run.WornBonus), "입지 않은 장비와 없는 칸은 그대로");
        }

        // C5-06 가방 6칸, C6-06 항해 중 보관함 룬.
        private static void BagLimits()
        {
            var run = new Voyage { TutorialDone = true };
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3],
                Sockets = new RuneSockets(3) });
            Rune first = run.Pouch.Gain(Element.Water, 1, false);
            Rune second = run.Pouch.Gain(Element.Earth, 1, false);
            Rune stored = run.Pouch.Gain(Element.Fire, 1, false);
            Check(run.Equip(0) && run.SocketGear(0, 0, first.Id) == RuneResult.Done &&
                run.SocketGear(0, 1, second.Id) == RuneResult.Done && run.Start(77), "룬을 끼운 흉갑으로 출항");
            for (int i = 1; i < RunePouch.BagSpare; i++)
            {
                run.Pouch.Gain(Element.Wind, 1, true);
            }
            Check(run.UnsocketGear(0, 0) && run.Pouch.Count(RunePlace.Bag) == RunePouch.BagSpare &&
                !run.UnsocketGear(0, 1) && second.Place == RunePlace.Worn, "C5-06 6/6이면 더 빼지 못함");
            string before = JsonSerializer.Serialize(run, SaveOptions);
            Check(run.SocketWeapon(0, 0, stored.Id, true) == RuneResult.Refused &&
                run.SocketGear(0, 0, stored.Id) == RuneResult.Refused && !run.SetStartRune(2, 0, stored.Id) &&
                JsonSerializer.Serialize(run, SaveOptions) == before, "C6-06 항해 중에는 보관함 룬을 쓰지 못함");
            Reload(run);
        }

        // 시작 배치 화면이 그리는 칸 수는 출항한 무기의 칸 수와 같다.
        private static void StartSocketCounts()
        {
            for (int code = 0; code < 36; code++)
            {
                var run = new Voyage { TutorialDone = true, Coins = 10000, DifficultyClears = 15, UnlockedDifficulty = 3 };
                run.Registered[code * 5] = true;
                Check(run.Start(77, 0, code) && run.Weapons[0].Sockets.Ids.Length == Voyage.StartSockets(code),
                    $"시작 무기 {code}의 칸 수");
            }
        }

        // 칸이 없는 기록은 기본 칸으로 채우고, 손댄 룬 기록은 거부한다.
        private static void SavedSockets()
        {
            var old = new Voyage { TutorialDone = true };
            old.Inventory.Add(new Outfit { Slot = 0, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3] });
            old.Start(77);
            old.Weapons[0].Sockets = new RuneSockets();
            old.Inventory[0].Sockets = new RuneSockets();
            Check(old.IsValid(), "칸이 없는 기록");
            old.FitLimits();
            Check(old.Inventory[0].Sockets.Ids.Length == 3 && old.Weapons[0].Sockets.Ids.Length == 2 &&
                old.Pouch.Runes.Count == 0 && old.IsValid(), "기본 칸과 빈 룬");

            Voyage run = Reload(old);
            Rune rune = run.Pouch.Gain(Element.Fire, 1, false);
            run.Inventory[0].Sockets.Ids[0] = rune.Id;
            Check(!run.IsValid(), "끼운 룬의 위치가 다름");
            rune.Place = RunePlace.Worn;
            Check(run.IsValid(), "착용 룬");
            run.Inventory[0].Sockets.Ids[1] = rune.Id;
            Check(!run.IsValid(), "한 룬이 두 칸");
            run.Inventory[0].Sockets.Ids[1] = 99;
            Check(!run.IsValid(), "없는 룬");
            run.Inventory[0].Sockets.Ids[1] = 0;
            rune.Tier = 6;
            Check(!run.IsValid(), "티어 범위");
            rune.Tier = 1;
            run.Inventory[0].Sockets.Ids[0] = 0;
            Check(!run.IsValid(), "착용 표시인데 칸에 없음");
            rune.Place = RunePlace.Storage;
            run.Weapons[0].Sockets = new RuneSockets(4);
            Check(!run.IsValid(), "무기 칸 수 초과");
        }

        // 시작 배치, 정산 반환, 메인 무기를 내리는 확인, 교체로 빠진 룬.
        private static void VoyageLink()
        {
            var run = new Voyage { TutorialDone = true };
            Rune water = run.Pouch.Gain(Element.Water, 1, false);
            Check(run.SetStartRune(2, 0, water.Id) && !run.SetStartRune(2, 1, water.Id) &&
                !run.SetStartRune(12, 0, water.Id), "시작 배치");
            Check(run.Start(77) && run.Weapons[0].Sockets.Ids.Length == RuneRules.StartPistolSockets &&
                run.Weapons[0].Sockets.Ids[0] == water.Id && water.Place == RunePlace.Weapon, "출항하며 끼움");
            TurnWeapon built = run.BattleWeapons()[0];
            Check(built.MainRune == (int)Element.Water + 1 && built.Extra[(int)Element.Water] == 6, "전투 무기에 반영");
            Check(run.Settle(false) && water.Place == RunePlace.Storage && run.Home() && run.IsValid(), "정산 반환");
            Check(run.Start(77) && run.Weapons[0].Sockets.Ids[0] == water.Id, "배치 기억");

            run.Registered[5] = true;
            run.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
            Rune gained = run.Pouch.Gain(Element.Fire, 1, true);
            Check(run.SocketWeapon(0, 1, gained.Id) == RuneResult.Done && !gained.Marked, "메인은 확인 없음");
            Check(run.SwapNeedsConfirm(0, 1) && !run.Swap(0, 1) && run.Weapons[0].Code == 2 && !gained.Marked,
                "확인 전에는 바꾸지 않음");
            Check(run.Swap(0, 1, true) && run.Weapons[1].Code == 2 && gained.Marked, "확인하면 파편 예정");
            Voyage after = Reload(run);
            Check(after.Settle(false) && after.Pouch.Fragments == 1 && after.Pouch.Find(gained.Id) == null &&
                after.Pouch.Find(water.Id).Place == RunePlace.Storage, "R-AC16 파편 1회");

            var shop = new Voyage { TutorialDone = true };
            shop.Start(5);
            Visit(shop, StopKind.Shop);
            foreach (Product item in shop.Stock.Where(x => !x.Sold))
            {
                Check(item.Kind != ProductKind.Weapon || item.WeaponSockets >= item.Code / 12 + 1 &&
                    item.WeaponSockets <= 3, "상품 무기 칸");
                Check(item.Kind != ProductKind.Equipment || item.Gear.Sockets.Ids.Length >=
                    RuneRules.BaseGearSockets(item.Gear.Slot, item.Gear.Grade), "상품 장비 칸");
            }
            Voyage reopened = Reload(shop);
            Check(shop.Stock.Select(x => x.WeaponSockets).SequenceEqual(reopened.Stock.Select(x => x.WeaponSockets)) &&
                shop.Stock.Select(x => x.Gear.Sockets.Ids.Length)
                    .SequenceEqual(reopened.Stock.Select(x => x.Gear.Sockets.Ids.Length)), "R-AC12 칸 유지");
            while (shop.Weapons.Count < 6)
            {
                shop.Weapons.Add(new VoyageWeapon { Code = 2, Sockets = new RuneSockets(1) });
            }
            Rune held = shop.Pouch.Gain(Element.Wind, 1, true);
            Check(shop.SocketWeapon(1, 0, held.Id, true) == RuneResult.Done, "보조에 끼움");
            shop.Gold = 9999;
            shop.Stock[0] = new Product { Kind = ProductKind.Weapon, Code = 0, BasePrice = 10, WeaponSockets = 3 };
            Check(shop.Buy(0) && shop.Accept(1) && shop.Weapons[1].Sockets.Ids.SequenceEqual(new[] { 0, 0, 0 }) &&
                held.Place == RunePlace.Bag && shop.IsValid(), "R-AC07 교체한 무기의 룬은 가방");
            // 상품의 칸이 티어보다 적어도 지급한 무기는 저장 검사를 통과해야 한다.
            shop.Stock[1] = new Product { Kind = ProductKind.Weapon, Code = 26, BasePrice = 10, WeaponSockets = 1 };
            Check(shop.Buy(1) && shop.Accept(2) && shop.Weapons[2].Sockets.Ids.Length == 3 && shop.IsValid(),
                "티어의 기본 칸 보장");
        }

        private static void WornInVoyage()
        {
            var run = new Voyage { TutorialDone = true };
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 0, Options = new[] { 1 }, Locked = new bool[1] });
            Check(run.Equip(0) && run.MaxHp == 103, "룬 없는 흉갑");
            Rune water = run.Pouch.Gain(Element.Water, 1, false);
            Check(run.SocketGear(0, 0, water.Id) == RuneResult.Done && run.MaxHp == 106, "물 룬 최대 HP");
            Rune spare = run.Pouch.Gain(Element.Fire, 1, false);
            run.OpenPortShop(100);
            int ad = run.BeginAd();
            Check(ad > 0 && !run.SetStartRune(2, 0, spare.Id) && run.SocketGear(0, 0, spare.Id) == RuneResult.Refused &&
                !run.UnsocketGear(0, 0) && run.IsValid(), "광고 대기 중 룬 조작 거부");
            Check(run.FinishAd(ad, false), "광고 취소");
            Check(run.Start(77) && run.Hp == 106, "출항");
            Check(run.UnsocketGear(0, 0) && run.MaxHp == 103 && run.Hp == 103, "빼면 현재 HP도 맞춤");
            Check(run.SocketGear(0, 0, water.Id) == RuneResult.Done && run.MaxHp == 106 && run.Hp == 103,
                "R-AC10 다시 끼워도 회복 없음");
            Check(Reload(run).MaxHp == 106, "저장 뒤 같은 값");
            Check(run.Settle(false) && run.Home() && water.Place == RunePlace.Worn, "착용 룬은 장비에 남음");
            Check(run.Dismantle(0) && water.Place == RunePlace.Storage && run.IsValid(), "분해하면 보관함");
        }

        // 한 발씩 결과를 확인하려고 FEVER에 쌓인 단계를 직접 넣어 처리한다.
        private static TurnBattle Dummy(TurnEnemy enemy)
        {
            TurnBattle battle = TurnBattle.Create(1, 0, 1, TurnFight.Normal, 100, 100,
                new[] { new TurnWeapon(14) }, new[] { -1, -1, -1 }, 0);
            battle.Enemies = new[] { enemy };
            battle.Target = -1;
            return battle;
        }

        private static TurnEnemy Target() => new TurnEnemy
        {
            Name = "표적", Hp = 1000, MaxHp = 1000, Ready = 5, Action = TurnAction.Attack, Amount = 5
        };

        private static void Release(TurnBattle battle, bool direct, params Element[] fours)
        {
            battle.FeverSeconds = 1;
            battle.Pending.Add(new FeverStep
            {
                Runes = new int[5], Shapes = fours.Select(_ => (int)RuneShape.Four).ToArray(),
                Elements = fours.Select(x => (int)x).ToArray(), Direct = direct
            });
            Check(battle.Tick(2), "일제 공격");
        }

        private static int[] Percent(Element element, int value)
        {
            var extra = new int[5];
            extra[(int)element] = value;
            return extra;
        }

        private static void WeaponRunesInBattle()
        {
            // 권총 T2는 위력 12다. 물 10%를 더하면 13.2라 13을 주고 0.2가 남는다.
            TurnBattle battle = Dummy(Target());
            battle.Weapons[0].Extra = Percent(Element.Water, 10);
            Release(battle, true);
            Check(battle.Enemies[0].Hp == 1000 - 13 && battle.Weapons[0].Spare == 20, "추가 피해와 누적");

            battle = Dummy(Target());
            battle.Weapons[0].MainRune = (int)Element.Water + 1;
            Release(battle, false, Element.Water, Element.Fire);
            Check(battle.Weapons[0].Charge == 3 && battle.Enemies[0].Hp == 1000, "R-AC05 주 룬 색만 충전 2");

            battle = Dummy(Target());
            battle.Weapons[0].MainRune = (int)Element.Water + 1;
            battle.Weapons[0].Charge = 5;
            Release(battle, false, Element.Water);
            Check(battle.Weapons[0].Charge == 1 && battle.Enemies[0].Hp == 1000 - 24 &&
                battle.Enemies[0].Effects.Single().Type == TurnAilment.Freeze, "스킬의 상태 이상");

            battle = Dummy(Target());
            battle.Weapons[0].Charge = 5;
            Release(battle, false, Element.Water);
            Check(battle.Weapons[0].Charge == 0 && battle.Enemies[0].Effects.Count == 0, "룬 없으면 상태 이상 없음");

            TurnEnemy storm = Target();
            storm.Boss = true;
            storm.Role = TurnRole.StormShield;
            storm.LightningCut = 100;
            storm.LightningBreak = 2;
            battle = Dummy(storm);
            battle.Weapons[0].Extra = Percent(Element.Lightning, 6);
            Release(battle, true);
            Check(storm.LightningHits == 1 && storm.Hp == 1000 - 12, "R-AC02 번개 룬 공격은 1회");
            Release(battle, true);
            Check(storm.LightningHits == 2 && storm.LightningCut == 0 && storm.Groggy == TurnEnemy.GroggyTurns,
                "면역 해제와 그로기");
        }

        private static void ArmorAndCounter()
        {
            TurnEnemy knight = Target();
            knight.Elite = true;
            knight.Role = TurnRole.LightningKnight;
            knight.LightningCut = 100;
            TurnBattle battle = Dummy(knight);
            Release(battle, true);
            Check(knight.Hp == 1000 - 9, "원소 갑옷 -25%");
            battle.Weapons[0].Extra = Percent(Element.Earth, 6);
            Release(battle, true);
            Check(knight.Hp == 1000 - 9 - 12, "약점 룬은 감소 없음");

            TurnEnemy spiked = Target();
            spiked.Counter = 2;
            battle = Dummy(spiked);
            battle.Weapons[0].Extra = Percent(Element.Water, 50);
            Release(battle, true);
            Check(battle.Hp == 98, "R-AC03 추가 피해는 반격을 더 부르지 않음");

            TurnEnemy striker = Target();
            striker.Ready = 1;
            striker.Strikes = 2;
            striker.Counter = 2;
            battle = Dummy(striker);
            battle.Bonuses.Counter = 3;
            Check(battle.EndTurn() && striker.Hp == 1000 - 6 && battle.Hp == 90, "반격 룬은 타격마다, 적 반격 없음");
            Check(battle.IsValid(), "룬 전투 저장 검사");
        }

        private static void SocketCounts()
        {
            int[] chest = { 1, 2, 2, 3, 3 };
            int[] part = { 1, 1, 1, 2, 2 };
            for (int grade = 0; grade < 5; grade++)
            {
                Check(RuneRules.BaseGearSockets(RuneRules.ChestSlot, grade) == chest[grade], "흉갑 기본 칸");
                for (int slot = 1; slot < RuneRules.GearSlots; slot++)
                {
                    Check(RuneRules.BaseGearSockets(slot, grade) == part[grade], "부위 기본 칸");
                }
            }

            // 고정 시드는 같은 결과를 내고, 굴린 값은 기본과 기본+1(최대) 사이다.
            int first = 1230;
            int second = 1230;
            for (int i = 0; i < 2000; i++)
            {
                int slot = i % RuneRules.GearSlots;
                int grade = i / 5 % 5;
                int count = RuneRules.RollGearSockets(slot, grade, ref first);
                int basic = RuneRules.BaseGearSockets(slot, grade);
                Check(count == RuneRules.RollGearSockets(slot, grade, ref second), "장비 칸 재현");
                Check(count >= basic && count <= Math.Min(basic + 1, RuneRules.MaxGearSockets(slot)), "장비 칸 범위");
                Check(grade < 4 || count == basic, "전설은 추가 칸 없음");
            }

            var seen = new int[3, 4];
            for (int i = 0; i < 30000; i++)
            {
                for (int tier = 1; tier <= 3; tier++)
                {
                    seen[tier - 1, RuneRules.RollWeaponSockets(tier, ref first)]++;
                }
            }
            Check(seen[0, 1] > 25000 && seen[0, 2] > 2400 && seen[0, 3] > 300 && seen[0, 3] < 900, "T1 칸 분포");
            Check(seen[1, 1] == 0 && seen[1, 2] > 26000 && seen[1, 3] > 1800, "T2 칸 분포");
            Check(seen[2, 3] == 30000, "T3는 3칸");
        }

        private static void Limits()
        {
            var pouch = new RunePouch();
            Check(pouch.Gain(Element.Fire, 0, false) == null && pouch.Gain(Element.Fire, 6, false) == null &&
                pouch.Gain((Element)9, 1, false) == null && pouch.Runes.Count == 0, "잘못된 룬 거부");
            for (int i = 0; i < RunePouch.StorageLimit; i++)
            {
                Check(pouch.Gain(Element.Water, 1, false) != null, "보관함 40칸");
            }
            Check(pouch.Gain(Element.Water, 1, false) == null && pouch.StorageOver == 0, "가득 찬 보관함");
            var held = new RuneSockets(1);
            pouch.Socket(held, RuneHost.MainWeapon, 0, pouch.Runes[39].Id, RuneScene.Port);
            pouch.Gain(Element.Water, 1, false);
            string full = Data(pouch);
            Check(!pouch.Unsocket(held, 0, RuneScene.Port) && Data(pouch) == full && held.Ids[0] != 0,
                "가득 찬 보관함으로는 해제 거부");
            Check(!pouch.Discard(pouch.Runes[0].Id, RuneScene.Voyage) && Data(pouch) == full,
                "항해 중에는 보관함 룬을 버리지 못함");
            for (int i = 0; i < RunePouch.BagSpare; i++)
            {
                Check(pouch.Carry(pouch.Runes[i].Id, RuneScene.Port), "가방 6칸");
            }
            string carried = Data(pouch);
            Check(!pouch.Carry(pouch.Runes[6].Id, RuneScene.Port) &&
                !pouch.Dismantle(pouch.Runes[0].Id, RuneScene.Port) && Data(pouch) == carried,
                "가방 한도와 가방 룬 분해 거부");
            Check(!pouch.Stow(pouch.Runes[0].Id, RuneScene.Voyage) && !pouch.Carry(pouch.Runes[6].Id, RuneScene.Voyage),
                "항해 중에는 보관함을 쓰지 못함");
            Check(pouch.Gain(Element.Fire, 1, true) == null, "가득 찬 가방");
            int fragments = pouch.Fragments;
            Check(pouch.Discard(pouch.Runes[0].Id, RuneScene.Voyage) && pouch.Fragments == fragments &&
                pouch.Gain(Element.Fire, 1, true)?.Gained == true, "버린 뒤 받음");
        }

        private static void Sockets()
        {
            var pouch = new RunePouch();
            Rune water = pouch.Gain(Element.Water, 1, false);
            Rune fire = pouch.Gain(Element.Fire, 2, false);
            var weapon = new RuneSockets(2);
            var armor = new RuneSockets(1);

            string before = Data(pouch);
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 2, water.Id, RuneScene.Port) == RuneResult.Refused &&
                pouch.Socket(weapon, RuneHost.SubWeapon, 0, 99, RuneScene.Port) == RuneResult.Refused &&
                pouch.Socket(weapon, RuneHost.SubWeapon, 0, water.Id, RuneScene.Combat) == RuneResult.Refused &&
                pouch.Socket(weapon, RuneHost.SubWeapon, 0, water.Id, RuneScene.Voyage) == RuneResult.Refused &&
                Data(pouch) == before && weapon.Ids[0] == 0, "거부는 상태를 바꾸지 않음");

            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 0, water.Id, RuneScene.Port) == RuneResult.Done, "장착");
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 1, water.Id, RuneScene.Port) == RuneResult.Refused &&
                pouch.Socket(armor, RuneHost.Gear, 0, water.Id, RuneScene.Port) == RuneResult.Refused,
                "한 룬은 한 칸");
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 0, fire.Id, RuneScene.Port) == RuneResult.Done &&
                water.Place == RunePlace.Storage && weapon.Ids[0] == fire.Id, "교체한 룬은 제자리로");
            Check(!pouch.Unsocket(weapon, 0, RuneScene.Combat) && !pouch.Unsocket(weapon, 1, RuneScene.Port) &&
                pouch.Unsocket(weapon, 0, RuneScene.Voyage) && fire.Place == RunePlace.Bag && weapon.Ids[0] == 0,
                "해제");

            Rune found = pouch.Gain(Element.Wind, 1, true);
            Check(pouch.Socket(armor, RuneHost.Gear, 0, found.Id, RuneScene.Voyage, true) == RuneResult.Refused,
                "착용 장비에는 영구 룬만");
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 0, found.Id, RuneScene.Voyage) == RuneResult.NeedsConfirm &&
                !found.Marked && weapon.Ids[0] == 0, "확인 전에는 그대로");
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 0, found.Id, RuneScene.Voyage, true) == RuneResult.Done &&
                found.Marked, "파편 예정");
            Check(pouch.Unsocket(weapon, 0, RuneScene.Voyage) && found.Marked &&
                pouch.Socket(weapon, RuneHost.SubWeapon, 1, found.Id, RuneScene.Voyage) == RuneResult.Done,
                "빼도 표시 유지");

            // 가방이 가득 차면 해제를 거부하고, 교체는 수가 늘지 않으므로 받는다.
            while (pouch.Gain(Element.Earth, 1, true) != null)
            {
            }
            Check(!pouch.Unsocket(weapon, 1, RuneScene.Voyage) && weapon.Ids[1] == found.Id, "넘치는 해제 거부");
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 1, fire.Id, RuneScene.Voyage) == RuneResult.Done &&
                found.Place == RunePlace.Bag && pouch.Count(RunePlace.Bag) == RunePouch.BagSpare, "가득 찬 가방 교체");
        }

        private static void Settlement()
        {
            var pouch = new RunePouch();
            var weapon = new RuneSockets(3);
            var armor = new RuneSockets(1);
            Rune worn = pouch.Gain(Element.Water, 1, false);
            Rune owned = pouch.Gain(Element.Fire, 3, false);
            pouch.Socket(armor, RuneHost.Gear, 0, worn.Id, RuneScene.Port);
            pouch.Carry(owned.Id, RuneScene.Port);
            Rune used = pouch.Gain(Element.Wind, 3, true);
            Rune kept = pouch.Gain(Element.Earth, 2, true);
            Check(pouch.Socket(weapon, RuneHost.SubWeapon, 0, owned.Id, RuneScene.Voyage) == RuneResult.Done &&
                pouch.Socket(weapon, RuneHost.SubWeapon, 1, used.Id, RuneScene.Voyage, true) == RuneResult.Done,
                "항해 장착");

            RuneSockets[] voyage = { new RuneSockets(2), weapon };
            Check(pouch.Settle(voyage) == 25 && pouch.Fragments == 25 && pouch.Find(used.Id) == null, "R-AC11 정산");
            pouch = Reload(pouch);
            Check(pouch.Settle(voyage) == 0 && pouch.Fragments == 25, "R-AC11 다시 정산해도 한 번");

            var other = new RuneSockets(1);
            Check(weapon.Ids.All(id => id == 0) &&
                pouch.Socket(other, RuneHost.SubWeapon, 0, owned.Id, RuneScene.Port) == RuneResult.Done &&
                !pouch.Unsocket(weapon, 0, RuneScene.Port), "정산 뒤 항해 무기 칸은 빔");
            pouch.Unsocket(other, 0, RuneScene.Port);
            Check(pouch.Find(worn.Id).Place == RunePlace.Worn && pouch.Find(owned.Id).Place == RunePlace.Storage &&
                !pouch.Find(owned.Id).Marked && pouch.Find(kept.Id).Place == RunePlace.Storage &&
                !pouch.Find(kept.Id).Gained, "착용은 남고 나머지는 보관함");

            var full = new RunePouch();
            for (int i = 0; i < RunePouch.StorageLimit; i++)
            {
                full.Gain(Element.Water, 1, false);
            }
            full.Gain(Element.Fire, 1, true);
            full.Settle(new RuneSockets[0]);
            Check(full.Runes.Count == 41 && full.StorageOver == 1 && full.Gain(Element.Fire, 1, false) == null,
                "넘쳐도 사라지지 않음");
        }

        private static void Replacement()
        {
            var pouch = new RunePouch();
            var weapon = new RuneSockets(3);
            for (int i = 0; i < 3; i++)
            {
                pouch.Socket(weapon, RuneHost.SubWeapon, i, pouch.Gain(Element.Fire, 1, true).Id, RuneScene.Voyage, true);
            }
            for (int i = 0; i < 5; i++)
            {
                pouch.Gain(Element.Water, 1, true);
            }
            pouch.Empty(weapon, true);
            Check(pouch.Runes.Count == 8 && weapon.Ids.All(id => id == 0) && pouch.Count(RunePlace.Bag) == 6 &&
                pouch.Count(RunePlace.Storage) == 2, "R-AC07 교체해도 사라지는 룬 0");
            Check(pouch.Settle(new[] { new RuneSockets(3), weapon }) == 3 && pouch.Runes.Count == 5,
                "교체해도 표시 유지");
        }

        private static void MainWeapon()
        {
            var pouch = new RunePouch();
            var main = new RuneSockets(2);
            var sub = new RuneSockets(2);
            Rune fire = pouch.Gain(Element.Fire, 3, true);
            Check(pouch.Socket(main, RuneHost.MainWeapon, 0, fire.Id, RuneScene.Voyage) == RuneResult.Done &&
                !fire.Marked, "메인 무기에는 확인과 표시가 없음");
            Check(pouch.Unsocket(main, 0, RuneScene.Voyage) && !fire.Marked, "메인에서 빼도 표시 없음");

            Rune water = pouch.Gain(Element.Water, 3, true);
            pouch.Socket(sub, RuneHost.SubWeapon, 0, water.Id, RuneScene.Voyage, true);
            pouch.Unsocket(sub, 0, RuneScene.Voyage);
            Check(pouch.Socket(main, RuneHost.MainWeapon, 0, water.Id, RuneScene.Voyage) == RuneResult.Done &&
                water.Marked, "보조에 끼웠던 표시는 남음");
            Rune wind = pouch.Gain(Element.Wind, 2, true);
            pouch.Socket(sub, RuneHost.SubWeapon, 0, wind.Id, RuneScene.Voyage, true);
            pouch.Unsocket(sub, 0, RuneScene.Voyage);

            Check(pouch.Settle(new[] { main, sub }) == 5 && pouch.Find(wind.Id) == null &&
                pouch.Find(water.Id)?.Place == RunePlace.Storage && !water.Marked &&
                pouch.Find(fire.Id)?.Place == RunePlace.Storage, "메인의 룬은 남고 나머지 표시는 파편");
            Check(pouch.Settle(new[] { main, sub }) == 0 && pouch.Runes.Count == 2, "다시 정산해도 그대로");

            // 메인에 끼운 뒤 무기 순서를 바꿔 보조로 내린 경우. 표시가 없어도 파편이다.
            var next = new RunePouch();
            var lowered = new RuneSockets(2);
            var raised = new RuneSockets(1);
            Rune permanent = next.Gain(Element.Water, 1, false);
            next.Socket(lowered, RuneHost.MainWeapon, 0, permanent.Id, RuneScene.Port);
            Rune evaded = next.Gain(Element.Fire, 3, true);
            next.Socket(lowered, RuneHost.MainWeapon, 1, evaded.Id, RuneScene.Voyage);
            Rune safe = next.Gain(Element.Wind, 3, true);
            next.Socket(raised, RuneHost.MainWeapon, 0, safe.Id, RuneScene.Voyage);
            Check(!evaded.Marked && next.Settle(new[] { raised, lowered }) == 25 && next.Find(evaded.Id) == null &&
                next.Find(safe.Id)?.Place == RunePlace.Storage &&
                next.Find(permanent.Id)?.Place == RunePlace.Storage, "정산 때 보조에 있는 획득 룬은 파편");

            // 내려갈 때 표시가 붙으므로 정산 전에 빼도 파편이다. 다시 메인에 올리면 보유한다.
            var lower = new RunePouch();
            var blade = new RuneSockets(2);
            Rune owned = lower.Gain(Element.Water, 1, false);
            lower.Socket(blade, RuneHost.MainWeapon, 0, owned.Id, RuneScene.Port);
            Rune gained = lower.Gain(Element.Fire, 3, true);
            lower.Socket(blade, RuneHost.MainWeapon, 1, gained.Id, RuneScene.Voyage);
            string before = Data(lower);
            Check(lower.Demote(blade, RuneScene.Combat, true) == RuneResult.Refused &&
                lower.Demote(blade, RuneScene.Voyage) == RuneResult.NeedsConfirm && Data(lower) == before,
                "확인 전에는 표시 없음");
            Check(lower.Demote(blade, RuneScene.Voyage, true) == RuneResult.Done && gained.Marked && !owned.Marked,
                "내려간 무기의 획득 룬만 표시");
            RunePouch raisedAgain = Reload(lower);
            Check(raisedAgain.Settle(new[] { blade }) == 0 && raisedAgain.Find(gained.Id) != null,
                "다시 메인이면 보유");
            blade = new RuneSockets(2) { Ids = new[] { owned.Id, gained.Id } };
            lower.Unsocket(blade, 1, RuneScene.Voyage);
            Check(lower.Settle(new[] { new RuneSockets(1), blade }) == 25 && lower.Find(gained.Id) == null &&
                lower.Find(owned.Id) != null, "R-AC16 내려간 뒤 빼도 파편");
        }

        private static void Choices()
        {
            var pouch = new RunePouch();
            var gear = new RuneSockets[RuneRules.GearSlots];
            gear[RuneRules.ChestSlot] = Fill(pouch, RuneHost.Gear,
                (Element.Water, 1), (Element.Lightning, 1), (Element.Fire, 5));
            gear[RuneRules.HeadSlot] = Fill(pouch, RuneHost.Gear, (Element.Wind, 1));
            string untouched = Data(pouch);
            Check(RuneGearBonus.Of(pouch, gear).Pairs.Count == 0 &&
                !pouch.ChoosePair(0, RunePairKind.Lava, gear, RuneScene.Port) && Data(pouch) == untouched,
                "계산과 거부는 선택을 바꾸지 않음");
            pouch.KeepWorn(gear);
            string filled = Data(pouch);
            RuneGearBonus first = RuneGearBonus.Of(pouch, gear);
            Check(first.FeverStart == 10 && first.AttackPercent == 4 &&
                !pouch.ChoosePair(1, RunePairKind.Shock, gear, RuneScene.Port) && Data(pouch) == filled,
                "감전과 불길, 다른 자리의 짝은 거부");

            // R-AC08 반례였던 대지5 추가. 먼저 켜진 두 짝이 남는다.
            gear[RuneRules.LegsSlot] = Fill(pouch, RuneHost.Gear, (Element.Earth, 5));
            RuneGearBonus added = RuneGearBonus.Of(Reload(pouch), gear);
            Check(added.FeverStart == 10 && added.AttackPercent == 4 && added.Pairs.Count == 2,
                "R-AC08 룬을 더해도 착용 짝 유지");

            Check(!pouch.ChoosePair(1, RunePairKind.Lava, gear, RuneScene.Combat) &&
                !pouch.ChoosePair(2, RunePairKind.Lava, gear, RuneScene.Port) &&
                pouch.ChoosePair(1, RunePairKind.Lava, gear, RuneScene.Voyage) &&
                !pouch.ChoosePair(0, RunePairKind.Lava, gear, RuneScene.Port), "짝 고르기");
            RuneGearBonus chosen = RuneGearBonus.Of(pouch, gear);
            Check(chosen.FeverStart == 0 && chosen.StartArmor == 15 && chosen.AttackPercent == 4, "고른 짝 적용");

            string kept = Data(pouch);
            RuneGearBonus.Of(pouch, new RuneSockets[RuneRules.GearSlots]);
            Check(Data(pouch) == kept && RuneGearBonus.Of(pouch, gear).StartArmor == 15, "빈 장비 미리보기 뒤에도 선택 유지");

            int earth = gear[RuneRules.LegsSlot].Ids[0];
            pouch.Unsocket(gear[RuneRules.LegsSlot], 0, RuneScene.Port);
            pouch.KeepWorn(gear);
            RuneGearBonus broken = RuneGearBonus.Of(pouch, gear);
            Check(broken.Pairs.Count == 1 && broken.StartArmor == 3 && broken.AttackPercent == 4 &&
                broken.FeverStart == 0, "깨진 선택은 꺼지기만 함");
            pouch.Socket(gear[RuneRules.LegsSlot], RuneHost.Gear, 0, earth, RuneScene.Port);
            pouch.KeepWorn(gear);
            Check(RuneGearBonus.Of(pouch, gear).StartArmor == 15, "조건이 돌아오면 다시 켜짐");

            var other = new RunePouch();
            var worn = new RuneSockets[RuneRules.GearSlots];
            worn[RuneRules.ChestSlot] = Fill(other, RuneHost.Gear,
                (Element.Fire, 1), (Element.Fire, 1), (Element.Fire, 1));
            other.KeepWorn(worn);
            Check(RuneGearBonus.Of(other, worn).Resonance == Element.Fire, "3개 공명");
            worn[RuneRules.NecklaceSlot] = Fill(other, RuneHost.Gear, (Element.Water, 1), (Element.Water, 1));
            worn[RuneRules.HeadSlot] = Fill(other, RuneHost.Gear, (Element.Water, 1), (Element.Water, 1));
            Check(RuneGearBonus.Of(other, worn).Resonance == Element.Fire, "개수가 더 많아져도 공명 유지");
            Check(!other.ChooseResonance(Element.Earth, worn, RuneScene.Port) &&
                !other.ChooseResonance(Element.Water, worn, RuneScene.Combat) &&
                other.ChooseResonance(Element.Water, worn, RuneScene.Port) &&
                RuneGearBonus.Of(other, worn).Resonance == Element.Water, "공명 고르기");
        }

        private static void StartWeapon()
        {
            var pouch = new RunePouch();
            var pistol = new RuneSockets(RuneRules.StartPistolSockets);
            Rune water = pouch.Gain(Element.Water, 1, false);
            Rune bolt = pouch.Gain(Element.Lightning, 1, false);
            pouch.Socket(pistol, RuneHost.MainWeapon, 0, water.Id, RuneScene.Port);
            pouch.Socket(pistol, RuneHost.MainWeapon, 1, bolt.Id, RuneScene.Port);
            pouch.Remember(2, (int[])pistol.Ids.Clone());
            pouch.Settle(new[] { pistol });
            pouch = Reload(pouch);
            // 다른 무기 종류에는 배치가 없고 그 뒤에 골라도 기억이 남는다.
            var bow = new RuneSockets(RuneRules.StartPistolSockets);
            pouch.RestoreStart(10, bow);
            Check(bow.Ids[0] == 0 && bow.Ids[1] == 0, "무기 종류별 배치");
            pouch.RestoreStart(2, pistol);
            Check(pistol.Ids[0] == water.Id && pistol.Ids[1] == bolt.Id &&
                pouch.Find(water.Id).Place == RunePlace.Weapon, "시작 배치 기억");
            pouch.Settle(new[] { pistol });
            pouch.Dismantle(water.Id, RuneScene.Port);
            pouch.RestoreStart(2, pistol);
            Check(pistol.Ids[0] == 0 && pistol.Ids[1] == bolt.Id, "없는 룬의 칸은 비움");
        }

        private static void Exchanges()
        {
            var pouch = new RunePouch();
            int state = 7;
            Rune rare = pouch.Gain(Element.Fire, 3, false);
            Check(!pouch.Dismantle(rare.Id, RuneScene.Voyage) && pouch.Dismantle(rare.Id, RuneScene.Port) &&
                pouch.Fragments == 25, "분해");
            Check(pouch.Exchange(4, null, RuneScene.Port, ref state) == null &&
                pouch.Exchange(2, Element.Water, RuneScene.Voyage, ref state) == null &&
                pouch.Exchange(3, Element.Water, RuneScene.Port, ref state) == null &&
                pouch.Fragments == 25 && state == 7, "교환 거부");
            Rune chosen = pouch.Exchange(1, Element.Water, RuneScene.Port, ref state);
            Check(chosen.Element == Element.Water && chosen.Tier == 1 && pouch.Fragments == 15 && state == 7,
                "원소 지정은 2배");
            Check(pouch.Exchange(1, null, RuneScene.Port, ref state) != null && pouch.Fragments == 10 && state != 7,
                "무작위 교환");
        }

        private static void Merges()
        {
            var pouch = new RunePouch();
            int gems = 100;
            int state = 42;
            int[] rare = Five(pouch, Element.Fire, 3);
            string before = Data(pouch);
            Check(pouch.Merge(rare, RuneScene.Port, false, true, ref gems, ref state) == null && gems == 100 &&
                state == 42 && Data(pouch) == before, "R-AC04 쉬움 미완주는 거부");
            Check(pouch.Merge(rare, RuneScene.Voyage, true, true, ref gems, ref state) == null &&
                pouch.Merge(new[] { rare[0], rare[0], rare[1], rare[2], rare[3] }, RuneScene.Port, true, true,
                    ref gems, ref state) == null &&
                pouch.Merge(rare.Take(3).ToArray(), RuneScene.Port, true, true, ref gems, ref state) == null &&
                Data(pouch) == before, "항해 중·중복·3개 거부");

            int copy = state;
            Rune hero = pouch.Merge(rare, RuneScene.Port, true, false, ref gems, ref state);
            Check(hero.Tier == 4 && gems == 80 && pouch.Runes.Count == 1, "희귀에서 영웅");
            var same = new RunePouch();
            int sameGems = 100;
            Check(same.Merge(Five(same, Element.Fire, 3), RuneScene.Port, true, false, ref sameGems, ref copy).Element ==
                hero.Element, "합성 원소 재현");

            var next = new RunePouch();
            Check(next.Merge(Five(next, Element.Water, 4), RuneScene.Port, true, false, ref gems, ref state) == null,
                "전설은 어려움 완주");
            Check(next.Merge(Five(next, Element.Water, 1), RuneScene.Port, false, false, ref gems, ref state).Tier == 2 &&
                next.Merge(Five(next, Element.Water, 5), RuneScene.Port, true, true, ref gems, ref state) == null,
                "일반은 조건 없음, 전설 위는 없음");
            int poor = 4;
            Check(next.Merge(Five(next, Element.Wind, 1), RuneScene.Port, true, true, ref poor, ref state) == null &&
                poor == 4, "보석 부족");

            var worn = new RunePouch();
            int[] mixed = Five(worn, Element.Earth, 1);
            var armor = new RuneSockets(1);
            worn.Socket(armor, RuneHost.Gear, 0, mixed[0], RuneScene.Port);
            Check(worn.Merge(mixed, RuneScene.Port, true, true, ref gems, ref state) == null, "장착 중인 룬 제외");
        }

        private static void WeaponBonuses()
        {
            var pouch = new RunePouch();
            RuneSockets pistol = Fill(pouch, RuneHost.MainWeapon, (Element.Water, 2), (Element.Lightning, 2));
            RuneWeaponBonus bonus = RuneWeaponBonus.Of(pouch, pistol, null);
            Check(bonus.Main == Element.Water && bonus.Extra[(int)Element.Water] == 8 &&
                bonus.Extra[(int)Element.Lightning] == 8 && bonus.PairPercent == 8 && bonus.TotalPercent == 24,
                "R-AC01 두 원소 추가와 감전");
            RuneWeaponBonus fireFirst = RuneWeaponBonus.Of(pouch,
                Fill(pouch, RuneHost.MainWeapon, (Element.Fire, 1), (Element.Lightning, 1)), null);
            Check(fireFirst.TileCharge(Element.Fire) == 2 && fireFirst.TileCharge(Element.Lightning) == 1,
                "R-AC05 주 룬만 충전 2");
            var empty = new RuneSockets(2);
            empty.Ids[1] = pouch.Gain(Element.Fire, 1, false).Id;
            Check(RuneWeaponBonus.Of(pouch, empty, null).Main == null, "주 룬이 비면 상태 이상 없음");

            RuneWeaponBonus three = RuneWeaponBonus.Of(pouch,
                Fill(pouch, RuneHost.MainWeapon, (Element.Fire, 5), (Element.Fire, 5), (Element.Fire, 5)), null);
            Check(three.Extra[(int)Element.Fire] == 52 && three.TotalPercent == 50 && three.Capped, "공명 뒤 상한 50");

            var mix = new RunePouch();
            RuneSockets low = Fill(mix, RuneHost.MainWeapon, (Element.Water, 5), (Element.Lightning, 1));
            Check(RuneWeaponBonus.Of(mix, low, null).PairPercent == 6, "짝 티어는 낮은 쪽");
        }

        private static void GearBonuses()
        {
            var pouch = new RunePouch();
            var gear = new RuneSockets[RuneRules.GearSlots];
            gear[RuneRules.ChestSlot] = Fill(pouch, RuneHost.Gear,
                (Element.Fire, 1), (Element.Water, 1), (Element.Lightning, 1));
            gear[RuneRules.HeadSlot] = Fill(pouch, RuneHost.Gear, (Element.Wind, 1), (Element.Earth, 1));
            pouch.KeepWorn(gear);
            RuneGearBonus five = RuneGearBonus.Of(pouch, gear);
            Check(five.Pairs.Count == 2 && five.Pairs[0].Kind == RunePairKind.Shock &&
                five.Pairs[1].Kind == RunePairKind.Flame && five.AttackPercent == 4 && five.FeverStart == 10 &&
                five.Counter == 2 && five.HealthPercent == 3 && five.StartArmor == 3 && five.WindReload == 1 &&
                five.EarthCap == 3 && five.Resonance == null && !five.Capped, "R-AC08 착용 짝 2개");

            // 같은 원소를 더 끼우면 방어구 값은 줄지 않고 3개에서 공명이 켜진다.
            gear[RuneRules.LegsSlot] = Fill(pouch, RuneHost.Gear, (Element.Fire, 1), (Element.Fire, 1));
            pouch.KeepWorn(gear);
            RuneGearBonus more = RuneGearBonus.Of(pouch, gear);
            Check(more.Counter == 6 && more.AttackPercent == 4 && more.FeverStart == 10 &&
                more.Resonance == Element.Fire && more.ResonanceBonus == 4, "3개 공명");
            RuneSockets blade = Fill(pouch, RuneHost.MainWeapon, (Element.Fire, 1));
            Check(RuneWeaponBonus.Of(pouch, blade, more).Extra[(int)Element.Fire] == 10, "착용 공명은 무기에 적용");

            gear[RuneRules.NecklaceSlot] = Fill(pouch, RuneHost.Gear, (Element.Fire, 5), (Element.Fire, 5));
            gear[RuneRules.RingSlot] = Fill(pouch, RuneHost.Gear, (Element.Lightning, 5), (Element.Lightning, 5));
            RuneGearBonus top = RuneGearBonus.Of(pouch, gear);
            Check(top.TileAdd[(int)Element.Fire] == 4 && top.TileAdd[(int)Element.Lightning] == 2 && top.Capped &&
                top.Resonance == Element.Fire && top.ResonanceBonus == 8, "장신구 상한과 5개 공명");

            var heavy = new RunePouch();
            var full = new RuneSockets[RuneRules.GearSlots];
            full[RuneRules.ChestSlot] = Fill(heavy, RuneHost.Gear,
                (Element.Fire, 5), (Element.Fire, 5), (Element.Fire, 5));
            Check(RuneGearBonus.Of(heavy, full).Counter == 15, "반격 상한 15");
        }

        private static int[] Five(RunePouch pouch, Element element, int tier)
        {
            var ids = new List<int>();
            for (int i = 0; i < RunePouch.MergeCount; i++)
            {
                ids.Add(pouch.Gain(element, tier, false).Id);
            }
            return ids.ToArray();
        }

        private static RuneSockets Fill(RunePouch pouch, RuneHost host, params (Element element, int tier)[] runes)
        {
            var sockets = new RuneSockets(runes.Length);
            for (int i = 0; i < runes.Length; i++)
            {
                Rune rune = pouch.Gain(runes[i].element, runes[i].tier, false);
                Check(pouch.Socket(sockets, host, i, rune.Id, RuneScene.Port) == RuneResult.Done, "검사 준비");
            }
            return sockets;
        }

        private static string Data(RunePouch pouch) => JsonSerializer.Serialize(pouch, SaveOptions);

        // 아래의 가방 왕복이 같은 이름의 ProgressCases.Reload를 가리므로 따로 넘긴다.
        private static Voyage Reload(Voyage run) => ProgressCases.Reload(run);

        private static RunePouch Reload(RunePouch pouch) =>
            JsonSerializer.Deserialize<RunePouch>(Data(pouch), SaveOptions);
    }
}
