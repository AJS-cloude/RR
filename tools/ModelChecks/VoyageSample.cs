using System;
using System.Collections.Generic;
using Subcom;
using Subcom.Realtime;

// UI 대기와 애니메이션을 제외한 전투 모델의 고정 입력 표본입니다.
internal static class VoyageSample
{
    private const int SeedCount = 30;
    private const int TicksPerSecond = 20;
    private const int SwapInterval = 3 * TicksPerSecond;

    internal static void Run()
    {
        Console.WriteLine("MODEL ONLY seeds=0..29 speed=1 tick=0.05s countdown=3s(excluded) swap=3s floor2_opening=0s cascades=instant");
        var firstWins = new List<int>();
        int idleWins = 0;
        for (int seed = 0; seed < SeedCount; seed++)
        {
            if (PlayFirst(seed, false, out _) != null)
            {
                idleWins++;
            }

            if (PlayFirst(seed, true, out int ticks) != null)
            {
                firstWins.Add(ticks);
            }
        }

        firstWins.Sort();
        string median = "n/a";
        if (firstWins.Count > 0)
        {
            int lower = firstWins[(firstWins.Count - 1) / 2];
            int upper = firstWins[firstWins.Count / 2];
            median = FormattableString.Invariant($"{(lower + upper) / (2.0 * TicksPerSecond):0.###}s");
        }

        Console.WriteLine($"floor=1 idle_wins={idleWins}/{SeedCount} wins={firstWins.Count}/{SeedCount} median_win_time={median}");
        SampleChoice(WeaponKind.Bow);
        SampleChoice(WeaponKind.Shotgun);
    }

    private static void SampleChoice(WeaponKind weapon)
    {
        int entered = 0;
        int wins = 0;
        int used = 0;
        for (int seed = 0; seed < SeedCount; seed++)
        {
            // 같은 입력으로 1층을 재현해 두 선택 모두 실제 잔여 체력으로 입장합니다.
            RunProgress run = PlayFirst(seed, true, out _);
            if (run == null)
            {
                continue;
            }

            if (!run.ChooseFirstWeapon(weapon) || !run.Enter(1) || !run.IsComparisonBattle)
            {
                throw new InvalidOperationException($"Cannot enter floor 2 seed={seed} weapon={weapon}");
            }

            entered++;
            BattleModel battle = run.StartFight();
            Play(battle, PuzzleBoard.CreateComparison(seed), true, weapon == WeaponKind.Bow ? 19 : 35);
            if (battle.Phase == BattlePhase.Won)
            {
                wins++;
            }

            if ((weapon == WeaponKind.Bow ? battle.PierceUses : battle.GuardUses) > 0)
            {
                used++;
            }
        }

        string trait = weapon == WeaponKind.Bow ? "pierce" : "guard";
        Console.WriteLine($"floor=2 weapon={weapon} wins={wins}/{entered} {trait}_used_in_battles={used}/{entered}");
    }

    private static RunProgress PlayFirst(int seed, bool swap, out int ticks)
    {
        RunProgress run = new Profile().DepartFirstVoyage(seed);
        if (run == null || !run.Enter(1))
        {
            throw new InvalidOperationException($"Cannot enter floor 1 seed={seed}");
        }

        BattleModel battle = run.StartFight();
        ticks = Play(battle, new PuzzleBoard(seed, run.Size, run.Size, squares: true), swap);
        if (battle.Phase != BattlePhase.Won)
        {
            return null;
        }

        if (!run.Win() || !run.Advance())
        {
            throw new InvalidOperationException($"Cannot advance seed={seed}");
        }

        return run;
    }

    private static int Play(BattleModel battle, PuzzleBoard board, bool swap, int openingTarget = -1)
    {
        void Reward(TileClear clear)
        {
            if (!battle.ApplyMatch(battle.BattleId, clear, out _))
            {
                throw new InvalidOperationException("Board payment rejected");
            }
        }

        board.LineCleared += Reward;
        try
        {
            // 전투 시간과 교환 간격은 두 층 모두 3초 카운트가 끝난 순간부터 잽니다.
            for (int frame = 0; frame < 3 * TicksPerSecond; frame++)
            {
                if (battle.Phase != BattlePhase.Countdown || battle.Enemies.Count != 0 || battle.CanMatch)
                {
                    throw new InvalidOperationException("Unexpected combat during countdown");
                }

                battle.Tick(1f / TicksPerSecond);
            }

            if (battle.Phase != BattlePhase.Fighting || battle.Enemies.Count == 0 || !battle.CanMatch)
            {
                throw new InvalidOperationException("First wave did not spawn at zero");
            }

            // 2층은 적이 소환된 직후 예시 수를 자동 입력합니다.
            if (openingTarget >= 0)
            {
                Resolve(board, 27, openingTarget);
            }

            for (int tick = 1; tick <= 300 * TicksPerSecond; tick++)
            {
                battle.Tick(1f / TicksPerSecond);
                if (battle.IsFinished)
                {
                    return tick;
                }

                if (swap && tick % SwapInterval == 0)
                {
                    if (!board.TryFindMove(out int from, out int to))
                    {
                        throw new InvalidOperationException("No legal move after refill");
                    }

                    Resolve(board, from, to);
                }
            }

            throw new InvalidOperationException("Battle did not end in 300 simulated seconds");
        }
        finally
        {
            board.LineCleared -= Reward;
        }
    }

    private static void Resolve(PuzzleBoard board, int from, int to)
    {
        int width = board.Width;
        if (!board.TrySwap(from % width, from / width, to % width, to / width))
        {
            throw new InvalidOperationException($"Invalid sample move {from} -> {to}");
        }

        for (int chain = 0; chain < 32 && board.ClearMatchLines() > 0; chain++)
        {
            board.CollapseAndRefill();
        }

        if (board.FindMatches().Count > 0 || !board.HasMove())
        {
            board.Shuffle();
        }
    }
}
