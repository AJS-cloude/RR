using System;

namespace Subcom.Tests
{
    /// <summary>Unity EditMode와 .NET 실행기가 함께 사용하는 게임 규칙 검사입니다.</summary>
    public static class CombatChecks
    {
        public static void RoundWaitsForBothSides()
        {
            var c = new CombatModel(1);
            c.Enemies[0].Hp = 100;
            c.TryUsePuzzleMove();
            c.ApplyClear(new TileClear(0, 4));
            c.BeginPlayerTurn();
            int ticks = 0;
            while (c.EnemyShots < 3 && ticks++ < 300)
            {
                Require(c.RoundNumber == 1 && !c.CanMatch && !c.CanStartBattle && c.MovesLeft == 4, "next round opened before enemy finished");
                c.Tick(.05f);
            }

            Require(c.BasicShots == 3 && c.BonusShots == 3 && c.EnemyShots == 3, "both sides exhausted attacks");
            Require(c.RoundNumber == 2 && c.CanMatch && c.MovesLeft == 5 && c.PlayerAttacksLeft == 3 && c.EnemyAttacksLeft == 3, "next round immediately after third enemy attack");
            for (int i = 0; i < 100; i++)
            {
                c.Tick(.1f);
            }

            Require(c.RoundNumber == 2 && c.EnemyShots == 3, "next round waits for button");
        }

        public static void BuffExpiresOnLastShot()
        {
            var c = new CombatModel(1);
            c.ApplyClear(new TileClear(0, 4));
            c.Enemies[0].Hp = 100;
            c.BeginPlayerTurn();
            int ticks = 0;
            while (c.PlayerAttacksLeft > 1 && ticks++ < 200)
            {
                c.Tick(.05f);
                Require(c.DamageBonusPercent == 1, "bonus must survive until last shot");
            }

            Require(c.PlayerAttacksLeft == 1, "reached last shot");
            float hp = c.Enemies[0].Hp;
            while (c.PlayerAttacksLeft > 0 && ticks++ < 250)
            {
                c.Tick(.05f);
            }

            Require(c.PlayerAttacksLeft == 0 && c.EnemyShots == 0 && c.DamageBonusPercent == 0, "expire immediately before enemy attacks");
            Require(Math.Abs(hp - c.Enemies[0].Hp - 1.01f) < .0001f, "last shot receives bonus");
            while (!c.CanStartBattle && ticks++ < 450)
            {
                c.Tick(.05f);
            }

            Require(c.DamageBonusPercent == 0, "no carry to puzzle");
            hp = c.Enemies[0].Hp;
            c.BeginPlayerTurn();
            while (c.PlayerAttacksLeft == 3 && ticks++ < 500)
            {
                c.Tick(.05f);
            }

            Require(Math.Abs(hp - c.Enemies[0].Hp - 1f) < .0001f, "next turn unbuffed");
        }

        public static void EquippedWeaponRouting()
        {
            bool first = false, second = false;
            for (int seed = 0; seed < 40; seed++)
            {
                var c = new CombatModel(seed, WeaponElement.Fire, WeaponElement.Water);
                Require(c.ApplyClear(new TileClear(1, 3)) == 3 && c.Weapons[1].Ammo.Count == 3 && c.Weapons[0].Ammo.Count == 0, "water routes to water");
                c.ApplyClear(new TileClear(2, 3));
                Require(c.TotalAmmo == 4, "off-element gives exactly one total");
                first |= c.Weapons[0].Ammo.Count == 1;
                second |= c.Weapons[1].Ammo.Count == 4;
                c.BeginPlayerTurn();
                for (int i = 0; i < 300; i++)
                {
                    c.Tick(.05f);
                }

                Require(c.BasicShots == 3 && c.BonusShots == 4 && c.TotalAmmo == 0, "all weapon ammo fired");
            }

            Require(first && second, "random selection reaches both weapons");
            var solo = new CombatModel(1, WeaponElement.Water);
            solo.ApplyClear(new TileClear(0, 3));
            Require(solo.TotalAmmo == 1, "fire is not always matching");
        }

        public static void EarlyTerminationClearsDamageBonus()
        {
            var c = new CombatModel(1);
            c.ApplyClear(new TileClear(0, 4));
            c.Enemies[0].Hp = 1;
            c.BeginPlayerTurn();
            for (int i = 0; i < 30; i++)
            {
                c.Tick(.1f);
            }

            Require(c.Kills == 1 && c.DamageBonusPercent == 0, "kill resets buff");
            var dead = new CombatModel(1);
            dead.Enemies[0].Hp = 100000;
            dead.ApplyClear(new TileClear(0, 4));
            for (int i = 0; i < 2000 && dead.IsAlive; i++)
            {
                if (dead.CanStartBattle)
                {
                    dead.BeginPlayerTurn();
                }

                dead.Tick(.1f);
            }

            Require(!dead.IsAlive && dead.DamageBonusPercent == 0, "death resets buff");
        }

