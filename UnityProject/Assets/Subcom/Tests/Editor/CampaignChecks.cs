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
            Require(profile.Uses[34] == 1 && profile.Gold == 50, "one settlement");
            profile.Gold = 4000;
            var random = new Random(2);
            for (int i = 0; i < 40; i++)
            {
                Require(profile.Improve(random) >= 0, "passive");
            }
            Require(Array.TrueForAll(profile.Levels, v => v == 10) && profile.Improve(random) == -1, "max passive");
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
                for (int i = 1; i <= 3000 && !fight.IsFinished; i++)
                {
                    if (i % 10 == 0)
                    {
                        fight.ApplyMatch(fight.BattleId, i, 0, 4, out _);
                    }
                    fight.Tick(.2f);
                }
                Require(run.Win() && !run.Win() && run.Advance() && run.IsValid() && run.Floor == 1, "advance once");
            }
        }
    }
}
