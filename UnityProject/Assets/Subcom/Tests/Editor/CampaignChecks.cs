using System;
using Subcom.Realtime;

namespace Subcom.Tests
{
    public static class CampaignChecks
    {
        private static void Require(bool ok, string condition)
        {
            if (!ok)
            {
                throw new InvalidOperationException(condition);
            }
        }

        private static RunProgress NewRun(int seed = 0, int difficulty = 0)
        {
            return new Profile().Depart(Profile.Pistol, difficulty, Element.Wind, Element.Fire, seed);
        }

        public static void SquareWithSharedLine()
        {
            var board = new PuzzleBoard(new int[,] { { 0, 0, 3 }, { 0, 0, 1 }, { 0, 2, 4 } }, 42, true);
            int count = 0;
            int ammo = 0;
            int buff = 0;
            board.LineCleared += match =>
            {
                Require(MatchRewardPolicy.TryGet(match.Count, out int charge, out int bonus), "match type");
                ammo += charge;
                buff += bonus;
                count++;
            };
            Require(board.FindMatches().Count == 5, "union");
            board.ClearMatchLines();
            Require(count == 2 && ammo == 16 && buff == 9, "line + square");
        }

        public static void PersistentGearAndSettlement()
        {
            var profile = new Profile { Gems = 1200 };
            Require(!profile.Available(34) && profile.BuyTicket(34) && profile.SetStarter(34), "T3 ticket");
            Require(profile.Tickets[34] == 1 && profile.Gems == 400, "charge on departure only");
            Require(profile.Equip(1) && profile.Equip(0) && profile.Equip(1) && profile.Gems == 100, "one armor purchase");
            RunProgress run = profile.Depart(34, 1, Element.Fire, Element.Water, 123);
            Require(profile.Tickets[34] == 0 && profile.Starter == Profile.Pistol && run.Equipped == 1, "ticket consumed");
            Require(run.Enter(0) && run.StartFight() != null && run.Used[34], "usage");
            profile.Settle(run);
            profile.Settle(run);
            // R5에서 첫 단계 완료 전 포기 시 50G와 사용 횟수를 반복 획득하던 경로를 닫았습니다.
            Require(profile.Uses[34] == 0 && profile.Gold == 0, "no settlement before first clear");
            profile.Gold = 4000;
            var random = new Random(2);
            for (int i = 0; i < 40; i++)
            {
                Require(profile.Improve(random) >= 0, "passive");
            }
            Require(Array.TrueForAll(profile.Levels, v => v == 10) && profile.Improve(random) == -1, "max passive");
        }

        private static void CompleteCountdown(BattleModel fight)
        {
            Require(fight.Phase == BattlePhase.Countdown && fight.CountdownRemaining == 3 &&
                fight.Enemies.Count == 0 && !fight.CanMatch, "empty battlefield before countdown");
            for (int frame = 0; frame < 12; frame++)
            {
                fight.Tick(.25f);
            }

            Require(fight.Phase == BattlePhase.Fighting && fight.CanMatch && fight.Enemies.Count > 0 &&
                fight.Shots == 0 && fight.EnemyAttacks == 0, "automatic wave at zero");
        }

        private static void FinishFight(BattleModel fight)
        {
            if (fight.Phase == BattlePhase.Countdown)
            {
                CompleteCountdown(fight);
            }

            for (int tick = 1; tick <= 3000 && !fight.IsFinished; tick++)
            {
                if (tick % 10 == 0)
                {
                    fight.ApplyMatch(fight.BattleId, tick, 0, 4, out _);
                }

                fight.Tick(.2f);
            }

            Require(fight.Phase == BattlePhase.Won, "fight won");
        }

