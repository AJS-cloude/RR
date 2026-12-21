using System;
using System.Collections.Generic;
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
        }

        private static void Check(bool condition, string detail)
        {
            if (!condition)
            {
                throw new InvalidOperationException(detail);
            }
        }

        // 모델의 공개 필드만 왕복한다. Unity JsonUtility 검사는 별도 진행한다.
        private static Voyage Reload(Voyage run)
        {
            Check(run.IsValid(), $"저장 전 {run.Phase} {run.Floor}");
            string data = JsonSerializer.Serialize(run, SaveOptions);
            Voyage copy = JsonSerializer.Deserialize<Voyage>(data, SaveOptions);
            Check(copy.IsValid(), $"저장 후 {run.Phase} {run.Floor}");
            Check(data == JsonSerializer.Serialize(copy, SaveOptions), "저장 왕복 데이터");
            return copy;
        }

        private static Voyage NewRun(int seed = 1219)
        {
            Voyage run = new Voyage { TutorialDone = true };
            Check(run.Start(seed), "등록 권총 출항");
            return run;
        }

        private static void Visit(Voyage run, StopKind kind)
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
            Check(!other.TutorialDone && other.Win() && other.ChooseFirst(0) && other.Known(0, Element.Water), "샷건");
            run = Reload(run);
            Check(!run.SelectPack(0) && !run.ChooseFirst(2) && run.ChooseFirst(10), "활 선택");
            Check(!run.ChooseFirst(0) && run.TutorialDone && run.Known(10, Element.Wind) &&
                run.Weapons.Count == 2 && !run.Known(0, Element.Water), "첫 항해 선택 1회");
            Check(run.SelectPack(0) && run.Phase == VoyagePhase.Map && run.CompletedFloor == 1, "첫 승리 완료");
            Check(run.Settle(false) && run.Home() && run.Start(23, 0, 10, Element.Wind), "영구 등록 출항");
            Check(run.Phase == VoyagePhase.Map && run.Shards[10] == 0 && run.Gold == 0, "출항 중복 보상 금지");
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
                    Check(products.Add($"{item.Kind}/{item.Code}/{item.Element}"), "동일 판매 금지");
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
                run.Weapons.Add(new VoyageWeapon { Code = 2, Element = Element.Fire });
            }
            run.Weapons[0].Charge = 1;
            Check(run.Swap(0, 2) && run.Weapons[2].Charge == 1, "무기 상태와 순서 이동");
            run.Stock[0].Code = 14;
            run.Stock[0].Element = Element.Water;
            Check(run.Buy(0) && run.Phase == VoyagePhase.Claim && !run.Accept(6), "무기 교체 대기");
            run = Reload(run);
            Check(run.Decline() && run.Gold == 5000 && !run.Known(14, Element.Water) && run.Shards[2] == 0, "무기 거절");
            Check(run.Buy(0) && run.Accept(0) && run.Direct[14] && run.Known(14, Element.Water), "기본 무기 교체");
            run.Stock[1].Code = 14;
            run.Stock[1].Element = Element.Water;
            Check(run.Buy(1) && run.Decline() && run.Shards[2] == 0, "중복 무기 거절");
            Check(run.Buy(1) && run.Accept(1) && run.Shards[2] == 2 && run.Weapons.Count == 6, "T2 조각 공유");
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
            run.Shards[2] = 30;
            Check(!run.Unlock(14) && !run.Exchange(2), "상위 티어·종류 간 교환 잠금");
            for (int i = 0; i < 4; i++)
            {
                Check(run.Unlock(2), "누락 속성 추첨");
            }
            Check(!run.Unlock(2) && run.Shards[2] == 18, "보유 속성 제외");
            for (int code = 14; code <= 26; code += 12)
            {
                run.Direct[code] = true;
                Array.Fill(run.Registered, true, code * 5, 5);
            }
            Check(run.Complete(2) && run.StartCost(14) == 10 && run.StartCost(26) == 30, "완성 할인");
            Check(!run.Start(5, 0, 14) && run.Exchange(2, 0) && run.Shards[0] == 1 && run.Exchange(2), "조각 교환");
            Check(run.Start(5, 0, 14) && run.Coins == 0 && run.Enter(0) && run.BackToMap() && run.Enter(0), "출항비 1회");
            Check(run.Settle(true) && run.Coins == 0 && run.Known(14, Element.Fire), "패배 후 등록 유지");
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

        private static void LongRoutes()
        {
            for (int difficulty = 0; difficulty < 4; difficulty++)
            {
                Voyage run = new Voyage { TutorialDone = true, UnlockedDifficulty = difficulty };
                Check(run.Start(1219 + difficulty, difficulty), "난이도 출항");
                for (int floor = 1; floor <= Voyage.FinalFloor; floor++)
                {
                    Check(run.IsValid() && run.Phase == VoyagePhase.Map && run.NextFloor == floor, "다음 지도");
                    Check(run.Enter(floor % run.Routes.Length), "분기 이동");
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
                            while (run.Phase == VoyagePhase.Claim)
                            {
                                run = Reload(run);
                                Check(run.Accept(0), "획득 확정");
                            }
                            break;
                    }
                    Check(run.UnlockedDifficulty == Math.Min(3, difficulty + (floor >= 10 ? 1 : 0)), "순차 해금");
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
