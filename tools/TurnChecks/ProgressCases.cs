using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public static class ProgressCases
    {
        private static readonly JsonSerializerOptions SaveOptions = new JsonSerializerOptions
        {
            IncludeFields = true,
            IgnoreReadOnlyProperties = true
        };

        public static void Run()
        {
            FirstVoyage();
            RewardGroups();
            ShopCarry();
            FullInventory();
            Equipment();
            Collection();
            Checkpoint();
            LongRoutes();
            SectionMaps();
            BossRest();
            Tips();
            RetireElements();
            SaveLimits();
            SameMapAfterEarlySettle();
            DifficultyRecords();
            LegacyDifficultyRecords();
            DamagedDifficultyRecords();
            NewDifficultyOnce();
            EventCases.Run();
            PortShopCases.Run();
            GearCases.Run();
        }

        // 난이도별 기록은 서로 독립이고 줄지 않는다. 30층에 닿은 것만으로는 완주가 아니다.
        private static void DifficultyRecords()
        {
            Voyage run = new Voyage();
            Check(run.BestReach(0) == 0 && !run.ClearedAt(0), "새 기록");
            Check(run.Start(9) && run.BestReach(0) == 1, "첫 항해 진입");

            run = new Voyage { TutorialDone = true, UnlockedDifficulty = 3 };
            SettleAt(run, 0, 17);
            SettleAt(run, 1, 5);
            Check(run.BestReach(0) == 17 && run.BestReach(1) == 5 && run.BestReach(2) == 0, "난이도 독립");

            BeforeBoss(run, 2);
            Check(run.Enter(0) && run.Phase == VoyagePhase.Rest && run.Settle(false), "보스 앞 휴식 정산");
            Check(run.BestReach(2) == 29 && !run.ClearedAt(2), "휴식은 30층이 아니다");

            BeforeBoss(run, 2);
            Check(run.Enter(0) && run.Rest(false) && run.Enter(0) && run.BackToMap() && run.Settle(false),
                "30층 전투에서 지도로 돌아와 정산");
            Check(run.BestReach(2) == 30 && !run.ClearedAt(2), "이기지 않은 30층은 완주가 아니다");

            BeforeBoss(run, 3);
            Check(run.Enter(0) && run.Rest(false) && run.Enter(0) && run.Settle(true), "30층 보스 패배");
            Check(run.BestReach(3) == 30 && !run.ClearedAt(3), "패배는 완주가 아니다");

            SettleAt(run, 0, Voyage.FinalFloor);
            Check(run.ClearedAt(0) && !run.Settle(false), "완주와 중복 정산");
            SettleAt(run, 0, 4);
            run = Reload(run);
            Check(run.ClearedAt(0) && run.BestReach(0) == 30 && run.BestReach(1) == 5 && !run.ClearedAt(1),
                "완주 뒤 낮은 층 정산에도 유지");
        }

        // 새 필드가 없는 저장은 남아 있는 증거만 읽고, 다음 출항이 덮기 전에 옮긴다.
        private static void LegacyDifficultyRecords()
        {
            Voyage run = new Voyage { TutorialDone = true, UnlockedDifficulty = 2 };
            Check(run.BestReach(0) == 0 && !run.ClearedAt(0) && !run.ClearedAt(1), "해금은 완주 증거가 아니다");
            run.Milestones = 1 << 11;
            Check(run.BestReach(3) == 30 && !run.ClearedAt(3), "30층 도달 보상은 완주 증거가 아니다");
            run.Milestones = 0;

            SettleAt(run, 0, 17);
            ForgetRecords(run);
            Check(run.BestReach(0) == 17 && !run.ClearedAt(0), "마지막 항해의 층");
            Check(run.Home() && !run.Start(8, 3) && run.DifficultyBest[0] == 0, "실패한 출항은 바꾸지 않는다");
            Check(run.Start(8, 1) && run.DifficultyBest[0] == 17 && run.BestReach(0) == 17, "출항 전에 층을 옮긴다");

            Check(run.Settle(false), "정산");
            SettleAt(run, 1, Voyage.FinalFloor);
            ForgetRecords(run);
            Check(run.ClearedAt(1) && run.Home() && run.Start(8), "마지막 항해의 완주");
            Check(run.ClearedAt(1) && run.DifficultyClears == 2, "출항 전에 완주를 옮긴다");

            // 진행 중인 항해를 층 이동 없이 정산해도 남는다.
            run.Floor = run.Reached = run.CompletedFloor = 17;
            ForgetRecords(run);
            Check(run.Settle(false) && run.DifficultyBest[0] == 17, "진행 중이던 항해의 정산");
        }

        private static void DamagedDifficultyRecords()
        {
            foreach (int[] broken in new[] { null, new int[0], new int[3], new int[5] })
            {
                Voyage run = new Voyage { DifficultyBest = broken };
                Check(!run.IsValid() && run.BestReach(3) == 0, "잘못된 배열");
                run.FitLimits();
                Check(run.IsValid() && run.DifficultyBest.Length == Voyage.DifficultyCount, "배열 복구");
            }
            foreach (int floor in new[] { -1, 31, int.MaxValue })
            {
                Voyage run = new Voyage();
                run.DifficultyBest[3] = floor;
                run.FitLimits();
                Check(run.IsValid() == (floor >= 0) && run.BestReach(3) <= Voyage.FinalFloor, $"기록 층 {floor}");
            }
            foreach (int bits in new[] { -1, 0, 15, 16 })
            {
                Voyage run = new Voyage { DifficultyClears = bits };
                run.FitLimits();
                Check(run.IsValid() == (bits >= 0 && bits <= 15), $"완주 표시 {bits}");
            }
        }

        // 새 난이도를 연 정산만 표시한다. 재완주, 중간 정산, 최고 난이도 완주는 열지 않는다.
        private static void NewDifficultyOnce()
        {
            Voyage run = new Voyage { TutorialDone = true };
            SettleAt(run, 0, 10);
            Check(!run.OpenedDifficulty, "중간 정산");
            SettleAt(run, 0, Voyage.FinalFloor);
            run = Reload(run);
            Check(run.OpenedDifficulty && run.UnlockedDifficulty == 1, "첫 완주 해금");
            Check(run.Home() && run.Start(5) && !run.OpenedDifficulty && run.Settle(false), "출항에서 초기화");
            SettleAt(run, 0, Voyage.FinalFloor);
            Check(run.Cleared && !run.OpenedDifficulty && run.UnlockedDifficulty == 1, "재완주");
            run.UnlockedDifficulty = 3;
            SettleAt(run, 3, Voyage.FinalFloor);
            Check(run.Cleared && !run.OpenedDifficulty, "최고 난이도 완주");
        }

        private static void ForgetRecords(Voyage run)
        {
            run.DifficultyBest = new int[Voyage.DifficultyCount];
            run.DifficultyClears = 0;
        }

        private static void SettleAt(Voyage run, int difficulty, int floor)
        {
            if (run.Phase == VoyagePhase.Result)
            {
                Check(run.Home(), "귀항");
            }
            Check(run.Start(77, difficulty), "기록 검사 출항");
            run.Floor = run.Reached = run.CompletedFloor = floor;
            Check(run.Settle(false), "기록 검사 정산");
        }

        private static void BeforeBoss(Voyage run, int difficulty)
        {
            Check(run.Home() && run.Start(77, difficulty), "보스 검사 출항");
            run.Floor = run.Reached = run.CompletedFloor = Voyage.FinalFloor - 1;
            run.Routes = new[] { StopKind.Boss };
        }

        // 1층에 들어가지 않은 정산으로는 새 지도를 받지 못한다. 들어간 뒤에는 새 지도다.
        private static void SameMapAfterEarlySettle()
        {
            Check(new Voyage().SailSeed(5) == 5, "첫 출항은 새 지도");
            Voyage run = new Voyage { TutorialDone = true };
            Check(run.SailSeed(11) == 11 && run.Start(run.SailSeed(11)), "처음 뽑은 지도");
            string map = JsonSerializer.Serialize(run.Routes);
            Check(run.Settle(false) && run.Home(), "진입 전 정산");
            run = Reload(run);
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 0, Options = new[] { 0 }, Locked = new bool[1] });
            run.Equipped[0] = 0;
            run.Materials = 1_000_000;
            Check(run.Enhance(0), "출항 사이의 강화");
            int drawn = run.RandomState;
            Check(run.SailSeed(12) == 11 && run.Start(run.SailSeed(12)), "앱을 다시 켜도 같은 지도");
            Check(run.RandomState == drawn, "같은 지도로 나가도 강화 결과는 되감기지 않음");
            Check(JsonSerializer.Serialize(run.Routes) == map, "첫 갈림길도 같다");
            Check(run.Enter(0) && run.Settle(true) && run.Home(), "1층 진입 뒤 패배");
            Check(run.SailSeed(13) == 13, "들어간 뒤에는 새 지도");
        }

        // 변조한 값은 거부하거나 한계로 낮춘다. 어느 쪽이든 가격과 재화가 음수로 넘치지 않는다.
        private static void SaveLimits()
        {
            (string name, Action<Voyage, int> set, int limit)[] fields =
            {
                ("층", (run, value) => run.Floor = run.Reached = run.CompletedFloor = value, Voyage.FinalFloor),
                ("휴식 공격력", (run, value) => run.RestPower = value, 100_000),
                ("무기 충전", (run, value) => run.Weapons[0].Charge = value, 100_000),
                ("거래 번호", (run, value) => run.TransactionId = value, 2_000_000_000)
            };
            foreach ((string name, Action<Voyage, int> set, int limit) in fields)
            {
                foreach (int value in new[] { -1, 0, limit, limit + 1, int.MaxValue })
                {
                    Voyage run = new Voyage { TutorialDone = true };
                    Check(run.Start(3), "한계 검사 출항");
                    set(run, value);
                    run.FitLimits();
                    Check(run.IsValid() == (value >= 0 && value <= limit), $"{name} {value}");
                    Check(!run.IsValid() || run.NextFloor > 0, "다음 층 넘침");
                }
            }

            Voyage old = new Voyage { TutorialDone = true };
            Check(old.Start(3) && old.Settle(false) && old.Home(), "이전 기록 준비");
            old.Reached = old.Floor = old.CompletedFloor = 35;
            Check(!old.IsValid(), "30층을 넘는 기록");
            old.FitLimits();
            Check(old.IsValid(), "끝난 항해의 옛 층수로 기록 전체를 버리지 않음");

            Voyage shop = new Voyage { TutorialDone = true };
            Check(shop.Start(3), "가격 검사 출항");
            shop.Routes = new[] { StopKind.Shop };
            Check(shop.Enter(0) && shop.IsValid(), "가격 검사 상점");
            shop.Stock[0].BasePrice = 100_000;
            Check(shop.IsValid() && shop.Price(shop.Stock[0]) > 0, "최고 가격");
            shop.Stock[0].BasePrice = int.MaxValue;
            Check(!shop.IsValid(), "넘치는 가격 거부");

            Voyage dead = new Voyage { TutorialDone = true };
            Check(dead.Start(3), "HP 검사 출항");
            dead.Hp = 0;
            dead.FitLimits();
            Check(!dead.IsValid(), "HP 0은 고치지 않는다");
        }

        // 안내 기록은 거래가 아니다.
        private static void Tips()
        {
            Voyage old = new Voyage { TutorialDone = true };
            Check(old.Start(5), "안내 검사 출항");
            int transaction = old.TransactionId;
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                Check(!old.Seen(tip) && old.MarkSeen(tip) && !old.MarkSeen(tip) && old.Seen(tip), "안내 1회");
            }
            Check(old.TransactionId == transaction, "안내 기록은 거래 번호를 올리지 않는다");
            Check(Reload(old).Seen(StoryTip.Heavy), "안내 기록 저장");
        }

        // 2026-12-23 사용자 결정: 보스 앞에서는 층에 넣지 않는 휴식을 반드시 거친다.
        private static void BossRest()
        {
            for (int boss = Voyage.SectionFloors; boss <= Voyage.FinalFloor; boss += Voyage.SectionFloors)
            {
                Voyage run = NewRun();
                run.Floor = run.Reached = run.CompletedFloor = boss - 1;
                run.Routes = new[] { StopKind.Boss };
                run.Hp = 30;
                Check(run.Enter(0) && run.Phase == VoyagePhase.Rest && run.Floor == boss - 1 &&
                    run.Reached == boss - 1 && run.Hp == 50, $"{boss}층 보스 앞 휴식");
                run = Reload(run);
                Voyage quit = Reload(run);
                Check(quit.Settle(false) && !quit.Cleared, "휴식 중 정산은 완주가 아님");
                Check(run.Rest(false) && run.Phase == VoyagePhase.Map && run.NextFloor == boss, "휴식 뒤 보스 선택");
                run = Reload(run);
                Check(run.Enter(0) && run.Stop == StopKind.Boss && run.Floor == boss, "보스 진입");
                Check(run.BackToMap(), "보스전에서 지도 복귀");
                run = Reload(run);
                int hp = run.Hp;
                Check(run.Enter(0) && run.Phase == VoyagePhase.Fight && run.Floor == boss && run.Hp == hp,
                    "지도 복귀 뒤 휴식 반복 금지");
            }

            // 보스전을 지도로 돌린 이전 기록은 완료 층 뒤에 거래를 마친 층이 남아 있다.
            Voyage old = NewRun();
            old.Floor = old.CompletedFloor = 8;
            old.Frontier = 9;
            old.Reached = 10;
            old.Routes = new[] { StopKind.Boss };
            Check(old.Enter(0) && old.Phase == VoyagePhase.Rest && old.Floor == 8 && old.NextFloor == 10, "이전 기록의 휴식");
            old = Reload(old);
            Check(old.Rest(true) && old.NextFloor == 10, "이전 기록의 휴식 종료");
            old = Reload(old);
            Check(old.Enter(0) && old.Stop == StopKind.Boss && old.Floor == 10, "이전 기록의 보스 진입");
        }

        internal static void Check(bool condition, string detail)
        {
            if (!condition)
            {
                throw new InvalidOperationException(detail);
            }
        }

        // 모델의 공개 필드만 왕복한다. Unity JsonUtility 검사는 별도 진행한다.
        internal static Voyage Reload(Voyage run)
        {
            Check(run.IsValid(), $"저장 전 {run.Phase} {run.Floor}");
            string data = JsonSerializer.Serialize(run, SaveOptions);
            Voyage copy = JsonSerializer.Deserialize<Voyage>(data, SaveOptions);
            Check(copy.IsValid(), $"저장 후 {run.Phase} {run.Floor}");
            Check(data == JsonSerializer.Serialize(copy, SaveOptions), "저장 왕복 데이터");
            return copy;
        }

        // 보상이 줄지 않는 결함이 검사를 멈추지 않고 실패로 끝나게 하는 상한. 정상이면 한참 못 미친다.
        internal const int ClaimLimit = 40;
        internal const int VoyageLimit = 1000;

        internal static void CheckSteps(ref int steps, int limit, string detail) =>
            Check(++steps <= limit, $"{detail}: {limit}번 안에 끝나지 않음");

        internal static Voyage NewRun(int seed = 1219)
        {
            Voyage run = new Voyage { TutorialDone = true };
            Check(run.Start(seed), "등록 권총 출항");
            return run;
        }

        internal static void Visit(Voyage run, StopKind kind)
        {
            run.Routes = new[] { kind };
            Check(run.Enter(0) && run.Stop == kind, $"입장 {kind}");
        }

        private static void FirstVoyage()
        {
            Voyage run = Reload(new Voyage());
            Check(!run.Start(9, 1) && !run.Start(9, 0, 10), "첫 항해 우회 금지");
            Check(run.Start(9) && run.Phase == VoyagePhase.Fight && run.Weapons.Count == 1, "첫 출항");
            Check(!run.ChooseFirst(10) && !run.TutorialDone, "승리 전 선택 금지");
            Check(run.BackToMap() && run.Floor == 0 && run.Enter(0), "첫 전투 복귀");
            Check(run.Win() && !run.Win() && run.Phase == VoyagePhase.FirstChoice, "첫 승리 대기");
            Voyage other = Reload(run);
            Check(other.Settle(false) && other.Earned == 0 && other.Home() && other.Start(10), "미확정 보상 정산 제외");
            Check(!other.TutorialDone && other.Win() && other.ChooseFirst(0) && other.Owns(0), "샷건");
            run = Reload(run);
            Check(!run.SelectPack(0) && !run.ChooseFirst(2) && run.ChooseFirst(10), "활 선택");
            Check(!run.ChooseFirst(0) && run.TutorialDone && run.Owns(10) &&
                run.Weapons.Count == 2 && !run.Owns(0), "첫 항해 선택 1회");
            Check(run.SelectPack(0) && run.Phase == VoyagePhase.Map && run.CompletedFloor == 1, "첫 승리 완료");
            Check(run.Settle(false) && run.Home() && run.Start(23, 0, 10), "영구 등록 출항");
            Check(run.Phase == VoyagePhase.Map && run.Gold == 0, "출항 중복 보상 금지");
        }

        private static void RewardGroups()
        {
            Voyage run = NewRun();
            Visit(run, StopKind.Elite);
            Check(run.Win() && run.Packs.Count == 1, "정예 보상");
            int request = run.BeginAd();
            Check(request != 0 && run.BeginAd() == 0 && !run.SelectPack(0), "광고 중 입력");
            run = Reload(run);
            Check(run.FinishAd(request, false) && run.Ads[0] == 3 && run.Packs.Count == 1, "광고 실패");
            for (int i = 1; i <= 3; i++)
            {
                request = run.BeginAd();
                Check(run.FinishAd(request, true) && !run.FinishAd(request, true), "콜백 1회");
                Check(run.Packs.Count == i + 1 && run.Ads[0] == 3 - i, "묶음 누적");
                foreach (int id in run.Packs[i].Relics)
                {
                    Check(!run.Packs[i - 1].Relics.Contains(id) && Voyage.RelicGrade(id) <= 3, "직전 묶음 제외");
                }
            }
            run = Reload(run);
            Check(!run.CanAd && run.BeginAd() == 0 && run.Ads[1] == 3 && run.Ads[2] == 3, "그룹별 한도");
            int expected = run.Packs[1].Gold;
            int choice = run.Packs[1].Relics[0];
            Check(run.SelectPack(1) && !run.SelectPack(2) && run.Gold == expected && run.Relics.Count == 0, "묶음 선택");
            run = Reload(run);
            Check(run.ChooseRelic(0) && !run.ChooseRelic(0) && run.Relics.Count == 1 && run.Relics[0] == choice, "유물 선택");
            Visit(run, StopKind.Boss);
            Check(run.Win() && run.CanAd && run.AdGroup == 1, "보스 광고 독립");
            Check(run.Packs[0].Relics.TrueForAll(id => Voyage.RelicGrade(id) >= 2 && id != choice), "보스 등급");
            Check(run.SelectPack(0) && run.ChooseRelic(-1) && run.Relics.Count == 1, "유물 포기");

            Voyage sparse = NewRun();
            int[] grades = new int[5];
            for (int i = 0; i < Voyage.RelicNames.Length; i++)
            {
                grades[Voyage.RelicGrade(i)]++;
            }
            Check(Voyage.RelicEffects.Length == Voyage.RelicNames.Length && string.Join("/", grades) == "4/5/6/5/4", "유물 24종");
            var bag = new Voyage();
            bag.Relics.AddRange(new[] { 1, 4, 10, 17, 18, 19, 20, 21, 22, 23 });
            Check(bag.StartArmor == 11 && bag.AttackPercent == 35 && bag.StartFever == 30 && bag.WaterBonus == 1 &&
                bag.FireBonus == 4 && bag.LightningBonus == 2 && bag.FeverExtra == 1 && bag.ChainDouble, "유물 효과");
            for (int i = 0; i < Voyage.RelicNames.Length; i++)
            {
                if (i != 2)
                {
                    sparse.RelicHistory.Add(i);
                }
            }
            Visit(sparse, StopKind.Elite);
            Check(sparse.Win() && sparse.Packs[0].Relics.Count == 1 && sparse.SelectPack(0) &&
                sparse.ChooseRelic(0) && sparse.ConsumableRevives == 1, "유일한 유물");
            Visit(sparse, StopKind.Elite);
            Check(sparse.ConsumeRevives(1) && sparse.ConsumableRevives == 0 && sparse.RelicHistory.Contains(2), "소모 이력");
            Check(sparse.Win() && sparse.Packs[0].Relics.Count == 0 && sparse.SelectPack(0) &&
                sparse.Phase == VoyagePhase.Map, "후보 소진 시 생략");
        }

        private static void VerifyStock(Voyage run)
        {
            Check(run.Stock.Count == 10, "상점 10칸");
            ProductKind[] kinds =
            {
                ProductKind.Weapon, ProductKind.Weapon, ProductKind.Equipment, ProductKind.Relic,
                ProductKind.Potion, ProductKind.Potion
            };
            HashSet<string> products = new HashSet<string>();
            for (int i = 0; i < run.Stock.Count; i++)
            {
                Product item = run.Stock[i];
                Check(i >= 6 || item.Kind == kinds[i], "보장 칸 유지");
                if (!item.Sold)
                {
                    Check(products.Add($"{item.Kind}/{item.Code}"), "동일 판매 금지");
                    Check(run.Discount(item) <= 70 && run.Price(item) > 0, "상점 가격");
                }
            }
        }

        private static void ShopCarry()
        {
            Voyage run = NewRun();
            Visit(run, StopKind.Shop);
            VerifyStock(run);
            run.Gold = 1000;
            Check(run.Buy(0) && !run.Buy(0) && run.Stock[0].Sold, "구매 완료");
            int spent = run.Gold;
            Check(run.Buy(2) && run.Decline() && run.Gold == spent && run.Inventory.Count == 0, "구매 취소");
            Check(run.LockStock(1), "상품 잠금");
            Product locked = run.Stock[1];
            int fee = run.RefreshCost;
            Check(run.Refresh() && run.RefreshCost > fee && run.Gold == spent - fee, "골드 갱신 비용");
            int ad = run.BeginAd();
            Check(!run.Refresh() && !run.LeaveShop() && run.FinishAd(ad, true), "광고 갱신");
            Check(run.Stock[0].Sold && run.Stock[1] == locked && run.GoldRefreshes == 1 && run.Ads[2] == 2, "잠금·품절 보존");
            VerifyStock(run);
            for (int i = 2; i < 10; i++)
            {
                Check(run.LockStock(i), "잠금");
            }
            Check(!run.CanRefresh && !run.CanAd && !run.Refresh() && run.LeaveShop(), "갱신 불가");
            run = Reload(run);
            Check(run.Phase == VoyagePhase.Carry && !run.ConfirmCarry(new[] { 1, 1 }) &&
                !run.ConfirmCarry(new[] { 1, 2, 3, 4 }) && run.ConfirmCarry(new[] { 1, 4, 5 }), "이월 선택");
            run = Reload(run);
            Visit(run, StopKind.Shop);
            VerifyStock(run);
            Check(run.RefreshCost == fee && run.Stock[6].Carried && run.Stock[6].BasePrice == locked.BasePrice &&
                run.Stock[6].Discount == locked.Discount && run.Stock[6].Code == locked.Code, "이월 가격·종류");
            Check(run.LockStock(6) && run.LockStock(6) && run.LockStock(0) && run.LeaveShop() &&
                run.Carried.Count == 1, "재이월 금지 및 자동 이월");
        }

        private static void FullInventory()
        {
            Voyage run = NewRun();
            Visit(run, StopKind.Shop);
            run.Gold = 5000;
            while (run.Weapons.Count < 6)
            {
                run.Weapons.Add(new VoyageWeapon { Code = 2 });
            }
            run.Weapons[0].Charge = 1;
            Check(run.Swap(0, 2) && run.Weapons[2].Charge == 1, "무기 상태와 순서 이동");
            run.Stock[0].Code = 14;
            Check(run.Buy(0) && run.Phase == VoyagePhase.Claim && !run.Accept(6), "무기 교체 대기");
            run = Reload(run);
            Check(run.Decline() && run.Gold == 5000 && !run.Owns(14), "무기 거절");
            Check(run.Buy(0) && run.Accept(0) && run.Direct[14] && run.Owns(14), "기본 무기 교체");
            run.Stock[1].Code = 14;
            Check(run.Buy(1) && run.Decline(), "중복 무기 거절");
            int coins = run.Coins;
            Check(run.Buy(1) && run.Accept(1) && run.Coins == coins && run.Shards[2] == 0 && run.Weapons.Count == 6,
                "중복 무기는 컬렉션에 더하는 것이 없음");
            run.Potions = new[] { 0, 1, 1 };
            int gold = run.Gold;
            Check(run.Buy(4), "포션 교체 대기");
            Voyage damaged = Reload(run);
            damaged.Potions[0] = -1;
            Check(!damaged.IsValid(), "빈 칸을 교체하는 손상 기록 거부");
            Check(run.Decline() && run.Gold == gold, "포션 구매 취소");
            Check(run.Buy(4) && run.Accept(2) && run.Potions[2] == run.Stock[4].Code, "포션 교체");
            run.Hp = 30;
            Check(!run.UsePotion(1) && run.UsePotion(0) && run.Hp == 60 && run.Discard(1), "상점 체력만 허용");
            Check(run.Buy(2) && run.Accept(0) && run.Inventory.Count == 1 && !run.Dismantle(0), "항해 중 즉시 착용");
        }

        private static void Equipment()
        {
            Voyage run = new Voyage { Materials = 9999, Coins = 200 };
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 4, Options = new[] { 1, 1, 2 }, Locked = new bool[3] });
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 0, Options = new[] { 0 }, Locked = new bool[1] });
            Check(!run.Enhance(0) && run.Equip(0) && run.KeepArmor, "장비 유무·고유 능력");
            Check(run.ToggleOption(0, 0) && run.ToggleOption(0, 1) && run.RerollCost(0) == 40, "옵션 잠금 비용");
            Check(run.Reroll(0) && run.Inventory[0].Options[2] != 1 && run.StartArmor >= 10, "옵션 중복 제한");
            for (int i = 0; i < 10; i++)
            {
                Check(run.Enhance(0) && run.Levels[0] == i + 1, "초기 확정 강화");
            }
            run.Levels[0] = 20;
            // LCG의 다음 추첨값은 62로, +21의 성공 구간 0~39 밖이다.
            run.RandomState = 1000;
            int balance = run.Materials;
            int cost = run.EnhanceCost(0);
            Check(run.EnhanceChance(0) == 40 && run.Enhance(0) && run.Levels[0] == 20 &&
                run.Materials == balance - cost, "강화 실패 재료만 소모");
            Check(run.Equip(1) && run.Levels[0] == 20 && !run.KeepArmor && run.EnhanceCost(0) == cost, "등급 교체");
            Check(run.Dismantle(0) && run.Equipped[0] == 0 && run.Dismantle(0) &&
                run.Levels[0] == 20 && !run.Enhance(0), "슬롯 단계 영구 유지");
            Reload(run);
        }

        private static void Collection()
        {
            Voyage run = new Voyage { TutorialDone = true };
            // 이전 기록의 어느 속성 칸이든 켜져 있으면 보유다.
            run.Registered[14 * 5 + 4] = true;
            Check(run.Owns(14) && !run.Owns(26) && !run.Complete(2) && run.StartCost(14) == 20, "한 칸 등록은 보유");
            run.Registered[26 * 5 + 1] = true;
            Check(run.Complete(2) && run.StartCost(14) == 10 && run.StartCost(26) == 30, "완성 할인");
            Check(!run.Start(5, 0, 14), "보석 부족");
            run.Coins = 10;
            Check(run.Start(5, 0, 14) && run.Coins == 0 && run.Enter(0) && run.BackToMap() && run.Enter(0), "출항비 1회");
            Check(run.Settle(true) && run.Coins == 0 && run.Owns(14), "패배 후 등록 유지");
        }

        // 속성이 있던 기록의 1회 변환. 진행 중 항해는 정산하고 출항비를 돌려주며 조각은 보석이 된다.
        private static void RetireElements()
        {
            Voyage port = new Voyage { TutorialDone = true, Coins = 4 };
            port.Shards[2] = 5;
            port.Shards[10] = 2;
            port.RetireElements();
            Check(port.Coins == 27 && port.Shards.Sum() == 0 && port.Phase == VoyagePhase.Port, "조각 7개는 보석 23개");
            port.RetireElements();
            Check(port.Coins == 27, "조각 환산 1회");

            // 전투 밖의 항해는 바로 정산하고 할인 없는 출항비를 돌려준다.
            Voyage map = PaidVoyage();
            // 옛 할인 조건을 모두 채워도 정가를 돌려준다.
            for (int tier = 2; tier < 36; tier += 12)
            {
                for (int cell = 0; cell < 5; cell++)
                {
                    map.Registered[tier * 5 + cell] = true;
                }
            }
            Voyage expected = Reload(map);
            Check(expected.Settle(false), "기존 정산");
            map.RetireElements();
            Check(map.IsValid() && map.Phase == VoyagePhase.Result && !map.UpdatePending && map.UpdateRefund == 20 &&
                map.Coins == expected.Coins + 20 && map.MilestoneBonus > 0, "바로 정산과 정가 반환");
            int coins = map.Coins;
            map.RetireElements();
            Check(map.Coins == coins, "정산과 반환 1회");

            // 전투 중이면 전투와 보상을 마친 뒤 정산한다. 저장해도 대기가 남는다.
            Voyage fight = PaidVoyage();
            Visit(fight, StopKind.Normal);
            coins = fight.Coins;
            fight.RetireElements();
            Check(fight.Phase == VoyagePhase.Fight && fight.UpdatePending && fight.Coins == coins, "전투는 이어 한다");
            fight = Reload(fight);
            fight.RetireElements();
            Check(fight.UpdatePending && fight.Win() && fight.Phase == VoyagePhase.Reward, "다시 읽어도 대기");
            fight = Reload(fight);
            coins += FinishRewards(fight);
            Check(fight.Phase == VoyagePhase.Result && !fight.UpdatePending && !fight.Cleared &&
                fight.Coins == coins + fight.Earned + fight.MilestoneBonus + 20, "보상 뒤 정산과 반환");
            coins = fight.Coins;
            fight = Reload(fight);
            Check(fight.UpdateNotice && fight.UpdateRefund == 20, "확인 전 안내는 저장에 남는다");
            fight.RetireElements();
            Check(fight.Coins == coins && !fight.Settle(false), "반환 1회");

            // 패배와 보상 중 포기도 반환한다.
            Voyage lost = PaidVoyage();
            Visit(lost, StopKind.Normal);
            lost.RetireElements();
            coins = lost.Coins;
            Check(lost.Settle(true) && lost.Defeated && lost.UpdateRefund == 20 &&
                lost.Coins == coins + lost.Earned + lost.MilestoneBonus + 20, "패배 정산과 반환");

            Voyage quit = PaidVoyage();
            Visit(quit, StopKind.Normal);
            quit.RetireElements();
            Check(quit.Win(), "승리");
            coins = quit.Coins;
            Check(quit.Settle(false) && quit.Coins == coins + quit.Earned + quit.MilestoneBonus + 20, "포기 반환");

            // 마지막 보스까지 마친 항해는 반환하지 않는다. 보스 앞 휴식은 전투가 아니라 바로 정산한다.
            Voyage rest = PaidVoyage();
            rest.Floor = rest.Reached = rest.CompletedFloor = Voyage.FinalFloor - 1;
            rest.Routes = new[] { StopKind.Boss };
            Check(rest.Enter(0) && rest.BeforeBoss, "보스 앞 휴식");
            Voyage clear = Reload(rest);
            rest.RetireElements();
            Check(rest.IsValid() && rest.Phase == VoyagePhase.Result && rest.UpdateRefund == 20, "보스 앞 정산");
            Check(clear.Rest(false) && clear.Enter(0) && clear.Phase == VoyagePhase.Fight, "마지막 보스");
            clear.RetireElements();
            Check(clear.Win(), "마지막 승리");
            coins = clear.Coins + FinishRewards(clear);
            Check(clear.Cleared && clear.UpdateNotice && clear.UpdateRefund == 0 &&
                clear.Coins == coins + clear.Earned + clear.MilestoneBonus, "완주는 안내만");
        }

        // 보석 20을 내고 나선 12층 지도의 T2 항해다.
        private static Voyage PaidVoyage()
        {
            Voyage run = new Voyage { TutorialDone = true, Coins = 25 };
            run.Registered[14 * 5 + 1] = true;
            Check(run.Start(5, 0, 14) && run.Coins == 5, "T2 출항");
            run.Floor = run.Reached = run.CompletedFloor = 12;
            run.Gold = 200;
            // 이전 형식의 출항 기록은 무기 번호 × 5 + 속성 + 1이다.
            run.LastLoadout = 14 * 5 + 2;
            return run;
        }

        // 남은 보상을 끝까지 받고 묶음에서 받은 보석을 돌려준다.
        private static int FinishRewards(Voyage run)
        {
            int gems = 0;
            int steps = 0;
            while (run.Phase != VoyagePhase.Result)
            {
                CheckSteps(ref steps, ClaimLimit, "남은 보상 받기");
                if (run.Phase == VoyagePhase.Reward)
                {
                    gems += run.Packs[0].Coins;
                    Check(run.SelectPack(0), "보상 선택");
                }
                else if (run.Phase == VoyagePhase.Relic)
                {
                    Check(run.ChooseRelic(-1), "유물 건너뛰기");
                }
                else
                {
                    Check(run.Phase == VoyagePhase.Claim &&
                        (run.Pending.Kind == ProductKind.Equipment ? run.Accept(1) : run.Decline()), "교체");
                }
            }
            return gems;
        }

        private static void Checkpoint()
        {
            Voyage run = NewRun(41);
            for (int i = 1; i <= 4; i++)
            {
                Visit(run, StopKind.Normal);
                Check(run.Win() && run.SelectPack(0), "완료 전투");
            }
            Visit(run, StopKind.Normal);
            Voyage copy = Reload(run);
            Check(copy.CompletedFloor == 4 && copy.Floor == 5 && copy.BackToMap() &&
                copy.Floor == 4 && run.Phase == VoyagePhase.Fight, "완료 지도와 진행 전투 구분");
            Voyage withShop = Reload(copy);
            Visit(withShop, StopKind.Shop);
            withShop.Gold = 500;
            Check(withShop.Buy(4) && withShop.LeaveShop(), "5층 상점 거래");
            int paidBalance = withShop.Gold;
            int purchased = withShop.Potions[0];
            Visit(withShop, StopKind.Normal);
            Check(withShop.Floor == 6 && withShop.BackToMap(), "6층 전투 복구 거절");
            withShop = Reload(withShop);
            Check(withShop.Floor == 4 && withShop.NextFloor == 6 && withShop.Frontier == 5 &&
                withShop.Gold == paidBalance && withShop.Potions[0] == purchased, "4층 완료 지도와 5층 거래 보존");
            Check(withShop.Enter(0) && withShop.Floor == 6 && withShop.Phase == VoyagePhase.Fight &&
                withShop.BackToMap() && withShop.Enter(0) && withShop.Win() && withShop.SelectPack(0) &&
                withShop.CompletedFloor == 6 && withShop.NextFloor == 7, "상점 재입장 없이 다음 전투 완료");
            copy.Fever = 130;
            copy.Hp = 30;
            Visit(copy, StopKind.Rest);
            copy = Reload(copy);
            Check(copy.RestBefore == 30 && copy.RestAfter == 50 && copy.Rest(true) &&
                !copy.Rest(false) && copy.AttackPercent == 10 && copy.Fever == 130, "휴식 1회");
            // 종류를 나누기 전에 출항한 항해는 화물만 만난다.
            copy.ChartRule = 2;
            Visit(copy, StopKind.Event);
            int oldGold = copy.Gold;
            Check(copy.EventChoice(true) && !copy.EventChoice(true) && copy.Gold == oldGold + 50 &&
                copy.Hp == 40 && !copy.UsePotion(0), "이벤트 거래");
            run.Gold = 100;
            Voyage defeat = Reload(run);
            Check(defeat.Settle(true) && defeat.Converted == 7, "패배 70% 환산");
            Check(!run.Settle(false) && run.Active && run.Gold == 100, "전투 중 자발 정산 금지");
            Check(run.BackToMap() && !run.Settle(true), "전투 밖 패배 정산 금지");
            Check(run.Settle(false) && run.Converted == 10 && run.Earned == 12, "자발 종료 전액 대상");
            run = Reload(run);
            Check(!run.Settle(false) && run.Coins == 12 && run.Weapons.Count == 0 && run.Fever == 0, "중복 정산 차단");
            Check(run.Home() && run.Start(88) && run.Ads[0] == 3, "새 항해 초기화");
        }

        // 칸 수, 배분 상한, 연결(1~2개, 고립 없음, 교차 없음)을 시드마다 검사한다.
        private static void VerifyChart(SeaSection chart)
        {
            int shops = 0;
            int events = 0;
            int elites = 0;
            int specials = 0;
            for (int i = 0; i < Voyage.SectionFloors; i++)
            {
                int floor = chart.First + i;
                StopKind[] stops = chart.Stops[i];
                bool boss = Voyage.IsBossFloor(floor);
                bool opening = i == 0;
                Check(boss ? stops.Length == 1 && stops[0] == StopKind.Boss :
                    opening ? stops.Length >= 1 && stops.Length <= 2 :
                    stops.Length >= 2 && stops.Length <= Voyage.MaxNodes, $"칸 수 {floor}층");
                Check(!opening || Array.TrueForAll(stops, stop => stop == StopKind.Normal), "구간 첫 층은 일반전");
                Check(i < 3 || boss || stops.Length == new[] { 3, 4, 5, 5, 4, 3 }[i - 3], $"4~9번째 층 칸 수 {floor}층");
                Check((Array.IndexOf(stops, StopKind.Rest) >= 0) == (i == 2 || i == 5 || i == 8), $"휴식 층 {floor}");
                Check(boss || Array.IndexOf(stops, StopKind.Boss) < 0, "보스는 10층에만 배치");
                foreach (StopKind stop in stops)
                {
                    shops += stop == StopKind.Shop ? 1 : 0;
                    events += stop == StopKind.Event ? 1 : 0;
                    elites += stop == StopKind.Elite ? 1 : 0;
                    specials += stop == StopKind.Special ? 1 : 0;
                }
                if (i == Voyage.SectionFloors - 1)
                {
                    continue;
                }
                int[][] links = chart.Links[i];
                int reached = -1;
                Check(links.Length == stops.Length, "칸마다 연결");
                foreach (int[] targets in links)
                {
                    Check(targets.Length >= 1 && targets.Length <= 2, "연결 1~2개");
                    // 앞 칸보다 왼쪽으로 가지 않고 빈 칸을 건너뛰지 않으면 교차와 고립이 없다.
                    Check(targets[0] >= Math.Max(0, reached) && targets[0] <= reached + 1, "교차·고립 없음");
                    Check(targets.Length == 1 || targets[1] == targets[0] + 1, "이웃한 칸 연결");
                    reached = targets[targets.Length - 1];
                }
                Check(reached == chart.Stops[i + 1].Length - 1, "모든 칸에 들어오는 길");
            }
            Check(shops >= 1 && events >= 1 && elites >= 1 && specials >= 1, "종류마다 한 칸 이상");
            Check(shops <= Voyage.MaxShops && events <= Voyage.MaxEvents && elites <= Voyage.MaxElites &&
                specials <= Voyage.MaxSpecials, "배분 상한");
            // 휴식 세 칸을 더해도 일반전이 남아야 한다.
            int middle = 0;
            for (int i = 1; i < Voyage.SectionFloors - 1; i++)
            {
                middle += chart.Stops[i].Length;
            }
            Check(shops + events + elites + specials <= middle / 2, "특수한 칸은 절반 이하");
        }

        // 지도는 전투·보상의 난수와 무관하고, 기록이 없는 이전 저장의 선택지는 유지한다.
        private static void SectionMaps()
        {
            for (int seed = -500; seed < 1500; seed++)
            {
                for (int floor = 1; floor <= Voyage.FinalFloor; floor += Voyage.SectionFloors)
                {
                    VerifyChart(Voyage.Chart(seed, floor));
                }
            }
            Voyage run = NewRun(88);
            Voyage other = NewRun(88);
            other.RandomState = 5;
            for (int floor = 1; floor <= Voyage.FinalFloor; floor++)
            {
                Check(string.Join(",", run.MapStops(floor)) == string.Join(",", other.MapStops(floor)), "시드 고정 지도");
            }
            int state = run.RandomState;
            Visit(run, StopKind.Event);
            Check(run.EventChoice(false) && run.RandomState == state, "지도 생성은 난수를 쓰지 않음");

            // 이전 방식의 선택지 세 개와 기록 없는 지난 층.
            run.Steps.Clear();
            run.Routes = new[] { StopKind.Normal, StopKind.Rest, StopKind.Shop };
            run = Reload(run);
            Check(!run.OnChart && string.Join(",", run.Routes) == "Normal,Rest,Shop", "제시한 선택지 유지");
            Check(run.Enter(1) && run.Stop == StopKind.Rest && run.Step(1) == -1 && run.Step(2) >= 0 &&
                run.Rest(false) && run.OnChart, "이전 저장에서 지도 연결로 이어 하기");
        }

        private static void LongRoutes()
        {
            for (int difficulty = 0; difficulty < 4; difficulty++)
            {
                Voyage run = new Voyage { TutorialDone = true, UnlockedDifficulty = difficulty };
                Check(run.Start(1219 + difficulty, difficulty), "난이도 출항");
                string[] shown = new string[Voyage.FinalFloor + 1];
                for (int floor = 1; floor <= Voyage.FinalFloor; floor++)
                {
                    Check(run.IsValid() && run.Phase == VoyagePhase.Map && run.NextFloor == floor, "다음 지도");
                    // 구간에 들어설 때 보여 준 10층이 뒤에 실제로 제시되는 칸과 같아야 한다.
                    if (floor == Voyage.SectionStart(floor))
                    {
                        Check(floor % Voyage.SectionFloors == 1, "구간 첫 층");
                        for (int ahead = floor; ahead < floor + Voyage.SectionFloors; ahead++)
                        {
                            shown[ahead] = string.Join(",", run.MapStops(ahead));
                        }
                    }
                    Check(string.Join(",", run.MapStops(floor)) == shown[floor] && run.OnChart, "보여 준 지도 유지");
                    if (Voyage.IsBossFloor(floor))
                    {
                        Check(run.Enter(0) && run.Phase == VoyagePhase.Rest && run.Floor == floor - 1, "보스 앞 휴식");
                        run = Reload(run);
                        Check(run.Rest(false) && run.NextFloor == floor && run.OnChart, "휴식은 층에 넣지 않음");
                    }
                    int[] nodes = run.NextNodes();
                    int branch = floor % run.Routes.Length;
                    int node = nodes[branch];
                    StopKind chosen = run.MapStops(floor)[node];
                    Check(run.Enter(branch) && run.Stop == chosen && run.Step(floor) == node, "연결을 따른 이동");
                    Check((floor % 10 == 0) == (run.Stop == StopKind.Boss), "보스 주기");
                    switch (run.Phase)
                    {
                        case VoyagePhase.Shop:
                            Check(run.LeaveShop(), "상점 퇴장");
                            break;
                        case VoyagePhase.Event:
                            Check(run.EventChoice(false), "이벤트 통과");
                            break;
                        case VoyagePhase.Rest:
                            Check(run.Rest(false), "휴식 회복");
                            break;
                        default:
                            Check(run.Win(), "승리");
                            run = Reload(run);
                            Check(run.SelectPack(0), "묶음 확정");
                            if (run.Phase == VoyagePhase.Relic)
                            {
                                Check(run.ChooseRelic(0), "유물 확정");
                            }
                            int steps = 0;
                            while (run.Phase == VoyagePhase.Claim)
                            {
                                CheckSteps(ref steps, ClaimLimit, "획득 확정 반복");
                                run = Reload(run);
                                Check(run.Accept(0), "획득 확정");
                            }
                            break;
                    }
                    Check(run.UnlockedDifficulty == Math.Min(3, difficulty + (floor >= Voyage.FinalFloor ? 1 : 0)),
                        "완주 후 순차 해금");
                    Check(run.Cleared == (floor == Voyage.FinalFloor), "30층 전 완주 금지");
                }
                // 마지막 보스 보상까지 받은 잔액을 전액 환산 대상으로 한 번만 정산한다.
                run = Reload(run);
                Check(run.Phase == VoyagePhase.Result && run.Cleared && !run.Defeated && run.Reached == Voyage.FinalFloor &&
                    run.SettledGold > 0 && run.Converted == run.SettledGold * (10 + difficulty * 2) / 100 &&
                    run.Earned == run.Converted + run.Performance && !run.Settle(false), "30층 완주 정산");
                Check(run.Home() && run.Start(7, difficulty) && !run.Cleared, "완주 후 새 항해");
            }
        }
    }
}
