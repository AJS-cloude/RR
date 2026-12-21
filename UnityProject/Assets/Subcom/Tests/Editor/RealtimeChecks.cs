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
            int[] sizes = { 3, 4, 5, 6, 7, 8 };
            int[] charges = { 6, 10, 15, 15, 15, 15 };
            int[] bonuses = { 3, 6, 9, 9, 9, 9 };
            for (int i = 0; i < sizes.Length; i++)
            {
                var sample = Create(startingAmmo: 0);
                sample.Start();
                Require(sample.ApplyMatch(sample.BattleId, 1, 0, sizes[i], out int added) && added == charges[i] && sample.GetBuffPercent(Element.Fire) == bonuses[i], "RR-1217 R5 reward table");
            }

            for (int i = 0; i < 30; i++)
            {
                Require(battle.ApplyMatch(battle.BattleId, i, 0, 3, out _), "more than five matches allowed");
            }

            Require(battle.Ammo.Count == 30 && battle.GetBuffPercent(Element.Fire) == 60, "caps");
            Require(!battle.ApplyMatch(battle.BattleId, 0, 0, 3, out _) && battle.AcceptedMatches == 30, "duplicate reward blocked");
            Require(!battle.ApplyMatch(Guid.NewGuid(), 31, 0, 3, out _), "other battle reward blocked");
            Require(battle.ApplyMatch(battle.BattleId, 32, 0, 6, out int full) && full == 0 && battle.GetBuffPercent(Element.Fire) == 60, "long line respects both caps");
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

        public static void LongLinesAndOverlappingSquares()
        {
            for (int length = 6; length <= 8; length++)
            {
                int[,] cells = new int[length, 3];
                for (int x = 0; x < length; x++)
                {
                    cells[x, 1] = 1 + x % 4;
                    cells[x, 2] = 1 + (x + 1) % 4;
                }

                var board = new PuzzleBoard(cells, 1, true);
                var battle = Create(27);
                battle.Start();
                board.LineCleared += clear =>
                {
                    Require(clear.Shape == MatchShape.Line && clear.Count == length, "maximal line");
                    Require(battle.ApplyMatch(battle.BattleId, clear, out int added) && added == 3, "remaining capacity");
                    Require(!battle.ApplyMatch(battle.BattleId, clear, out _), "same removal cannot pay twice");
                };
                Require(board.ClearMatchLines() == length && battle.AcceptedMatches == 1, "one line one payment");
                Require(battle.GetBuffPercent(Element.Fire) == 9, "long line grants full bonus");
            }

            var overlap = new PuzzleBoard(new int[,] { { 0, 0, 1 }, { 0, 0, 2 }, { 0, 0, 3 } }, 1, true);
            var ids = new HashSet<long>();
            int squares = 0;
            overlap.LineCleared += clear =>
            {
                Require(ids.Add(clear.RewardId), "separate rewards despite shared tiles");
                if (clear.Shape == MatchShape.Square)
                {
                    squares++;
                }
            };
            Require(overlap.ClearMatchLines() == 6 && ids.Count == 4 && squares == 2, "two lines and two squares");
        }

        public static void CountdownSpawnsAndAdvances()
        {
            var battle = Create(3);
            Require(battle.StartWithCountdown() && !battle.StartWithCountdown() && !battle.Start(), "cannot skip or restart countdown");
            Require(battle.Phase == BattlePhase.Countdown && !battle.CanMatch && battle.Enemies.Count == 0,
                "no enemies or puzzle input at countdown start");
            Near(battle.CountdownRemaining, 3, "countdown starts at three");
            float cooldown = battle.Cooldown(0);
            Advance(battle, 1);
            Near(battle.CountdownRemaining, 2, "two seconds left");
            Advance(battle, 1);
            Near(battle.CountdownRemaining, 1, "one second left");
            Advance(battle, .99f);
            Near(battle.CountdownRemaining, .01f, "last countdown tick");
            Require(battle.Phase == BattlePhase.Countdown && battle.Enemies.Count == 0 && !battle.CanMatch &&
                !battle.ApplyMatch(battle.BattleId, 1, 0, 4, out _) && !battle.UsePotion(1, 1),
                "no early spawn, reward or potion");
            Require(battle.Shots == 0 && battle.EnemyAttacks == 0 && battle.Ammo.Count == 3 &&
                battle.AcceptedMatches == 0 && battle.Hp == battle.MaxHp, "combat is idle throughout countdown");
            Near(battle.Cooldown(0), cooldown, "weapon clock is held");
            battle.Tick(.01f);
            Require(battle.Phase == BattlePhase.Fighting && battle.CanMatch && battle.Enemies.Count == 1,
                "first enemy spawns at zero");
            Near(battle.CountdownRemaining, 0, "countdown finished");
            Near(battle.Enemies[0].Distance, 3, "spawn at original distance");
            Advance(battle, .2f);
            Require(battle.Enemies.Count == 1 && battle.Enemies[0].Distance < 3 && battle.AcceptedMatches == 0,
                "movement begins without a match");
            Require(battle.ApplyMatch(battle.BattleId, 1, 0, 4, out int added) && added == 10,
                "rejected countdown input does not consume reward id");

            var crossing = TrialBattleFactory.Create();
            Require(crossing.StartWithCountdown(), "countdown across long frames");
            crossing.Tick(2.95f);
            crossing.Tick(.15f);
            Require(crossing.Enemies.Count == 1, "only immediate spawns on crossing zero");
            Near(crossing.Enemies[0].Distance, 8 - .65f * .1f, "use only the frame time after zero");
            Advance(crossing, 1.8f);
            Require(crossing.Enemies.Count == 1, "delayed spawn time excludes countdown");
            Advance(crossing, .2f);
            Require(crossing.Enemies.Count == 2, "second spawn follows the first wave clock");

            var immediate = Create();
            Require(immediate.Start() && immediate.CanMatch && immediate.Enemies.Count == 1 &&
                !immediate.StartWithCountdown(), "explicit immediate start remains available");
        }

        public static void CountdownPauseAndAbandon()
        {
            var battle = Create();
            Require(battle.StartWithCountdown(), "begin pausable countdown");
            Advance(battle, 1.25f);
            battle.SetPaused(true);
            Advance(battle, 4);
            Near(battle.CountdownRemaining, 1.75f, "pause retains exact time");
            Require(battle.IsPaused && battle.Enemies.Count == 0 && !battle.CanMatch, "pause prevents spawn");
            battle.SetPaused(false);
            Advance(battle, 1.74f);
            Require(battle.Phase == BattlePhase.Countdown && battle.Enemies.Count == 0, "resumed countdown waits until zero");
            battle.Tick(.01f);
            Require(battle.Phase == BattlePhase.Fighting && battle.Enemies.Count == 1, "resume spawns once");

            var cancelled = Create();
            int endings = 0;
            cancelled.Ended += phase =>
            {
                Require(phase == BattlePhase.Abandoned, "abandon event");
                endings++;
            };
            Require(cancelled.StartWithCountdown(), "begin cancellable countdown");
            Advance(cancelled, 2.99f);
            cancelled.SetPaused(true);
            Require(cancelled.Abandon() && !cancelled.Abandon(), "abandon once during countdown");
            cancelled.SetPaused(false);
            Advance(cancelled, 4);
            Require(cancelled.Phase == BattlePhase.Abandoned && endings == 1 && cancelled.Enemies.Count == 0 &&
                !cancelled.CanMatch && !cancelled.StartWithCountdown(), "no delayed spawn after abandon");
            Near(cancelled.CountdownRemaining, 0, "abandon clears the countdown");
        }

        public static void ComparisonBoardAndOpeningClock()
        {
            foreach (WeaponKind kind in new[] { WeaponKind.Bow, WeaponKind.Shotgun })
            {
                foreach (int row in new[] { 2, 4 })
                {
                    var board = PuzzleBoard.CreateComparison(11);
                    board.FindAvailableShapes(out bool line, out bool square);
                    Require(line && square && board[3, 3] == 0 && board.FindMatches().Count == 0, "both options on stable fire board");
                    var battle = Voyage(new[] { Weapon(kind) }, false, 2, 4);
                    Require(!board.TrySwap(0, 0, 7, 7), "invalid opening swap");
                    Advance(battle, .05f);
                    Require(battle.CanMatch && battle.Shots == 0 && battle.Enemies[0].Distance < 2,
                        "invalid swap does not stop the opening clock");
                    Require(board.TrySwap(3, 3, 3, row), "illustrated move");
                    board.LineCleared += clear =>
                    {
                        Require(clear.Direct && clear.MoveId == 1 && clear.Shape == (row == 2 ? MatchShape.Line : MatchShape.Square), "shape metadata");
                        Require(battle.ApplyMatch(battle.BattleId, clear, out int added) && added == 10, "opening charge");
                    };
                    Require(board.ClearMatchLines() == 4 && battle.Ammo.Count == 18, "comparison reload");
                    Require(battle.GetBuffPercent(Element.Fire) == 6 && battle.AcceptedMatches == 1, "comparison fire bonus");
                    Require(battle.PierceReady == (row == 2 && kind == WeaponKind.Bow), "only bow and line");
                    Require(battle.GuardReady == (row == 4 && kind == WeaponKind.Shotgun), "only shotgun and square");
                    Advance(battle, .1f);
                    Require(battle.Shots == 1 && battle.Enemies[0].Distance < 2, "combat continues during first swap");
                }
            }
        }

        public static void PierceAndGuardAreSingleUse()
        {
            WeaponDefinition bow = Weapon(WeaponKind.Bow);
            WeaponDefinition shotgun = Weapon(WeaponKind.Shotgun);
            var battle = Voyage(new[] { bow, bow, shotgun }, false, 1, 1, 3);
            Match(battle, MatchShape.Line, 6, 1, 0);
            Match(battle, MatchShape.Line, 4, 1, 1);
            Match(battle, MatchShape.Square, 4, 1, 2);
            Match(battle, MatchShape.Square, 4, 2, 3);
            Require(battle.PierceCharges == 1 && battle.GuardCharges == 1, "independent, non-stacking traits");
            battle.SetPaused(true);
            Advance(battle, 2);
            Require(battle.PierceReady && battle.GuardReady, "pause preserves traits");
            battle.SetPaused(false);
            Advance(battle, .1f);
            Require(battle.PierceUses == 1 && battle.Shots == 3 && battle.Ammo.Count == 27, "one pierce across two bows");
            Near(battle.Enemies[1].Hp, 1000 - 16 * .6f, "nearest second target in spawn order");
            Near(battle.Enemies[2].Hp, 1000, "no third target");
            Advance(battle, .91f);
            Require(battle.GuardUses == 1 && battle.EnemyAttacks == 2 && battle.Hp == 99, "only first simultaneous hit guarded");
            Match(battle, MatchShape.Line, 4, 2, 4, 1);
            Match(battle, MatchShape.Square, 4, 2, 5, 1);
            Require(!battle.PierceReady && !battle.GuardReady && battle.Ammo.Count == 20, "cascade only reloads");
            Match(battle, MatchShape.Line, 4, 3, 6);
            Match(battle, MatchShape.Square, 4, 3, 7);
            battle.SetPaused(true);
            Require(battle.Abandon() && !battle.PierceReady && !battle.GuardReady, "finish clears traits");

            battle = Voyage(new[] { bow }, false, 3, 7);
            Match(battle, MatchShape.Line, 4, 1, 0);
            while (battle.Ammo.TrySpend())
            {
                // 0발에서 준비 상태를 확인합니다.
            }
            Advance(battle, .2f);
            Require(battle.PierceReady && battle.Shots == 0, "no ammo preserves pierce");
            Match(battle, MatchShape.Line, 3, 2, 1);
            Advance(battle, .01f);
            Near(battle.Enemies[0].Hp, 1000 - 16 * 1.3f, "single in-range target receives extra 30%");
            Require(battle.Ammo.Count == 5 && battle.PierceUses == 1, "extra hit costs no ammo");
            battle = Voyage(new[] { bow }, false, 7);
            Match(battle, MatchShape.Line, 4, 1, 0);
            Advance(battle, .2f);
            Require(battle.PierceReady && battle.PierceUses == 0, "out of range preserves pierce");
        }

        public static void BossWarningAndFallback()
        {
            var battle = Voyage(new[] { Weapon(WeaponKind.Pistol) }, true, 1);
            Advance(battle, 10);
            Require(battle.StrikeWarning && battle.StrikeSeconds == 5 && !battle.StrikeFallback, "warning after ten seconds");
            float hp = battle.Hp;
            battle.SetPaused(true);
            Advance(battle, 2);
            Require(battle.StrikeSeconds == 5, "pause freezes strike");
            battle.SetPaused(false);
            Advance(battle, 4);
            Require(battle.Hp == hp && battle.StrikeSeconds == 1, "no normal hits during warning");
            battle.SetStrikeShapeAvailable(false);
            Require(battle.StrikeFallback && battle.StrikeSeconds == 5, "impossible board restores five seconds");
            Match(battle, MatchShape.Line, 3, 1, 0);
            Match(battle, MatchShape.Line, 3, 1, 1);
            Match(battle, MatchShape.Line, 3, 1, 2, 1);
            Require(battle.StrikeProgress == 1, "one fallback credit per direct swap");
            Match(battle, MatchShape.Line, 3, 2, 3);
            Require(!battle.StrikeWarning && battle.StrikeCancels == 1 && battle.Hp == hp, "second swap cancels");
            Advance(battle, 6);
            Require(battle.StrikeWarning && battle.StrikeFallback, "next warning starts in fallback");
            hp = battle.Hp;
            Advance(battle, 5);
            Require(battle.StrikeHits == 1 && battle.Hp == hp - 2, "one double hit on timeout");

            battle = Voyage(new[] { Weapon(WeaponKind.Bow), Weapon(WeaponKind.Shotgun) }, true, 1);
            Advance(battle, 10);
            Match(battle, MatchShape.Line, 4, 1, 0);
            Require(battle.StrikeCancels == 1 && battle.PierceReady, "cancel keeps pierce");
            Advance(battle, 10);
            hp = battle.Hp;
            Match(battle, MatchShape.Square, 4, 2, 1);
            Require(battle.StrikeBlocks == 1 && !battle.GuardReady && battle.GuardUses == 1 && battle.Hp == hp, "square guards once");
        }

        private static WeaponDefinition Weapon(WeaponKind kind)
        {
            return new WeaponDefinition(kind.ToString(), kind, Element.Fire, WeaponGrade.Common, 5, .1f, 10);
        }

        private static BattleModel Voyage(WeaponDefinition[] weapons, bool boss, params float[] distances)
        {
            var spawns = Array.ConvertAll(distances, distance => new EnemySpawn(Enemy(), distance, 0));
            var battle = new BattleModel(weapons, new[] { new WaveDefinition(spawns) }, 100, 30, 8, 1);
            battle.ConfigureVoyage(boss);
            battle.Start();
            return battle;
        }

        private static void Match(BattleModel battle, MatchShape shape, int count, long move, long id, int cascade = 0)
        {
            var clear = new TileClear(1, count, shape, move, cascade, id);
            Require(battle.ApplyMatch(battle.BattleId, clear, out _), "accepted shape reward");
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