        public static void FiveMovesWaitForButton()
        {
            var c = new CombatModel(1);
            for (int i = 0; i < 5; i++)
            {
                Require(c.TryUsePuzzleMove(), "move budget");
            }

            Require(!c.TryUsePuzzleMove() && !c.CanMatch && c.CanStartBattle, "exhausted input");
            c.ApplyClear(new TileClear(0, 3));
            for (int i = 0; i < 100; i++)
            {
                c.Tick(.1f);
            }

            Require(c.BasicShots + c.BonusShots == 0 && c.Ammo.Count == 3, "last move rewards and waits");
            Require(c.BeginPlayerTurn(), "button after five");
            for (int i = 0; i < 200; i++)
            {
                c.Tick(.05f);
            }

            Require(c.MovesLeft == 5 && c.CanMatch, "moves restored");
            for (int moves = 0; moves < 5; moves++)
            {
                var early = new CombatModel(1);
                for (int i = 0; i < moves; i++)
                {
                    early.TryUsePuzzleMove();
                }

                Require(early.BeginPlayerTurn() && !early.TryUsePuzzleMove(), "early start locks board");
            }
        }

        public static void ElementRewardsAndFourBonus()
        {
            for (int color = 0; color < 5; color++)
            {
                Require(PuzzleRewardPolicy.AmmoFor(new TileClear(color, 3), color == 0) == (color == 0 ? 3 : 1), "element ammo");
                Require(PuzzleRewardPolicy.DamagePercentFor(new TileClear(color, 4)) == 1, "four bonus");
                Require(PuzzleRewardPolicy.DamagePercentFor(new TileClear(color, 5)) == 0, "five undecided");
            }

            Require(PuzzleRewardPolicy.AmmoFor(new TileClear(0, 2), true) == 0 && PuzzleRewardPolicy.AmmoFor(new TileClear(-1, 3), false) == 0, "invalid reward");
            var c = new CombatModel(1);
            c.ApplyClear(new TileClear(0, 4));
            c.ApplyClear(new TileClear(1, 4));
            Require(c.DamageBonusPercent == 2 && c.Ammo.Count == 4, "stack and ammo");
            c.BeginPlayerTurn();
            for (int i = 0; i < 200; i++)
            {
                c.Tick(.05f);
            }

            Require(Math.Abs(c.Enemies[0].Hp - 10.86f) < .001f, "fractional damage preserved");
            Require(c.DamageBonusPercent == 0, "buff expires after player shots");
        }

        private static void Require(bool c, string m)
        {
            if (!c)
            {
                throw new Exception(m);
            }
        }

        public static int[,] Fixture()
        {
            var c = new int[6, 5];
            for (int y = 0; y < 5; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    c[x, y] = (x + y) % 5;
                }
            }

            c[0, 0] = 0;
            c[1, 0] = 1;
            c[2, 0] = 0;
            c[1, 1] = 0;
            return c;
        }

        public static void AmmoBounds()
        {
            var a = new AmmoState(2);
            Require(!a.TrySpend(), "empty");
            Require(a.Add(9) == 2, "cap");
            Require(a.Add(-1) == 0, "negative");
            Require(a.TrySpend() && a.TrySpend() && !a.TrySpend(), "spend");
        }

        public static void FireTripleRewardsOnce()
        {
            var b = new PuzzleBoard(Fixture(), 20);
            var c = new CombatModel(3);
            int events = 0;
            b.Cleared += r =>
            {
                events++;
                c.ApplyClear(r);
            };
            Require(b.TrySwap(1, 0, 1, 1), "valid swap");
            Require(c.Ammo.Count == 0, "swap must not reward before clear");
            Require(b.ClearMatches() == 3, "triple size");
            Require(events == 1 && c.Ammo.Count == 3, "one reward");
            b.ClearMatches();
            Require(events == 1, "duplicate reward");
        }

        public static void PuzzlePhaseWaitsForStart()
        {
            var c = new CombatModel(3);
            c.ApplyClear(new TileClear(0, 3));
            for (int i = 0; i < 200; i++)
            {
                c.Tick(.1f);
            }

            Require(c.Ammo.Count == 3 && c.BasicShots == 0 && c.BonusShots == 0 && c.Hp == 20, "Puzzle phase must wait");
        }

        public static void BasicWorksWithoutAmmo()
        {
            var c = new CombatModel(3);
            c.BeginPlayerTurn();
            for (int i = 0; i < 200; i++)
            {
                c.Tick(.05f);
            }

            Require(c.BasicShots == 3 && c.BonusShots == 0 && c.EnemyShots == 3 && c.Hp == 14 && c.CanMatch, "Three attacks each then puzzle");
        }