        public static void FirstVoyageAndSupply()
        {
            foreach (WeaponKind choice in new[] { WeaponKind.Bow, WeaponKind.Shotgun })
            {
                var profile = new Profile { Checkpoint = "saved" };
                Require(profile.DepartFirstVoyage(1) == null, "never replace checkpoint");
                profile.Checkpoint = "";
                profile.Tickets[(int)choice] = 2;
                RunProgress run = profile.DepartFirstVoyage(5, choice);
                Require(run.IsValid() && run.IsFirstBattle && run.Size == 8 && run.Element == Element.Wind &&
                    run.Weapons[0].Code == Profile.Pistol && run.Weapons[0].Element == Element.Fire, "first loadout");
                Require(run.Enter(1) && !run.ChooseFirstWeapon(choice), "supply after first clear only");
                var initial = Encounters.Create(run)[0].Spawns;
                Require(initial.Count == 3 && initial[0].Distance == 4.5f && initial[0].Enemy.MaxHp == 100 &&
                    initial[1].Delay == 8 && initial[2].Delay == 17 && initial[2].Distance == 7, "short wave");
                BattleModel fight = run.StartFight();
                CompleteCountdown(fight);
                Require(fight.WaveCount == 1 && fight.Ammo.Count == 3 && fight.Enemies.Count == 1 &&
                    fight.Enemies[0].Distance == 4.5f, "one scout and three rounds");
                for (int frame = 0; frame < 11; frame++)
                {
                    fight.Tick(.1f);
                }
                Require(fight.Shots == 1, "first shot about one second after spawn");
                FinishFight(fight);
                Require(run.Win() && run.Advance() && run.IsValid() && run.FirstChoice == 1 &&
                    run.FirstReward == run.CarryGold && !run.Enter(1), "pending on stage two");
                int gold = run.Gold;
                Require(!run.ChooseFirstWeapon(WeaponKind.Pistol) && run.ChooseFirstWeapon(choice) &&
                    !run.ChooseFirstWeapon(choice) && run.IsValid(), "supply once");
                Gear supply = run.Weapons[1];
                Require(run.Equipped == 2 && run.FirstChoice == 2 && run.ChosenWeapon == choice &&
                    supply.Code == (int)choice && supply.Grade == 0 && supply.Free && supply.Sale == 0 &&
                    supply.Element == Element.Fire && run.Gold == gold && run.FreePurchases == 0 &&
                    profile.Tickets[(int)choice] == 2, "free fire T1 without other charges");
                Require(run.Enter(1) && run.IsComparisonBattle, "comparison battle");
                var pair = Encounters.Create(run)[0].Spawns;
                Require(pair.Count == 4 && pair[0].Enemy.MaxHp == 122 && pair[2].Delay == 12 &&
                    pair[3].Delay == 12 && pair[0].Distance + pair[1].Distance == 5.75f, "comparison wave");
                fight = run.StartFight();
                CompleteCountdown(fight);
                Require(fight.Enemies.Count == 2 && fight.Ammo.Count == 8, "two comparison enemies spawn at zero");
                float firstDistance = fight.Enemies[0].Distance;
                float secondDistance = fight.Enemies[1].Distance;
                fight.Tick(.25f);
                Require(fight.Enemies[0].Distance < firstDistance && fight.Enemies[1].Distance < secondDistance &&
                    fight.AcceptedMatches == 0, "both approach before first puzzle input");
                MatchShape shape = choice == WeaponKind.Bow ? MatchShape.Line : MatchShape.Square;
                Require(fight.ApplyMatch(fight.BattleId, new TileClear(0, 4, shape, 1), out int added) &&
                    added == 10 && fight.Ammo.Count == 18, "first direct match");
                FinishFight(fight);
                Require(run.Win() && profile.RecordVictory(run) && run.Advance() && run.Stage == 3 &&
                    !run.IsComparisonBattle && run.PierceUses + run.GuardUses == 1, "trait used once");
                run.Floor = 8;
                Require(run.Enter(1) && !run.Manage(1, -1, true) && !run.Market.CanRefresh(0) &&
                    !run.Market.CanClaimFree(0), "no sale or ad in first voyage");
            }
        }

