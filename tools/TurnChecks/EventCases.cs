using System;
using System.Collections.Generic;
using System.Linq;
using Subcom.Realtime;
using static Subcom.Turns.ProgressCases;

namespace Subcom.Turns
{
    /// <summary>이벤트 7종, 특수 전투 3종, 공격력 나머지 누적의 검사.</summary>
    public static class EventCases
    {
        public static void Run()
        {
            Shares();
            NoRepeats();
            Trades();
            Smith();
            Treasures();
            Remainder();
        }

        private static Voyage At(StopEvent kind)
        {
            for (int seed = 1; seed < 500; seed++)
            {
                Voyage run = NewRun(seed);
                Visit(run, StopKind.Event);
                if (run.Happening == kind)
                {
                    return run;
                }
            }
            throw new InvalidOperationException("나오지 않는 이벤트 " + kind);
        }

        private static void Shares()
        {
            var events = new int[7];
            var treasures = new int[4];
            for (int seed = 1; seed <= 6000; seed++)
            {
                Voyage run = NewRun(seed);
                treasures[(int)run.TreasureAt(1 + seed % 30, seed % 5)]++;
                int state = run.RandomState;
                Visit(run, StopKind.Event);
                events[(int)run.Happening]++;
                Check(run.RandomState == state && Reload(run).Happening == run.Happening, "종류는 난수를 쓰지 않고 복원해도 같다");
                run.ChartRule = 3;
                Check(run.Happening != StopEvent.WarmCloud, "규칙 3으로 출항한 항해는 이전 6종");
                run.ChartRule = 2;
                Check(run.Happening == StopEvent.Cargo && run.TreasureAt(5, 1) == TreasureKind.Mixed, "진행 중이던 항해는 이전 규칙");
            }
            Check(events.All(n => n > 720 && n < 1000), "이벤트 같은 확률 " + string.Join(",", events));
            Check(treasures[0] == 0 && treasures.Skip(1).All(n => n > 1800 && n < 2200), "특수 전투 같은 확률 " + string.Join(",", treasures));
        }

        // 이벤트를 가장 많이 만나는 길로 끝까지 가며 겹치는지 본다.
        private static void NoRepeats()
        {
            int most = 0;
            for (int seed = 1; seed <= 400; seed++)
            {
                Voyage run = NewRun(seed);
                var met = new List<StopEvent>();
                int steps = 0;
                while (run.Active)
                {
                    CheckSteps(ref steps, VoyageLimit, "이벤트 항해 완주");
                    switch (run.Phase)
                    {
                        case VoyagePhase.Map: Check(run.Enter(Math.Max(0, Array.IndexOf(run.Routes, StopKind.Event))), "이동"); break;
                        case VoyagePhase.Fight: Check(run.Win(), "승리"); break;
                        case VoyagePhase.Reward: Check(run.SelectPack(0), "묶음"); break;
                        case VoyagePhase.Relic: Check(run.ChooseRelic(0), "유물"); break;
                        case VoyagePhase.Claim: Check(run.Pending.Kind == ProductKind.Equipment ? run.Accept(1) : run.Decline(), "물품"); break;
                        case VoyagePhase.Shop: Check(run.LeaveShop(), "상점"); break;
                        case VoyagePhase.Rest: Check(run.Rest(true), "휴식"); break;
                        case VoyagePhase.Event:
                            met.Add(run.Happening);
                            Check(Reload(run).Happening == run.Happening, "복원해도 같은 이벤트");
                            Check(run.EventChoice(false), "지나치기");
                            break;
                        default: throw new InvalidOperationException(run.Phase.ToString());
                    }
                }
                most = Math.Max(most, met.Count);
                Check(met.Take(7).Distinct().Count() == Math.Min(7, met.Count), "겹친 이벤트 " + string.Join(",", met));
            }
            Check(most >= 4, "이벤트를 여러 번 만난 항해가 있어야 한다 " + most);
        }