        public static void ChargedRoundsAddShots()
        {
            var c = new CombatModel(3);
            c.ApplyClear(new TileClear(0, 3));
            c.BeginPlayerTurn();
            for (int i = 0; i < 200; i++)
            {
                c.Tick(.05f);
            }

            Require(c.BonusShots == 3 && c.BasicShots == 3 && c.Ammo.Count == 0, "Charged rounds add three actual shots");
        }

        public static void DeadCombatStops()
        {
            var c = new CombatModel(3);
            c.Enemies[0].Hp = 100000;
            for (int i = 0; i < 2000 && c.IsAlive; i++)
            {
                if (c.CanMatch)
                {
                    c.BeginPlayerTurn();
                }

                c.Tick(.1f);
            }

            Require(!c.IsAlive && c.Phase == CombatPhase.Defeated, "death");
            int shots = c.BasicShots;
            c.Tick(.1f);
            Require(c.BasicShots == shots && c.ApplyClear(new TileClear(1, 3)) == 0 && !c.BeginPlayerTurn(), "dead");
        }

        public static void InvalidSwapRestores()
        {
            var a = Fixture();
            var b = new PuzzleBoard(a, 1);
            Require(!b.TrySwap(0, 0, 5, 4), "nonadjacent");
            Require(!b.TrySwap(-1, 0, 0, 0), "bounds");
            Require(!b.TrySwap(4, 3, 5, 3), "nonmatch");
            for (int y = 0; y < 5; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    Require(a[x, y] == b[x, y], "restore");
                }
            }
        }

        public static void StableBoardsAndCascades()
        {
            for (int seed = 0; seed < 100; seed++)
            {
                var b = new PuzzleBoard(seed);
                Require(b.FindMatches().Count == 0 && b.HasMove(), "initial stable playable");
                for (int turn = 0; turn < 20; turn++)
                {
                    int a, c;
                    Require(b.TryFindMove(out a, out c), "move");
                    Require(b.TrySwap(a % 6, a / 6, c % 6, c / 6), "hint valid");
                    int depth = 0;
                    while (b.FindMatches().Count > 0 && depth++ < 32)
                    {
                        b.ClearMatches();
                        var falls = b.CollapseAndRefill();
                        Require(falls.Count == 30, "all tile motions");
                    }

                    if (b.FindMatches().Count > 0 || !b.HasMove())
                    {
                        b.Shuffle();
                    }

                    Require(b.FindMatches().Count == 0 && b.HasMove(), "resolved stable");
                    for (int y = 0; y < 5; y++)
                    {
                        for (int x = 0; x < 6; x++)
                        {
                            Require(b[x, y] >= 0 && b[x, y] < 5, "refill bounds");
                        }
                    }
                }
            }
        }

        public static void CrossMatchCountsOnce()
        {
            var a = Fixture();
            a[1, 1] = 2;
            a[2, 1] = 2;
            a[3, 1] = 2;
            a[2, 0] = 2;
            a[2, 2] = 2;
            var b = new PuzzleBoard(a, 3);
            int total = 0;
            b.Cleared += r => total += r.Count;
            int removed = b.ClearMatches();
            Require(total == removed && removed >= 5, "cross intersection double counted");
        }

        public static void GravityPreservesOrder()
        {
            var b = new PuzzleBoard(Fixture(), 4);
            b.TrySwap(1, 0, 1, 1);
            int v = b[0, 4];
            b.ClearMatches();
            b.CollapseAndRefill();
            Require(b[0, 4] == v, "bottom stable");
        }

        public static void TurnOrderAndInputLock()
        {
            var c = new CombatModel(1);
            Require(c.EquippedElement == WeaponElement.Fire, "fire");
            Require(c.BeginPlayerTurn() && !c.BeginPlayerTurn(), "no duplicate turn");
            Require(c.ApplyClear(new TileClear(0, 3)) == 0, "recharge locked");
            for (int i = 0; i < 200 && !c.CanMatch; i++)
            {
                if (c.Phase == CombatPhase.PlayerAttack)
                {
                    Require(c.EnemyShots == 0, "enemy before player exhausted");
                }

                if (c.Phase == CombatPhase.EnemyAttack)
                {
                    Require(c.PlayerAttacksLeft == 0, "player count not exhausted");
                }

                c.Tick(.05f);
            }

            Require(c.CanMatch && c.PlayerAttacksLeft == 3 && c.EnemyAttacksLeft == 3, "reset budgets");
        }

        public static void DefeatedEnemyCannotRetaliate()
        {
            var c = new CombatModel(1);
            c.Enemies[0].Hp = 1;
            int kills = 0;
            c.EnemyDefeated += () => kills++;
            c.BeginPlayerTurn();
            for (int i = 0; i < 50; i++)
            {
                c.Tick(.1f);
            }

            Require(c.CanMatch && c.Hp == 20 && c.EnemyShots == 0 && kills == 1 && c.Kills == 1, "defeated enemy retaliation");
        }
    }
}