        public static void GrantSpendingAndSettlement()
        {
            var profile = new Profile();
            for (int i = 0; i < 10; i++)
            {
                RunProgress early = profile.DepartFirstVoyage(i);
                Require(early.Enter(1) && early.StartFight() != null, "start");
                profile.Settle(early);
            }

            Require(profile.Gold == 0 && profile.Uses[Profile.Pistol] == 0, "no early farming");
            RunProgress run = profile.DepartFirstVoyage(20);
            Require(run.Enter(0), "first node");
            FinishFight(run.StartFight());
            Require(run.Win() && run.Advance() && run.ChooseFirstWeapon(WeaponKind.Bow), "first victory");
            int earned = run.FirstReward;
            run.Floor = 8;
            Require(run.Enter(0) && run.CarryGold == earned, "grant is not income");
            run.Market.Stock[0].Price = 30;
            run.Market.Stock[1].Price = 25;
            Require(run.Market.Buy(0) && run.GrantRemaining == 20 && run.CarryGold == earned, "spend grant first");
            Require(run.Market.Buy(1) && run.GrantRemaining == 0 && run.CarryGold == earned - 5, "spend earnings next");
            profile.Settle(run);
            profile.Settle(run);
            RunProgress stale = NewRun();
            stale.RunId = run.RunId;
            stale.Floor = 8;
            stale.Gold = 999;
            profile.Settle(stale);
            Require(profile.Gold == earned - 5 && profile.Uses[Profile.Pistol] == 1, "single settlement per run");
            RunProgress legacy = NewRun();
            legacy.RunId = 0;
            legacy.GrantRemaining = 0;
            legacy.Floor = 1;
            Require(legacy.IsValid() && legacy.CarryGold == legacy.Gold && !legacy.FirstVoyage, "legacy balance");
            legacy.Weapons[0].Code = (int)WeaponKind.Bow;
            Require(legacy.Enter(0), "legacy continuation");
            BattleModel previousFight = legacy.StartFight();
            CompleteCountdown(previousFight);
            Require(previousFight.ApplyMatch(previousFight.BattleId, new TileClear(0, 4, MatchShape.Line, 1), out _) &&
                !previousFight.PierceReady && previousFight.WaveCount == 3, "legacy rules unchanged");
        }

        public static void PermanentStarts()
        {
            var profile = new Profile { Gems = 1000 };
            foreach (WeaponKind kind in new[] { WeaponKind.Bow, WeaponKind.Shotgun })
            {
                int code = (int)kind;
                Require(profile.BuyTicket(code), "ticket before unlock");
                for (int victory = 1; victory <= 3; victory++)
                {
                    RunProgress run = profile.DepartFirstVoyage(victory);
                    run.Weapons.Add(new Gear { Code = code, Element = Element.Fire });
                    run.Weapons.Add(new Gear { Code = code, Element = Element.Fire });
                    run.Weapons.Add(new Gear { Code = (int)WeaponKind.Shotgun });
                    run.Equipped = 3;
                    Require(run.Enter(0) && !profile.RecordVictory(run), "no credit before win");
                    FinishFight(run.StartFight());
                    Require(run.Win() && profile.RecordVictory(run) && !profile.RecordVictory(run) &&
                        profile.Victories(code) == victory && profile.Permanent(code) == (victory == 3), "one credit per battle");
                    profile.Settle(run);
                }

                if (kind == WeaponKind.Bow)
                {
                    Require(profile.ShotgunWins == 0, "bag excluded");
                }

                int uses = profile.Uses[code];
                Require(!profile.BuyTicket(code) && !profile.Permanent(code + 12), "T1 only");
                RunProgress direct = profile.Depart(code, 0, Element.Wind, Element.Fire, 9);
                Require(profile.Tickets[code] == 1 && profile.Uses[code] == uses && direct.Enter(0), "keep existing charges");
                BattleModel fight = direct.StartFight();
                CompleteCountdown(fight);
                MatchShape shape = kind == WeaponKind.Bow ? MatchShape.Line : MatchShape.Square;
                Require(fight.WaveCount == 3 && fight.Ammo.Count == 15 &&
                    fight.ApplyMatch(fight.BattleId, new TileClear(0, 4, shape, 1), out _) &&
                    (kind == WeaponKind.Bow ? fight.PierceReady : fight.GuardReady), "normal start retains trait");
                profile.Settle(direct);
            }
        }