        private static void Trades()
        {
            Voyage run = At(StopEvent.Altar);
            run.Fever = 150;
            Check(run.EventBlock() != null && !run.EventChoice(true), "가득 찬 FEVER는 제단을 막음");
            run.Fever = 120;
            Check(run.EventChoice(true) && run.Fever == 150 && run.NextMoveLoss == 1, "제단");
            Visit(run, StopKind.Normal);
            Check(run.BackToMap() && Reload(run).NextMoveLoss == 1, "지도로 돌아와도 손해는 남음");
            Visit(run, StopKind.Normal);
            Check(run.Win() && run.NextMoveLoss == 0, "이기면 손해가 끝남");

            run = At(StopEvent.Cloud);
            Voyage dry = Reload(run);
            dry.RelicHistory.AddRange(Enumerable.Range(0, Voyage.RelicNames.Length).Where(id => Voyage.RelicGrade(id) <= 2));
            Check(!dry.EventChoice(true) && dry.EventChoice(false), "받을 유물이 없으면 막음");
            Check(run.EventChoice(true) && run.Relics.Count == 1 && Voyage.RelicGrade(run.Relics[0]) <= 2 &&
                run.NextEnemyHp == 20, "상자");
            run = Reload(run);
            Check(run.Settle(false) && run.NextEnemyHp == 0 && run.IsValid(), "정산하면 손해가 끝남");

            run = At(StopEvent.Sailor);
            Check(!run.EventChoice(true), "체력 포션이 없으면 막음");
            run.Potions[1] = 0;
            Check(run.EventChoice(true) && run.Potions[1] == -1 && run.ShopDeal == 20, "선원");
            Visit(run, StopKind.Normal);
            Check(run.Win() && run.SelectPack(0), "할인 전 전투");
            int steps = 0;
            while (run.Phase == VoyagePhase.Claim)
            {
                CheckSteps(ref steps, ClaimLimit, "할인 전 보상 반복");
                Check(run.Accept(0), "할인 전 보상");
            }
            Visit(run, StopKind.Shop);
            Check(run.Stock.All(item => run.Discount(item) == Math.Min(70, item.Discount + 20)), "다음 상점 할인");
            Check(run.LeaveShop() && run.ShopDeal == 0, "상점을 나가면 할인 종료");

            run = At(StopEvent.Storm);
            run.Hp = 15;
            Check(!run.EventChoice(true), "치명적인 교환 금지");
            run.Hp = 16;
            int coins = run.Coins;
            Check(run.EventChoice(true) && run.Hp == 1 && run.Coins == coins + 5, "폭풍의 눈");

            run = At(StopEvent.WarmCloud);
            run.Fever = 150;
            Check(run.EventBlock() != null && !run.EventChoice(true), "HP가 가득하면 막음");
            run.Hp = 90;
            run.Fever = 74;
            Check(!run.EventChoice(true), "FEVER 부족");
            run.Fever = 75;
            Check(run.EventHeal == 10 && Reload(run).EventChoice(true), "가득 찰 만큼만 회복");
            run.Hp = 40;
            Check(run.EventChoice(true) && run.Hp == 65 && run.Fever == 0 && Reload(run).IsValid(), "따뜻한 구름");

            run = At(StopEvent.Cargo);
            Check(run.EventChoice(true) && run.Hp == 90 && run.Gold == 50, "화물");
            run.NextEnemyHp = -1;
            Check(!run.IsValid(), "음수 효과 거부");
        }

        private static void Smith()
        {
            Voyage run = At(StopEvent.Smith);
            run.Gold = 100;
            Check(run.EventBlock(0) != null && !run.EventChoice(true, 0), "T1뿐이면 막음");
            for (int kind = 0; kind < 12; kind++)
            {
                int before = new TurnWeapon(12 + kind).Required;
                run = At(StopEvent.Smith);
                run.Direct[12 + kind] = true;
                run.Registered[(12 + kind) * 5] = true;
                run.Weapons.Add(new VoyageWeapon { Code = 12 + kind, Charge = before - 1 });
                run.Gold = 39;
                Check(!run.EventChoice(true, 1), "골드 부족");
                run.Gold = 100;
                Check(!run.EventChoice(true) && !run.EventChoice(true, 0) && !run.EventChoice(true, 2), "고르지 않은 무기");
                Check(run.EventChoice(true, 1) && run.Gold == 60 && !run.CanTune(1), "정비는 한 번");
                run = Reload(run);
                VoyageWeapon tuned = run.Weapons[1];
                TurnBattle battle = TurnBattle.Create(5, 0, 2, TurnFight.Normal, 100, 100,
                    new[] { new TurnWeapon(tuned.Code, tuned.Charge, tuned.Tuned) }, run.Potions, 0);
                Check(battle.IsValid() && battle.Weapons[0].Required == before - 1, "줄어든 요구량으로 전투 시작");
            }
        }

