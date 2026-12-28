using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>
    /// 실제 모델로 항해를 자동으로 돌려 완주율과 전투 길이를 잰다. 통과·실패를 판정하지 않는다.
    /// 조작 가정은 기획서 Ver0.1 §3.12와 같다. 가장 이득인 수를 고르는 비율이 숙련 100%, 보통 60%, 초보 30%다.
    /// 사람의 조작이 아니므로 값의 크기보다 바꾸기 전후의 차이를 본다.
    /// </summary>
    public static class VoyageSim
    {
        // FEVER는 실시간이라 교환 한 번에 걸리는 시간으로 바꿔 넣는다.
        private const float FeverSwapSeconds = 1.6f;
        private static readonly string[] SkillNames = { "숙련", "보통", "초보" };
        private static readonly int[] SkillPercent = { 100, 60, 30 };
        private static readonly string[] LevelNames = { "쉬움", "일반", "어려움", "최고" };
        private static readonly string[] FightNames = { "일반", "정예", "보스", "특수" };

        private sealed class Tally
        {
            public int Runs;
            public readonly int[] Reached = new int[3];
            public readonly int[] Deaths = new int[4];
            // [전투 종류, 구간]
            public readonly int[,] Fights = new int[4, 3];
            public readonly int[,] Wins = new int[4, 3];
            public readonly int[,] Swaps = new int[4, 3];
            public readonly int[,] Turns = new int[4, 3];
            public readonly double[,] Lost = new double[4, 3];
            public readonly int[,] Untouched = new int[4, 3];
        }

        // 거짓이면 표적을 지정하지 않는다. 병렬 실행 전에 한 번만 정한다.
        private static bool designate = true;

        // 2·3구간 일반전 강화 비교용이다. 게임 값은 바꾸지 않고 만든 전투에만 덧씌운다.
        private static int tougherHp;
        private static int tougherAttack;
        private static bool rush;
        // 폭풍방패 HP를 몇 %로 둘지 정하고 그 전투만 따로 센다.
        private static int shieldHp;
        private static int shieldFights;
        private static int shieldWins;
        private static int shieldSwaps;
        // 정예·보스·준정예의 종류별 [전투, 승리, 교환, 잃은 HP]. elite=n은 새 정예의 공격을 n%로, breaks=n은 그로기까지의 횟수를 바꾼다.
        private static readonly SortedDictionary<string, double[]> Foes = new SortedDictionary<string, double[]>();
        private static int eliteAttack;
        private static int breaks;
        // ehp=n 새 정예·구름선장 HP n%, first=1 그들의 첫 행동을 1턴 뒤로, ash=n 잿불거인 HP n%.
        private static int eliteHp;
        private static int ashHp;
        private static bool firstFast;

        /// <summary>
        /// sim [항해 수] [지도 규칙 2~4] [events=0이면 이벤트를 모두 지나침].
        /// 위치와 무관하게 target=none(표적 지정 안 함), level=0~3(그 난이도만)을 더할 수 있다.
        /// hp=n(2·3구간 일반전 적 HP +n%), atk=n(공격 +n%), rush=1(모든 적이 매번 1턴 뒤 행동)은 강화 시험용이다.
        /// </summary>
        public static void Run(string[] args)
        {
            designate = !args.Contains("target=none");
            string pick = args.FirstOrDefault(a => a.StartsWith("level="));
            int only = pick == null ? -1 : int.Parse(pick.Substring("level=".Length));
            tougherHp = Option(args, "hp=");
            tougherAttack = Option(args, "atk=");
            rush = Option(args, "rush=") == 1;
            shieldHp = Option(args, "shield=");
            eliteAttack = Option(args, "elite=");
            breaks = Option(args, "breaks=");
            eliteHp = Option(args, "ehp=");
            ashHp = Option(args, "ash=");
            firstFast = Option(args, "first=") == 1;
            args = args.Where(a => a != "target=none" && !a.StartsWith("level=") &&
                !a.StartsWith("hp=") && !a.StartsWith("atk=") && !a.StartsWith("rush=") && !a.StartsWith("shield=") && !a.StartsWith("elite=") && !a.StartsWith("breaks=") && !a.StartsWith("ehp=") && !a.StartsWith("ash=") && !a.StartsWith("first=")).ToArray();
            int runs = args.Length > 1 ? int.Parse(args[1]) : 400;
            int rule = args.Length > 2 ? int.Parse(args[2]) : Voyage.NewChartRule;
            bool trade = args.Length <= 3 || args[3] != "events=0";
            Console.WriteLine($"항해 {runs}회씩 · 규칙 {rule} · 이벤트 {(trade ? "응함" : "지나침")}" +
                (designate ? "" : " · 표적 지정 안 함"));
            for (int level = 0; level < 4; level++)
            {
                if (only >= 0 && level != only)
                {
                    continue;
                }
                for (int skill = 0; skill < 3; skill++)
                {
                    shieldFights = shieldWins = shieldSwaps = 0;
                    Foes.Clear();
                    Tally tally = Measure(runs, level, skill, rule, trade);
                    Console.WriteLine($"{LevelNames[level]} {SkillNames[skill]}  10·20·30층 " +
                        string.Join(" ", tally.Reached.Select(n => $"{100.0 * n / runs:0.0}%")) + "  사망(100회당) " +
                        string.Join(" ", tally.Deaths.Select((n, i) => $"{FightNames[i]} {100.0 * n / runs:0}")));
                    int seen = Math.Max(1, shieldFights);
                    Console.WriteLine($"    폭풍방패 승률 {100.0 * shieldWins / seen:0.0}%  교환 {1.0 * shieldSwaps / seen:0.0}");
                    foreach (KeyValuePair<string, double[]> f in Foes)
                    {
                        Console.WriteLine($"    종류 {f.Key}  전투 {f.Value[0]:0}  승률 {100 * f.Value[1] / f.Value[0]:0.0}%  " +
                            $"교환 {f.Value[2] / f.Value[0]:0.0}  잃은 HP {100 * f.Value[3] / f.Value[0]:0}%");
                    }
                    if (level == 0 || (level == 3 && skill == 0))
                    {
                        PrintFights(tally);
                    }
                }
            }
        }

        private static int Option(string[] args, string name)
        {
            string found = args.FirstOrDefault(a => a.StartsWith(name));
            return found == null ? 0 : int.Parse(found.Substring(name.Length));
        }

        private static void Toughen(TurnBattle b)
        {
            foreach (TurnEnemy e in b.Enemies)
            {
                e.MaxHp = e.MaxHp * (100 + tougherHp) / 100;
                e.Hp = e.MaxHp;
                e.Shield = e.Shield * (100 + tougherHp) / 100;
                int attack = (e.Attack * (100 + tougherAttack) + 50) / 100;
                // 이미 세운 첫 행동의 수치도 같은 비율로 올린다. 강타는 공격의 2배다.
                if (e.Action != TurnAction.Boost)
                {
                    e.Amount = e.Attack == 0 ? e.Amount : e.Amount * attack / e.Attack;
                }
                e.Attack = attack;
            }
        }

        // 강타는 대응할 2턴을 남긴다.
        private static void Hurry(TurnBattle b)
        {
            foreach (TurnEnemy e in b.Enemies)
            {
                if (e.Action != TurnAction.Heavy)
                {
                    e.Ready = 1;
                }
            }
        }

        private static void PrintFights(Tally t)
        {
            for (int kind = 0; kind < 4; kind++)
            {
                for (int part = 0; part < 3; part++)
                {
                    int n = Math.Max(1, t.Fights[kind, part]);
                    Console.WriteLine($"    {FightNames[kind]} {part + 1}구간  승률 {100.0 * t.Wins[kind, part] / n:0.0}%  " +
                        $"교환 {1.0 * t.Swaps[kind, part] / n:0.0}  적 턴 {1.0 * t.Turns[kind, part] / n:0.0}  " +
                        $"잃은 HP {100 * t.Lost[kind, part] / n:0}%  적 차례 없음 {100.0 * t.Untouched[kind, part] / n:0}%");
                }
            }
        }

        private static Tally Measure(int runs, int level, int skill, int rule, bool trade)
        {
            var total = new Tally { Runs = runs };
            Parallel.For(0, runs, new ParallelOptions { MaxDegreeOfParallelism = 8 }, i =>
            {
                var one = new Tally();
                Play(one, 1000 + i, level, SkillPercent[skill], rule, trade);
                lock (total)
                {
                    Merge(total, one);
                }
            });
            return total;
        }

        private static void Merge(Tally to, Tally from)
        {
            for (int i = 0; i < 3; i++)
            {
                to.Reached[i] += from.Reached[i];
            }
            for (int kind = 0; kind < 4; kind++)
            {
                to.Deaths[kind] += from.Deaths[kind];
                for (int part = 0; part < 3; part++)
                {
                    to.Fights[kind, part] += from.Fights[kind, part];
                    to.Wins[kind, part] += from.Wins[kind, part];
                    to.Swaps[kind, part] += from.Swaps[kind, part];
                    to.Turns[kind, part] += from.Turns[kind, part];
                    to.Lost[kind, part] += from.Lost[kind, part];
                    to.Untouched[kind, part] += from.Untouched[kind, part];
                }
            }
        }

        private static void Play(Tally tally, int seed, int level, int skill, int rule, bool trade)
        {
            var random = new Random(seed);
            // 10층 보스를 이겨 본 기록으로 잰다. 그래야 폭풍방패까지 나온다.
            var run = new Voyage { TutorialDone = true, UnlockedDifficulty = level, GateBeaten = true };
            Need(run.Start(seed, level));
            run.ChartRule = rule;
            while (run.Active)
            {
                switch (run.Phase)
                {
                    case VoyagePhase.Map: Need(run.Enter(random.Next(run.Routes.Length))); break;
                    case VoyagePhase.Fight:
                        if (!Fight(tally, run, random, skill))
                        {
                            return;
                        }
                        break;
                    case VoyagePhase.Reward: Need(run.SelectPack(0)); break;
                    case VoyagePhase.Relic: Need(run.ChooseRelic(random.Next(run.Chosen.Relics.Count))); break;
                    case VoyagePhase.Claim: Claim(run); break;
                    case VoyagePhase.Shop: Shop(run); break;
                    case VoyagePhase.Rest:
                        while (run.Hp * 2 < run.MaxHp && Array.IndexOf(run.Potions, 0) >= 0)
                        {
                            Need(run.UsePotion(Array.IndexOf(run.Potions, 0)));
                        }
                        Need(run.Rest(run.Hp * 10 >= run.MaxHp * 7));
                        break;
                    case VoyagePhase.Event:
                        int weapon = Enumerable.Range(0, run.Weapons.Count).Where(run.CanTune).DefaultIfEmpty(-1).First();
                        bool safe = (run.Hp - run.EventCost) * 2 >= run.MaxHp;
                        Need(run.EventChoice(trade && safe && run.EventBlock(weapon) == null, weapon));
                        break;
                    default: throw new InvalidOperationException(run.Phase.ToString());
                }
            }
        }

        private static void Need(bool ok)
        {
            if (!ok)
            {
                throw new InvalidOperationException("모의 항해가 거부된 선택을 했다");
            }
        }

        private static void Claim(Voyage run)
        {
            Product item = run.Pending;
            if (item.Kind == ProductKind.Equipment)
            {
                // 영구 장비 없이 재는 것이 기준이라 착용하지 않는다.
                Need(run.Accept(1));
                return;
            }
            if (item.Kind == ProductKind.Weapon)
            {
                int weakest = Enumerable.Range(0, run.Weapons.Count).OrderBy(i => run.Weapons[i].Code / 12).First();
                Need(item.Code / 12 > run.Weapons[weakest].Code / 12 ? run.Accept(weakest) : run.Decline());
                return;
            }
            Need(run.Decline());
        }

        private static void Shop(Voyage run)
        {
            for (int i = 0; i < run.Stock.Count && run.Phase == VoyagePhase.Shop; i++)
            {
                Product item = run.Stock[i];
                bool want = item.Kind == ProductKind.Relic ||
                    (item.Kind == ProductKind.Weapon && (run.Weapons.Count < 6 || item.Code >= 12)) ||
                    (item.Kind == ProductKind.Potion && Array.IndexOf(run.Potions, -1) >= 0);
                if (!item.Sold && want && run.Gold >= run.Price(item))
                {
                    Need(run.Buy(i));
                    if (run.Phase == VoyagePhase.Claim)
                    {
                        Claim(run);
                    }
                }
            }
            Need(run.LeaveShop());
        }

        // 전투 시작과 결과 반영은 TurnVoyage.BeginBattle, SettleBattle과 같은 값을 쓴다.
        private static bool Fight(Tally tally, Voyage run, Random random, int skill)
        {
            var bonuses = new TurnBonuses
            {
                ExtraMoves = run.ExtraMoves, AttackPercent = run.AttackPercent, StartArmor = run.StartArmor,
                EarthCapBonus = run.EarthCapBonus, FeverKeep = run.FeverKeep, SkillKeep = run.SkillKeep,
                Shuffles = run.Shuffles, PermanentRevives = run.PermanentRevives,
                ConsumableRevives = run.ConsumableRevives, KeepArmor = run.KeepArmor,
                WaterBonus = run.WaterBonus, FireBonus = run.FireBonus, LightningBonus = run.LightningBonus,
                FeverExtra = run.FeverExtra, ChainDouble = run.ChainDouble,
                FirstMoveLoss = run.NextMoveLoss, EnemyHp = run.NextEnemyHp
            };
            TurnFight fight = run.Stop == StopKind.Elite ? TurnFight.Elite : run.Stop == StopKind.Boss ? TurnFight.Boss :
                run.Stop == StopKind.Special ? TurnFight.Special : TurnFight.Normal;
            TurnBattle b = TurnBattle.Create(unchecked(run.Seed ^ run.Floor * 73939 ^ run.Branch * 29), run.Difficulty,
                run.Floor, fight, run.Hp, run.MaxHp,
                run.Weapons.Select(w => new TurnWeapon(w.Code, w.Element, w.Charge, w.Tuned)).ToArray(),
                run.Potions, run.Fever + run.StartFever, false, bonuses, run.EnemyRule, run.FoeRole);
            int kind = (int)fight;
            int part = (run.Floor - 1) / Voyage.SectionFloors;
            int revives = run.ConsumableRevives;
            int before = run.Hp;
            int swaps = 0;
            bool later = fight == TurnFight.Normal && part > 0;
            if (later)
            {
                Toughen(b);
            }
            bool shield = b.Enemies[0].Role == TurnRole.StormShield;
            if (shield && shieldHp > 0)
            {
                TurnEnemy boss = b.Enemies[0];
                boss.MaxHp = boss.MaxHp * shieldHp / 100;
                boss.Hp = boss.MaxHp;
            }
            TurnEnemy head = b.Enemies[0];
            if (breaks > 0 && head.LightningBreak > 0)
            {
                head.LightningBreak = breaks;
            }
            if (eliteAttack > 0 && head.Role >= TurnRole.ThunderArcher && head.Role <= TurnRole.Jailer)
            {
                int attack = (head.Attack * eliteAttack + 50) / 100;
                if (head.Action == TurnAction.Attack || head.Action == TurnAction.Heavy || head.Action == TurnAction.Fixed)
                {
                    head.Amount = head.Amount * attack / head.Attack;
                }
                head.Attack = attack;
            }
            bool plain = head.Role >= TurnRole.ThunderArcher && head.Role <= TurnRole.Jailer;
            if (plain || head.Role == TurnRole.Captain)
            {
                if (eliteHp > 0)
                {
                    head.MaxHp = head.MaxHp * eliteHp / 100;
                    head.Hp = head.MaxHp;
                }
                if (firstFast)
                {
                    head.Ready = 1;
                }
            }
            if (ashHp > 0 && head.Role == TurnRole.AshGiant)
            {
                head.MaxHp = head.MaxHp * ashHp / 100;
                head.Hp = head.MaxHp;
            }
            string kindName = fight == TurnFight.Elite || fight == TurnFight.Boss || head.SemiElite ? head.Name : null;
            for (int step = 0; !b.Finished && step < 2000; step++)
            {
                if (later && rush)
                {
                    Hurry(b);
                }
                swaps += Act(b, random, skill) ? 1 : 0;
            }
            if (shield)
            {
                System.Threading.Interlocked.Increment(ref shieldFights);
                System.Threading.Interlocked.Add(ref shieldSwaps, swaps);
                System.Threading.Interlocked.Add(ref shieldWins, b.Won ? 1 : 0);
            }
            if (kindName != null)
            {
                lock (Foes)
                {
                    if (!Foes.TryGetValue(kindName, out double[] f))
                    {
                        Foes[kindName] = f = new double[4];
                    }
                    f[0]++;
                    f[1] += b.Won ? 1 : 0;
                    f[2] += swaps;
                    f[3] += Math.Max(0, before - b.Hp) / (double)run.MaxHp;
                }
            }
            tally.Fights[kind, part]++;
            tally.Swaps[kind, part] += swaps;
            tally.Turns[kind, part] += b.EnemyTurns;
            tally.Untouched[kind, part] += b.EnemyTurns == 0 ? 1 : 0;
            tally.Lost[kind, part] += Math.Max(0, before - b.Hp) / (double)run.MaxHp;
            if (!b.Won)
            {
                tally.Deaths[kind]++;
                return false;
            }
            tally.Wins[kind, part]++;
            run.Hp = b.Hp;
            run.Fever = b.Fever;
            run.Potions = (int[])b.Potions.Clone();
            for (int i = 0; i < run.Weapons.Count; i++)
            {
                run.Weapons[i].Charge = b.Weapons[i].Charge;
            }
            run.ConsumeRevives(revives - b.Bonuses.ConsumableRevives);
            Need(run.Win());
            if (fight == TurnFight.Boss)
            {
                tally.Reached[part]++;
            }
            return true;
        }

        /// <summary>행동 하나를 한다. 교환했으면 true.</summary>
        private static bool Act(TurnBattle b, Random random, int skill)
        {
            if (b.FeverPrompt || b.CanFever)
            {
                Need(b.StartFever());
                return false;
            }
            for (int i = 0; !b.InFever && i < b.Potions.Length; i++)
            {
                bool useful = b.Potions[i] == 0 ? b.Hp * 2 < b.MaxHp :
                    b.Potions[i] == 4 ? b.ExpectedDamage > b.Armor + b.Hp / 2 :
                    b.Potions[i] == 3 && b.Kind != TurnFight.Normal && b.Moves == 3;
                if (useful && b.CanUsePotion(i))
                {
                    Need(b.UsePotion(i));
                    return false;
                }
            }
            int weakest = Enumerable.Range(0, b.Enemies.Length).Where(i => b.Enemies[i].Alive).OrderBy(i => b.Enemies[i].Hp).First();
            if (designate && b.Target != weakest)
            {
                b.Select(weakest);
            }
            (int from, int to) = PickSwap(b, random, skill);
            Need(b.Swap(from, to));
            if (b.InFever && !b.Finished)
            {
                b.Tick(FeverSwapSeconds);
            }
            return true;
        }

        private static (int, int) PickSwap(TurnBattle b, Random random, int skill)
        {
            var puzzle = new TurnBoard(b.Board, b.Sealed, b.Size);
            var all = new List<(int, int)>();
            (int, int) best = (b.HintA, b.HintB);
            double most = double.MinValue;
            for (int i = 0; i < b.Board.Length; i++)
            {
                for (int turn = 0; turn < 2; turn++)
                {
                    int j = i + (turn == 0 ? 1 : b.Size);
                    if (!puzzle.Adjacent(i, j) || b.Sealed[i] || b.Sealed[j] || b.Board[i] == b.Board[j])
                    {
                        continue;
                    }
                    puzzle.Exchange(i, j);
                    if (puzzle.Scan())
                    {
                        all.Add((i, j));
                        double score = Score(b, puzzle);
                        if (score > most)
                        {
                            most = score;
                            best = (i, j);
                        }
                    }
                    puzzle.Exchange(i, j);
                }
            }
            return random.Next(100) < skill ? best : all[random.Next(all.Count)];
        }

        // 떨어질 룬은 모르는 채로 지금 보이는 매치의 이득만 피해량 기준으로 어림한다.
        private static double Score(TurnBattle b, TurnBoard puzzle)
        {
            int alive = b.Enemies.Count(e => e.Alive);
            int danger = b.ExpectedDamage;
            double score = puzzle.Removed.Count * (b.InFever ? 0 : .8);
            double empty = b.Weapons.Sum(w => w.Capacity == 0 ? 0 : (1.0 - (double)w.Ammo / w.Capacity) * w.Power * .5);
            foreach (int i in puzzle.Removed)
            {
                switch (b.Board[i])
                {
                    case Element.Fire: score += b.FireDamage; break;
                    case Element.Lightning: score += b.LightningDamage * alive; break;
                    case Element.Water: score += b.WaterArmor * (danger > b.Armor ? 2 : .4); break;
                    case Element.Earth: score += danger * .08; break;
                    default: score += empty * .4; break;
                }
            }
            for (int i = 0; i < puzzle.Shapes.Count; i++)
            {
                foreach (TurnWeapon w in b.Weapons)
                {
                    if (w.Required > 0 && w.Shape == puzzle.Shapes[i])
                    {
                        score += (w.Element == puzzle.Elements[i] ? 2.0 : 1.0) / w.Required * w.Power * w.Tier * Math.Max(1, w.Cost) * 1.5;
                    }
                }
                if (b.BossHint.Length > 0)
                {
                    score += puzzle.Shapes[i] == RuneShape.Four ? danger * 3 : puzzle.Shapes[i] == RuneShape.Square ? danger : 0;
                }
            }
            return score;
        }
    }
}
