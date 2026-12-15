using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Tests
{
    public static class RealtimeChecks
    {
        public static void ElementTableAndWeaponData()
        {
            int[,] counters = { { 2, 1 }, { 3, 2 }, { 4, 3 }, { 4, 0 }, { 1, 0 } };
            for (int attack = 0; attack < 5; attack++)
            {
                for (int target = 0; target < 5; target++)
                {
                    bool expected = target == counters[attack, 0] || target == counters[attack, 1];
                    Require(ElementRules.IsCounter((Element)attack, (Element)target) == expected, "counter table");
                    Near(ElementRules.DamageMultiplier((Element)attack, (Element)target), expected ? 1.6f : 1f, "counter damage");
                }
            }

            var ids = new HashSet<string>();
            for (int kind = 0; kind < 5; kind++)
            {
                for (int element = 0; element < 5; element++)
                {
                    Require(ids.Add(TrialBattleFactory.CreateWeapon((WeaponKind)kind, (Element)element).Id), "25 distinct weapons");
                }
            }

            Near(TrialBattleFactory.CreateWeapon(WeaponKind.Pistol, Element.Fire, WeaponGrade.Legendary).GradeMultiplier, 3.5f, "grade");
            Require(ElementRules.FromTileColor(0) == Element.Fire && ElementRules.FromTileColor(2) == Element.Wind && ElementRules.FromTileColor(3) == Element.Earth && ElementRules.FromTileColor(4) == Element.Lightning, "explicit old color mapping");
        }

        public static void EmptyAmmoStopsAndMatchingResumes()
        {
            var battle = Create(startingAmmo: 0);
            Require(!battle.CanMatch && battle.Start() && !battle.Start(), "one start per battle");
            Advance(battle, 1);
            Require(battle.Shots == 0 && battle.Enemies[0].Hp == 1000, "no free basic shots");
            Require(battle.ApplyMatch(battle.BattleId, 1, 0, 3, out int accepted) && accepted == 6, "match charges");
            Advance(battle, 0.1f);
            Require(battle.Shots == 1 && battle.Ammo.Count == 5, "ready cooldown fires after charge");
            Near(battle.Enemies[0].Hp, 1000 - 9 * 1.03f * 1.6f, "fractional buff survives");
            Advance(battle, 6);
            int shots = battle.Shots;
            Require(battle.Ammo.Count == 0 && shots == 6, "one bullet per shot");
            Advance(battle, 2);
            Require(battle.Shots == shots && battle.GetBuffPercent(Element.Fire) == 3, "buff lasts after last shot");
        }

        public static void IndependentWeaponsAndNearestTarget()
        {
            var fast = new WeaponDefinition("fast", WeaponKind.Pistol, Element.Fire, WeaponGrade.Common, 4, 0.1f, 1);
            var slow = new WeaponDefinition("slow", WeaponKind.SniperRifle, Element.Water, WeaponGrade.Common, 8, 0.2f, 1);
            var enemy = Enemy();
            var battle = new BattleModel(new[] { fast, slow }, new[] { new WaveDefinition(new EnemySpawn(enemy, 6, 0), new EnemySpawn(enemy, 3, 0)) }, 100, 30, 30, 1);
            int fastShots = 0;
            int slowShots = 0;
            battle.ShotFired += (target, element, damage) =>
            {
                Require(target.SpawnId == 2, "nearest is not first in list");
                if (element == Element.Fire)
                {
                    fastShots++;
                }
                else
                {
                    slowShots++;
                }
            };
            battle.Start();
            Advance(battle, 0.4f);
            Require(fastShots == 4 && slowShots == 2 && battle.Ammo.Count == 24, "independent cooldowns");
        }

        public static void RangeAndLastBulletOrder()
        {
            var shortWeapon = new WeaponDefinition("short", WeaponKind.Shotgun, Element.Fire, WeaponGrade.Common, 2, 0.1f, 1);
            var battle = new BattleModel(new[] { shortWeapon }, new[] { new WaveDefinition(new EnemySpawn(Enemy(), 8, 0)) }, 100, 30, 1, 1);
            battle.Start();
            Advance(battle, 1);
            Require(battle.Shots == 0 && battle.Ammo.Count == 1, "out of range preserves ammo");

            var first = new WeaponDefinition("first", WeaponKind.Pistol, Element.Fire, WeaponGrade.Common, 10, 0.1f, 1);
            var second = new WeaponDefinition("second", WeaponKind.Pistol, Element.Water, WeaponGrade.Common, 10, 0.1f, 1);
            battle = new BattleModel(new[] { first, second }, new[] { new WaveDefinition(new EnemySpawn(Enemy(), 4, 0)) }, 100, 30, 1, 1);
            Element fired = Element.Wind;
            battle.ShotFired += (target, element, damage) => fired = element;
            battle.Start();
            Advance(battle, 1);
            Require(battle.Shots == 1 && battle.Ammo.Count == 0 && fired == Element.Fire, "last bullet uses slot order");
        }

        public static void RewardsAreBoundedAndDeduplicated()
        {
            var battle = Create(startingAmmo: 0);
            battle.Start();
            int[] sizes = { 3, 4, 5 };
            int[] charges = { 6, 10, 15 };
            int[] bonuses = { 3, 6, 9 };
            for (int i = 0; i < sizes.Length; i++)
            {
                var sample = Create(startingAmmo: 0);
                sample.Start();
                Require(sample.ApplyMatch(sample.BattleId, 1, 0, sizes[i], out int added) && added == charges[i] && sample.GetBuffPercent(Element.Fire) == bonuses[i], "3/4/5 table");
            }

            for (int i = 0; i < 30; i++)
            {
                Require(battle.ApplyMatch(battle.BattleId, i, 0, 3, out _), "more than five matches allowed");
            }

            Require(battle.Ammo.Count == 30 && battle.GetBuffPercent(Element.Fire) == 60, "caps");
            Require(!battle.ApplyMatch(battle.BattleId, 0, 0, 3, out _) && battle.AcceptedMatches == 30, "duplicate reward blocked");
            Require(!battle.ApplyMatch(Guid.NewGuid(), 31, 0, 3, out _), "other battle reward blocked");
            Require(!battle.ApplyMatch(battle.BattleId, 32, 0, 6, out _), "six-plus is not rounded to five");
            battle.ApplyMatch(battle.BattleId, 33, 1, 3, out _);
            Require(battle.GetBuffPercent(Element.Water) == 0, "unequipped element buff discarded");
        }

        public static void WavesWaitForScheduledSpawnsAndEndOnce()
        {
            var weapon = new WeaponDefinition("test", WeaponKind.Pistol, Element.Fire, WeaponGrade.Common, 10, 0.1f, 1000);
            var enemy = Enemy();
            var battle = new BattleModel(new[] { weapon }, new[]
            {
                new WaveDefinition(new EnemySpawn(enemy, 3, 0), new EnemySpawn(enemy, 3, 0.5f)),
                new WaveDefinition(new EnemySpawn(enemy, 3, 0))
            }, 100, 30, 15, 1);
            int results = 0;
            battle.Ended += result => results++;
            battle.Start();
            battle.ApplyMatch(battle.BattleId, 0, 0, 3, out _);
            Advance(battle, 0.2f);
            Require(battle.Enemies.Count == 0 && battle.Phase == BattlePhase.Fighting, "pending spawn prevents early wave end");
            Advance(battle, 0.4f);
            Require(battle.Phase == BattlePhase.WaveDelay && results == 0 && battle.GetBuffPercent(Element.Fire) == 3, "middle wave keeps buff");
            battle.ApplyMatch(battle.BattleId, 1, 0, 3, out _);
            int ammo = battle.Ammo.Count;
            Advance(battle, 0.7f);
            Require(battle.WaveNumber == 1 && battle.Ammo.Count == ammo, "delay and ammo preserved");
            Advance(battle, 0.6f);
            Require(battle.Phase == BattlePhase.Won && battle.WaveNumber == 2 && results == 1 && battle.GetBuffPercent(Element.Fire) == 0, "final wave wins once");
            Advance(battle, 2);
            Require(results == 1 && !battle.ApplyMatch(battle.BattleId, 2, 0, 3, out _), "terminal model ignores late work");
        }

        public static void DeathAndRestartRejectOldRewards()
        {
            var enemy = new EnemyDefinition("lethal", Element.Wind, 1000, 100, 1, 1, 0.1f);
            var battle = new BattleModel(new[] { TrialBattleFactory.CreateWeapon(WeaponKind.Pistol, Element.Fire) }, new[] { new WaveDefinition(new EnemySpawn(enemy, 1, 0)) }, 100, 30, 0, 1);
            int results = 0;
            battle.Ended += result => results++;
            battle.Start();
            battle.ApplyMatch(battle.BattleId, 1, 0, 3, out _);
            Advance(battle, 0.2f);
            Require(battle.Phase == BattlePhase.Lost && battle.Hp == 0 && results == 1 && battle.GetBuffPercent(Element.Fire) == 0, "death ends battle");
            Require(!battle.ApplyMatch(battle.BattleId, 2, 0, 3, out _), "no rewards after death");
            var restarted = Create();
            restarted.Start();
            Require(!restarted.ApplyMatch(battle.BattleId, 3, 0, 3, out _) && restarted.AcceptedMatches == 0 && restarted.Shots == 0, "restart isolates battle identity");
        }

        public static void PauseAndSameTickKill()
        {
            var battle = Create();
            battle.Start();
            Advance(battle, 0.4f);
            battle.SetPaused(true);
            float distance = battle.Enemies[0].Distance;
            battle.Tick(100);
            Require(!battle.CanMatch && battle.Shots == 0 && battle.Enemies[0].Distance == distance, "pause freezes timers and input");
            Require(!battle.ApplyMatch(battle.BattleId, 1, 0, 3, out _), "paused reward rejected");
            battle.SetPaused(false);
            Advance(battle, 0.3f);
            Require(battle.Shots == 0, "resume keeps remaining cooldown");
            Advance(battle, 0.1f);
            Require(battle.Shots == 1, "resume fires once on time");

            var weapon = new WeaponDefinition("kill", WeaponKind.Pistol, Element.Fire, WeaponGrade.Common, 2, 0.1f, 100);
            var enemy = new EnemyDefinition("simultaneous", Element.Wind, 1, 100, 1, 1, 0.1f);
            battle = new BattleModel(new[] { weapon }, new[] { new WaveDefinition(new EnemySpawn(enemy, 1, 0)) }, 100, 30, 1, 1);
            battle.Start();
            Advance(battle, 0.1f);
            Require(battle.Phase == BattlePhase.Won && battle.Hp == 100 && battle.EnemyAttacks == 0, "player shot first; dead enemy cannot retaliate");
        }

        public static void LinesAndVariableBoards()
        {
            foreach (int size in new[] { 4, 5, 7 })
            {
                for (int seed = 0; seed < 30; seed++)
                {
                    var board = new PuzzleBoard(seed, size, size);
                    Require(board.Width == size && board.Rows == size && board.Colors == 5 && board.FindMatches().Count == 0 && board.HasMove(), "stable sized board");
                    for (int move = 0; move < 10; move++)
                    {
                        Require(board.TryFindMove(out int from, out int to) && board.TrySwap(from % size, from / size, to % size, to / size), "valid sized swap");
                        int chains = 0;
                        while (board.FindMatches().Count > 0 && chains++ < 32)
                        {
                            board.ClearMatchLines();
                            board.CollapseAndRefill();
                        }

                        if (board.FindMatches().Count > 0 || !board.HasMove())
                        {
                            board.Shuffle();
                        }
                    }
                }
            }

            int[,] cells = new int[5, 5];
            for (int y = 0; y < 5; y++)
            {
                for (int x = 0; x < 5; x++)
                {
                    cells[x, y] = (x + y) % 5;
                }
            }

            cells[1, 2] = cells[2, 2] = cells[3, 2] = cells[2, 1] = cells[2, 3] = 0;
            var cross = new PuzzleBoard(cells, 1);
            int lines = 0;
            cross.LineCleared += reward =>
            {
                Require(reward.Count == 3, "cross uses two maximal lines");
                lines++;
            };
            Require(cross.ClearMatchLines() == 5 && lines == 2, "cross removes center once, rewards two lines");
            Require(cross.ClearMatchLines() == 0 && lines == 2, "clearing twice does not repeat rewards");
        }

        private static BattleModel Create(int startingAmmo = 15)
        {
            return new BattleModel(new[] { TrialBattleFactory.CreateWeapon(WeaponKind.Pistol, Element.Fire) }, new[] { new WaveDefinition(new EnemySpawn(Enemy(), 3, 0)) }, 100, 30, startingAmmo, 1);
        }

        private static EnemyDefinition Enemy() => new EnemyDefinition("target", Element.Wind, 1000, 1, 0.01f, 1, 1);

        private static void Advance(BattleModel battle, float seconds)
        {
            int steps = (int)Math.Round(seconds * 100);
            for (int i = 0; i < steps; i++)
            {
                battle.Tick(0.01f);
            }
        }

        private static void Near(float actual, float expected, string message) => Require(Math.Abs(actual - expected) < 0.001f, message);

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }
    }
}