        public static void BossCheckpoint()
        {
            var profile = new Profile();
            RunProgress run = profile.DepartFirstVoyage(88);
            run.Floor = 1;
            run.FirstChoice = 1;
            Require(run.ChooseFirstWeapon(WeaponKind.Bow), "first supply");
            run.Floor = 9;
            run.Weapons[1].Grade = 4;
            Require(run.Enter(0) && run.Node == NodeKind.Boss, "boss entry");
            BattleModel fight = run.StartFight();
            CompleteCountdown(fight);
            Require(fight.FirstBoss && fight.Enemies.Count == 1 && !fight.StrikeWarning, "first boss at zero");
            FinishFight(fight);
            int reward = run.PreviewGold();
            Require(run.Win() && !run.Win() && run.Advance() && !run.Advance() && run.Stage == 11 &&
                run.Hp == run.MaxHp && run.Reward == reward && run.CarryGold == reward && run.IsValid(), "boss once");
            run.Floor = 9;
            Require(run.Enter(0) && !run.StartFight().FirstBoss, "later boss unchanged");
        }

        public static void ShopLimitsAndAds()
        {
            var run = NewRun();
            run.Gold = 10000;
            for (int visit = 0; visit < 4; visit++)
            {
                run.Floor = 8;
                run.Seed = visit;
                Require(run.Enter(0), "shop");
                Market market = run.Market;
                Require(!market.Refresh(1, false) && market.Refresh(1, true) && !market.Refresh(1, true), "refresh once");
                market.Stock[0].Grade = 1;
                int before = run.Gold;
                Require(!market.ClaimFree(0, false) && market.ClaimFree(0, true) == (visit < 3), "free limit");
                Require(!market.ClaimFree(0, true) && run.Gold == before, "no duplicate");
                if (visit == 0)
                {
                    Require(!run.Manage(1, -1, true), "free sale");
                }
                Require(run.Advance() && !market.Buy(1), "old shop");
            }
            run.Floor = 8;
            Require(run.Enter(0), "shop re-entry");
            while (run.Weapons.Count < 9)
            {
                run.Weapons.Add(new Gear());
            }
            run.Equipped = 6;
            int balance = run.Gold;
            Require(!run.Market.Buy(0) && run.Gold == balance && !run.Market.Stock[0].Sold, "full inventory");
            Require(run.Manage(8, -1, true) && run.Market.Buy(0) && run.Equipped == 6 && run.Weapons.Count == 9, "bag priority");
            Require(run.Manage(6, 0, false) && !run.Manage(0, -1, false), "swap and full bag");
        }

        public static void RestAndBonus()
        {
            var run = NewRun();
            run.Map.Nodes[0] = NodeKind.Rest;
            Require(run.Enter(0) && !run.Rest(-1) && run.Rest(0) && !run.Rest(0) && run.Advance(), "one upgrade");
            run.Map.Nodes[3] = NodeKind.Rest;
            run.Hp = 50;
            Require(run.Enter(0) && run.Rest(-1) && run.Hp == 80 && !run.Rest(0) && run.Advance(), "heal");
            run.Map.Nodes[6] = NodeKind.Bonus;
            Require(run.Enter(0), "bonus node");
            int expected = run.Gold + run.PreviewGold();
            Require(run.ClaimBonus() && !run.ClaimBonus() && run.Gold == expected && run.Advance(), "one bonus");
            run.Hp = run.MaxHp;
            run.Weapons[0].Grade = 4;
            run.Map.Nodes[9] = NodeKind.Rest;
            Require(run.Enter(0) && !run.CanRest && run.Advance(), "maxed rest");
        }

        public static void RunStagesAndWaves()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                RunProgress run = NewRun(seed, seed % 3);
                var board = new PuzzleBoard(seed, run.Size, run.Size, squares: true);
                Require(board.FindMatches().Count == 0 && board.HasMove(), "playable start");
                Require(run.Map.Reachable(run.Path, 0, 0) == 7 && run.Map.Reachable(run.Path, 0, 9) == 1, "path");
                Require(run.Enter(seed % 3) && !run.Enter(0), "one node");
                BattleModel fight = run.StartFight();
                Require(fight.WaveCount == 3 && run.StartFight() == null, "waves");
                CompleteCountdown(fight);
                FinishFight(fight);
                Require(run.Win() && !run.Win() && run.Advance() && run.IsValid() && run.Floor == 1, "advance once");
            }
        }
    }
}