        private static void Treasures()
        {
            var seen = new HashSet<TreasureKind>();
            for (int seed = 1; seed <= 300; seed++)
            {
                Voyage run = NewRun(seed);
                Visit(run, StopKind.Special);
                TreasureKind kind = run.TreasureAt(run.Floor, run.Step(run.Floor));
                seen.Add(kind);
                Check(run.Win() && run.IsValid(), "특수 전투 승리");
                RewardPack pack = run.Packs[0];
                Check(pack.Items.Count(item => item.Kind == ProductKind.Equipment) == (kind == TreasureKind.Ship ? 2 : 1), "장비 수");
                Check(pack.Items.Count <= 3, "보상 줄에 들어가는 물품 수");
                Check(pack.Relics.All(id => Voyage.RelicGrade(id) >= (kind == TreasureKind.Vault ? 2 : 1)), "유물 등급");
                Check(kind == TreasureKind.Mine ? pack.Coins >= 10 && pack.Coins <= 20 : pack.Coins >= 5 && pack.Coins <= 10, "보석");
                Check(run.SelectPack(0) && (run.Phase != VoyagePhase.Relic || run.ChooseRelic(0)), "묶음 확정");
                int steps = 0;
                while (run.Phase == VoyagePhase.Claim)
                {
                    CheckSteps(ref steps, ClaimLimit, "장비 보관 반복");
                    run = Reload(run);
                    Check(run.Accept(1), "장비 보관");
                }
                Check(run.Inventory.Count == (kind == TreasureKind.Ship ? 2 : 1), "장비 지급");
            }
            Check(seen.Count == 3, "세 종류 모두");
        }

        // 피해를 끝까지 받아 낼 큰 적 하나로 여러 번 때려 합이 버림 없는 값과 같은지 본다.
        private static void Remainder()
        {
            foreach (int percent in new[] { 0, 2, 14, 33 })
            {
                foreach (int code in new[] { 1, 2, 13, 26 })
                {
                    TurnBattle b = TurnBattle.Create(3, 0, 1, TurnFight.Normal, 100, 100,
                        new[] { new TurnWeapon(code) }, new[] { -1, -1, -1 }, 0, false,
                        new TurnBonuses { AttackPercent = percent, ExtraMoves = 40 });
                    int raw = 0;
                    int dealt = 0;
                    foreach (TurnEnemy enemy in b.Enemies)
                    {
                        enemy.Hp = enemy.MaxHp = 1_000_000;
                        enemy.Thorns = 0;
                    }
                    for (int n = 0; n < 40; n++)
                    {
                        Check(b.Swap(b.HintA, b.HintB), "누적 교환");
                        bool skill = false;
                        foreach (TurnEvent item in b.Events)
                        {
                            skill = item.Kind == TurnEventKind.Skill || (item.Kind != TurnEventKind.Basic && skill);
                            if (item.Kind == TurnEventKind.Hit && item.Slot == 0)
                            {
                                dealt += item.Value;
                                raw += b.Weapons[0].Power * (100 + percent) * (skill ? b.Weapons[0].Tier : 1);
                            }
                        }
                    }
                    Check(raw > 0 && dealt == raw / 100 && b.Weapons[0].Spare == raw % 100,
                        $"공격력 {percent}% 무기 {code}: {dealt} / {raw}");
                }
            }

            TurnBattle plain = TurnBattle.Create(9, 0, 5, TurnFight.Special, 100, 100,
                new[] { new TurnWeapon(2) }, new[] { -1, -1, -1 }, 0);
            TurnBattle hard = TurnBattle.Create(9, 0, 5, TurnFight.Special, 100, 100,
                new[] { new TurnWeapon(2) }, new[] { 2, -1, -1 }, 0, false,
                new TurnBonuses { FirstMoveLoss = 1, EnemyHp = 20 });
            Check(hard.IsValid() && hard.Moves == 2 && hard.Enemies.Length == plain.Enemies.Length, "첫 턴 이동 -1");
            for (int i = 0; i < hard.Enemies.Length; i++)
            {
                Check(hard.Enemies[i].MaxHp == plain.Enemies[i].MaxHp * 120 / 100, "적 HP +20%");
            }
            Check(hard.UsePotion(0) && hard.Moves == 3, "정화 포션으로 해제");
        }
    }
}
