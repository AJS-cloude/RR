using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public static class BattleCases
    {
        private static readonly JsonSerializerOptions Fields = new JsonSerializerOptions
        {
            IncludeFields = true, IgnoreReadOnlyProperties = true
        };

        public static void Run()
        {
            BoardSizes();
            ShapeRules();
            Tutorial();
            EnemyOrder();
            Weapons();
            WeaponInfo();
            Survival();
            FeverAndPotions();
            WavesAndBoss();
            Effects();
            RestorationBoundaries();
            Replay();
            // 무작위 검사를 먼저 돌려 결함을 스스로 잡는지 드러낸다. 잡지 못해도 고정 재현이 뒤에서 판정한다.
            RandomBattles();
            DefeatCharge();
            Focus();
        }

        // 전투 규칙을 바꾸기 전후에 같아야 하는 상태를 한 줄에 하나씩 남겨 파일로 비교한다.
        public static void WriteState(string path)
        {
            var lines = new List<string>();
            void Record(string name, TurnBattle b) => lines.Add(name + "\t" + JsonSerializer.Serialize(b, Fields));
            // 첫 전투(난수 상태 9)의 안내 교환 세 번.
            TurnBattle first = Create(555, 0, first: true);
            Check(first.Select(0), "tutorial target");
            for (int move = 1; move <= 3; move++)
            {
                Move(first);
                Record($"first move={move}", first);
            }
            // 쓰러지지 않는 지정 표적. 다중의 둘째 표적과 광역도 함께 본다.
            foreach (int code in new[] { 0, 1, 2, 8 })
            {
                for (int seed = 1; seed <= 100; seed++)
                {
                    TurnBattle b = Create(seed, code: code, count: 6);
                    Dummies(b, 10000, 10000, 10000);
                    Check(b.Select(2), "select");
                    Move(b);
                    Record($"designated code={code} seed={seed}", b);
                }
            }
            File.WriteAllLines(path, lines);
            Console.WriteLine($"STATE_WRITTEN {lines.Count} {Path.GetFullPath(path)}");
        }

        // 2026-12-28 승인: 지정한 적이 없으면 교환마다 생존 적 하나를 뽑아 그 적이 살아 있는 동안 노린다.
        // 실패해도 예외를 올리지 않고 종료 코드만 남겨 뒤의 검사가 계속 돈다.
        private static void Focus()
        {
            int failed = Pending("focus kept", FocusKept) + Pending("focus redrawn", FocusRedrawn) +
                Pending("designated kept", DesignatedKept) + Pending("designated death", DesignatedDeath) +
                Pending("fever redraw", FeverRedraw) + Pending("second target", SecondTarget) +
                Pending("area draws nothing", AreaDrawsNothing) + Pending("focus restored", FocusRestored) +
                Pending("wipe", Wipe);
            Console.WriteLine(failed == 0 ? "FOCUS_CASES_OK" : $"FOCUS_CASES_FAILED {failed}");
        }

        private static int Pending(string name, Action test)
        {
            try
            {
                test();
                return 0;
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"FOCUS_FAIL {name}: {ex.Message}");
                Environment.ExitCode = 1;
                return 1;
            }
        }

        // 행동하지 않고 반격하지 않는 표적으로 바꾼다.
        private static void Dummies(TurnBattle b, params int[] hp)
        {
            b.Enemies = hp.Select(n => new TurnEnemy
            {
                Name = "표적", Hp = n, MaxHp = n, BaseSpeed = 5, Ready = 3, Action = TurnAction.Attack
            }).ToArray();
        }

        // 적 하나를 고른 사건: 화염 룬의 타격, 무기의 발사, 단일 무기의 연발 타격.
        private static List<TurnEvent> Aimed(TurnBattle b)
        {
            var aimed = new List<TurnEvent>();
            bool fire = false;
            foreach (TurnEvent x in b.Events)
            {
                if (x.Kind == TurnEventKind.Rune)
                {
                    fire = x.Element == Element.Fire;
                    continue;
                }
                bool shot = (x.Kind == TurnEventKind.Basic || x.Kind == TurnEventKind.Skill) && x.Enemy >= 0;
                bool hit = x.Kind == TurnEventKind.Hit;
                if (shot || (hit && (fire || (x.Slot >= 0 && b.Weapons[x.Slot].Aim == TurnAim.Single))))
                {
                    aimed.Add(x);
                }
                fire &= !hit;
            }
            return aimed;
        }

        // 노리던 적이 살아 있는데 표적이 바뀌면 실패한다. 바뀐 횟수를 돌려준다.
        private static int Switches(List<TurnEvent> aimed, string name)
        {
            int switches = 0;
            for (int i = 1; i < aimed.Count; i++)
            {
                int last = aimed[i - 1].Enemy;
                if (aimed[i].Enemy != last)
                {
                    Check(!aimed[i].Enemies[last].Alive, name);
                    switches++;
                }
            }
            return switches;
        }

        private static void FocusKept()
        {
            int[] drawn = new int[3];
            // 첫 매치 뒤의 화염 룬까지 본 시드가 있어야 연쇄 구간의 유지를 확인한 것이다.
            int chained = 0;
            foreach (int code in new[] { 2, 0, 1 })
            {
                for (int seed = 1; seed <= 300; seed++)
                {
                    TurnBattle b = Create(seed, code: code, count: 6);
                    Dummies(b, 10000, 10000, 10000);
                    Move(b);
                    List<TurnEvent> aimed = Aimed(b);
                    Check(aimed.Count >= 6 && Switches(aimed, $"code {code} seed {seed}") == 0, $"one target {code}/{seed}");
                    Check(b.Target == -1, "draw is not a designation");
                    chained += b.Events.SkipWhile(x => x.Kind != TurnEventKind.Match || x.Value == 0)
                        .Any(x => x.Kind == TurnEventKind.Rune && x.Element == Element.Fire) ? 1 : 0;
                    if (code == 2)
                    {
                        drawn[aimed[0].Enemy]++;
                    }
                }
            }
            Check(drawn.All(n => n >= 70), "even draw " + string.Join(",", drawn));
            Check(chained >= 10, "chain coverage " + chained);
        }

        // 다중 공격의 둘째는 첫 표적이 아닌 적이고, 지정이 있으면 첫 표적은 지정 적이다.
        private static void SecondTarget()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                foreach (bool designated in new[] { false, true })
                {
                    TurnBattle b = Create(seed, code: 0, count: 6);
                    Dummies(b, 10000, 10000, 10000);
                    if (designated)
                    {
                        Check(b.Select(1), "select");
                    }
                    Move(b);
                    var hits = b.Events.Where(x => x.Kind == TurnEventKind.Hit && x.Slot >= 0).ToList();
                    Check(hits.Count == 12, $"two hits each {seed}");
                    for (int i = 0; i < hits.Count; i += 2)
                    {
                        Check(hits[i].Enemy != hits[i + 1].Enemy, $"distinct {seed}");
                        Check(!designated || hits[i].Enemy == 1, $"designated first {seed}");
                    }
                }
            }
        }

        // 광역만 든 교환은 화염 룬이 없으면 지정 여부와 무관하게 난수를 똑같이 쓴다.
        private static void AreaDrawsNothing()
        {
            int covered = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                TurnBattle plain = Create(seed, code: 8);
                TurnBattle chosen = Create(seed, code: 8);
                Dummies(plain, 10000, 10000, 10000);
                Dummies(chosen, 10000, 10000, 10000);
                Check(chosen.Select(1), "select");
                Move(plain);
                Move(chosen);
                if (plain.Events.Any(x => x.Kind == TurnEventKind.Rune && x.Element == Element.Fire))
                {
                    continue;
                }
                Check(plain.RandomState == chosen.RandomState, $"seed {seed}");
                covered++;
            }
            Check(covered >= 50, "area coverage " + covered);
        }

        // 뽑은 표적은 교환을 넘어 남지 않으므로 저장했다가 복원해도 다음 교환이 같다.
        private static void FocusRestored()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                TurnBattle b = Create(seed, code: 1, count: 6);
                Dummies(b, 10000, 10000, 10000);
                Move(b);
                TurnBattle copy = JsonSerializer.Deserialize<TurnBattle>(JsonSerializer.Serialize(b, Fields), Fields);
                Move(b);
                Move(copy);
                Check(JsonSerializer.Serialize(b, Fields) == JsonSerializer.Serialize(copy, Fields), $"seed {seed}");
            }
        }

        // 교환 도중 전멸해도 남은 매치와 무기가 예외 없이 끝난다.
        private static void Wipe()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                TurnBattle b = Create(seed, code: 1, count: 6);
                Dummies(b, 1, 1, 1);
                Move(b);
                Check(b.Won && b.IsValid(), $"seed {seed}");
            }
        }

        private static void FocusRedrawn()
        {
            int switches = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                TurnBattle b = Create(seed, code: 1, count: 6);
                Dummies(b, 14, 14, 14);
                Move(b);
                switches += Switches(Aimed(b), $"seed {seed}");
                Check(b.Target == -1, "draw is not a designation");
            }
            Check(switches >= 200, "redraw coverage " + switches);
        }

        private static void DesignatedKept()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                TurnBattle b = Create(seed, code: 1, count: 6);
                Dummies(b, 10000, 10000, 10000);
                Check(b.Select(2), "select");
                Move(b);
                Check(Aimed(b).All(x => x.Enemy == 2) && b.Target == 2, $"seed {seed}");
            }
        }

        private static void DesignatedDeath()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                TurnBattle b = Create(seed, code: 1, count: 6);
                Dummies(b, 14, 10000, 10000);
                Check(b.Select(0), "select");
                Move(b);
                var after = Aimed(b).Where(x => x.Enemy != 0).ToList();
                Check(!b.Enemies[0].Alive && b.Target == -1 && after.Count > 0, $"designated dies {seed}");
                Check(after.Select(x => x.Enemy).Distinct().Count() == 1, $"one target after death {seed}");
            }
        }

        private static void FeverRedraw()
        {
            int changed = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                TurnBattle b = Create(seed, code: 2, count: 6, fever: 150);
                Dummies(b, 10000, 10000, 10000);
                int[] target = new int[2];
                for (int swap = 0; swap < 2; swap++)
                {
                    // 공격은 FEVER가 끝날 때 나가므로 교환 하나마다 발동하고 끝낸다.
                    b.Fever = 150;
                    Check(b.StartFever(), "fever");
                    Move(b);
                    Check(b.Tick(10), "fever end");
                    List<TurnEvent> aimed = Aimed(b);
                    Check(aimed.Count > 0 && Switches(aimed, $"seed {seed}") == 0, $"one target per swap {seed}/{swap}");
                    target[swap] = aimed[0].Enemy;
                }
                changed += target[0] != target[1] ? 1 : 0;
            }
            Check(changed >= 80, "drawn again each swap " + changed);
        }

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                throw new InvalidOperationException(name);
            }
        }

        private static TurnBattle Create(int seed = 1, int difficulty = 1, TurnFight fight = TurnFight.Normal,
            int code = 2, int count = 1, int fever = 0, bool first = false)
        {
            TurnWeapon[] weapons = Enumerable.Range(0, count)
                .Select(_ => new TurnWeapon(code, Element.Fire)).ToArray();
            return TurnBattle.Create(seed, difficulty, 1, fight, 100, 100, weapons, new[] { 0, 1, 2, 3, 4 }, fever, first);
        }

        private static void Move(TurnBattle b)
        {
            Check(b.Swap(b.HintA, b.HintB), "hint");
        }

        private static void BoardSizes()
        {
            for (int level = 0; level < 4; level++)
            {
                for (int seed = 1; seed <= 30; seed++)
                {
                    TurnBattle b = Create(seed, level);
                    Check(b.Size == 8 - level && b.HintSeconds == new[] { 3, 5, 10, 0 }[level] && b.IsValid(), "board");
                    string before = JsonSerializer.Serialize(b, Fields);
                    int pair = Enumerable.Range(0, b.Board.Length - 1)
                        .FirstOrDefault(x => x % b.Size + 1 < b.Size && b.Board[x] == b.Board[x + 1]);
                    if (b.Board[pair] == b.Board[pair + 1])
                    {
                        Check(!b.Swap(pair, pair + 1) && b.Events.Single().Kind == TurnEventKind.Invalid, "invalid");
                    }
                    Check(!b.Swap(0, b.Size - 1) && !b.Tick(600f) && !b.Shuffle(), "no input");
                    Check(before == JsonSerializer.Serialize(b, Fields), "no cost");
                    b.Shuffles = 1;
                    Element[] original = b.Board.OrderBy(x => x).ToArray();
                    Check(b.Shuffle() && b.IsValid() && original.SequenceEqual(b.Board.OrderBy(x => x)), "shuffle");
                    Move(b);
                    Check(b.Moves == 2 && b.IsValid(), "direct");
                }
            }
        }

        private static void ShapeRules()
        {
            Element[] cells = new Element[25];
            TurnBoard puzzle = new TurnBoard(cells, new bool[25], 5);
            // 없어지는 칸은 고른 모양 하나뿐이다. 모양에 들지 못한 칸은 removed에서 뺀다.
            void Shape(RuneShape shape, int removed, params int[] matching)
            {
                for (int i = 0; i < cells.Length; i++)
                {
                    cells[i] = (Element)(1 + (i % 5 + i / 5) % 4);
                }
                foreach (int i in matching)
                {
                    cells[i] = Element.Wind;
                }
                Check(puzzle.Scan() && puzzle.Shapes.Single() == shape &&
                    puzzle.Removed.Count == removed, "shape " + shape);
            }
            Shape(RuneShape.Three, 3, 0, 1, 2);
            Shape(RuneShape.Four, 4, 0, 1, 2, 3);
            Shape(RuneShape.Square, 4, 0, 1, 2, 3, 5, 6);
            Shape(RuneShape.Long, 5, 0, 1, 2, 3, 4, 5, 6);
            Shape(RuneShape.Elbow, 7, 0, 1, 2, 3, 4, 5, 10);
            Shape(RuneShape.Tee, 7, 0, 1, 2, 3, 4, 7, 12);
            cells[20] = cells[21] = cells[22] = Element.Wind;
            Check(puzzle.Scan() && puzzle.Shapes.Count == 2 && puzzle.Removed.Count == 10, "separate");
        }

        private static void Tutorial()
        {
            TurnBattle b = Create(555, 0, first: true);
            Check(!b.EndTurn() && !b.Swap(b.HintA, b.HintB) && b.Select(0), "tutorial target");
            int forecast = b.ExpectedDamage;
            Move(b);
            Check(b.ExpectedDamage < forecast && b.TutorialStep == 2 && !b.EndTurn(), "guided water");
            Move(b);
            Check(b.TutorialStep == 3 && b.Weapons[0].Ammo == b.Weapons[0].Capacity - 1, "guided wind");
            Move(b);
            Check(b.Turn == 2 && !b.Finished, "first enemy");

            // 안내를 건너뛰면 어느 단계에서든 보통 전투가 된다.
            for (int step = 0; step <= 3; step++)
            {
                TurnBattle skipped = Create(555, 0, first: true);
                if (step > 0)
                {
                    skipped.Select(0);
                }
                for (int move = 1; move < step; move++)
                {
                    Move(skipped);
                }
                Check(skipped.TutorialStep == step && skipped.SkipTutorial(), "skip at " + step);
                Check(skipped.TutorialStep == -1 && skipped.CanEnd && skipped.IsValid() && !skipped.SkipTutorial(),
                    "skipped state " + step);
                Move(skipped);
                Check(skipped.IsValid(), "battle goes on after skip " + step);
            }

            // 시작 속성이 달라도 첫 전투의 판·적·안내 흐름은 같다.
            string expected = null;
            for (int i = 0; i < 5; i++)
            {
                TurnWeapon[] weapons = { new TurnWeapon(2, (Element)i) };
                TurnBattle first = TurnBattle.Create(555, 0, 1, TurnFight.Normal, 100, 100, weapons,
                    new[] { -1, -1, -1 }, 0, true);
                Check(first.Select(0), "starter target");
                for (int move = 0; move < 3; move++)
                {
                    Move(first);
                }
                first.Weapons[0].Element = Element.Fire;
                string state = JsonSerializer.Serialize(first, Fields);
                Check(expected == null || expected == state, "starter element " + i);
                expected = state;
            }
        }

        private static void EnemyOrder()
        {
            TurnBattle b = Create();
            foreach (TurnEnemy e in b.Enemies)
            {
                e.BaseSpeed = 5;
                e.Ready = 1;
                e.Action = TurnAction.Attack;
                e.Amount = 10;
            }
            b.Enemies[2].Action = TurnAction.Boost;
            b.Enemies[2].Amount = 5;
            b.Armor = 10;
            Check(b.Order(2) == 1 && b.ExpectedDamage == 20 && b.ExpectedDamage == 20 && b.Armor == 10, "preview");
            Element[] board = (Element[])b.Board.Clone();
            b.EndTurn();
            Check(b.Hp == 80 && board.SequenceEqual(b.Board), "forecast = actual");
            b = Create();
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Ready = 3;
                e.Hp = e.MaxHp = 1000;
                e.Thorns = 0;
            }
            Move(b);
            Move(b);
            Check(b.Enemies[0].Ready == 3, "not per move");
            Move(b);
            Check(b.Enemies[0].Ready == 2 && b.Turn == 2 && b.ExpectedDamage == 0, "prep3");
            b.EndTurn();
            Check(b.Enemies[0].Ready == 1, "prep2");
            b.EndTurn();
            Check(b.Enemies[0].Completed == 1, "prep1");
        }

        private static void Weapons()
        {
            TurnBattle b = Create(158, code: 2, count: 6);
            b.Select(0);
            b.Enemies[0].Hp = b.Enemies[0].MaxHp = 10000;
            Move(b);
            Check(b.Events.Count(e => e.Kind == TurnEventKind.Match) >= 4, "cascade");
            Check(b.Events.Count(e => e.Kind == TurnEventKind.Basic) == 6, "six");
            Check(b.Fever == b.Events.Where(e => e.Kind == TurnEventKind.Match).Sum(e => e.Cells.Length), "charge");
            b = Create(5);
            b.Weapons[0].Ammo = 0;
            Move(b);
            Check(b.Weapons[0].Ammo == 1 && b.Events.Any(x => x.Kind == TurnEventKind.Basic), "reload before shoot");

            b = Create(1, code: 1, fever: 150);
            b.Select(0);
            b.Enemies[0].Hp = 1;
            b.StartFever();
            Move(b);
            Check(b.Weapons[0].Ammo == b.Weapons[0].Capacity && b.Enemies[0].Hp == 1, "held in fever");
            b.Tick(10);
            Check(b.Weapons[0].Ammo == b.Weapons[0].Capacity - 2, "3 -> 2");
            Check(b.Target == -1 && b.Events.Count(e => e.Kind == TurnEventKind.Hit && e.Enemy == 0) == 1, "retarget");

            b = Create(1, code: 14, count: 2);
            foreach (TurnWeapon w in b.Weapons)
            {
                w.Ammo = 0;
                w.Charge = 5;
            }
            b.Weapons[1].Element = Element.Wind;
            ForceFour(b);
            Check(b.Weapons[0].Charge == 1 && b.Weapons[1].Charge == 0, "skill carry");
            Check(b.Events.Count(x => x.Kind == TurnEventKind.Skill) == 2 &&
                !b.Events.Any(x => x.Kind == TurnEventKind.Basic), "free skill");
        }

        // 화면에 적는 무기 설명이 실제 전투 결과와 같아야 한다.
        private static void WeaponInfo()
        {
            for (int code = 0; code < 36; code++)
            {
                for (int e = 0; e < 5; e++)
                {
                    var w = new TurnWeapon(code, (Element)e);
                    Check(w.AttackInfo.Contains($"위력 {w.Power}"), "attack info");
                    Check(w.Tier == 1 ? w.SkillInfo.StartsWith("스킬 없음") : w.SkillInfo.Contains($"{w.Required}점 발동"), "skill info");
                }
            }
            Check(new TurnWeapon(18, Element.Fire).SkillInfo.EndsWith("보호막 10"), "guard info");

            // 직선 4로 스킬이 나가는 2·3티어 권총. 기절은 저항이 없는 적에게 항상 걸린다.
            foreach (int code in new[] { 14, 26 })
            {
                TurnBattle b = Create(1, code: code);
                b.Weapons[0].Charge = 5;
                b.Weapons[0].Ammo = 0;
                b.Weapons[0].Element = Element.Water;
                b.Select(0);
                b.Enemies[0].Hp = b.Enemies[0].MaxHp = 10000;
                ForceFour(b);
                TurnWeapon w = b.Weapons[0];
                TurnEvent hit = b.Events.First(x => x.Kind == TurnEventKind.Hit && x.Slot == 0);
                Check(hit.Value == w.Power * w.Tier && w.SkillInfo.Contains($"피해 {w.Tier}배"), "skill damage info");
                TurnEvent status = b.Events.First(x => x.Kind == TurnEventKind.Status);
                Check(status.Text.StartsWith($"빙결 {w.Tier - 1}턴") && w.SkillInfo.EndsWith($"빙결 {w.Tier - 1}턴"), "ailment info");
            }
        }

        private static void ForceFour(TurnBattle b)
        {
            for (int i = 0; i < b.Board.Length; i++)
            {
                b.Board[i] = (Element)((i % b.Size + i / b.Size) % 3);
            }
            b.Board[0] = b.Board[1] = b.Board[3] = b.Board[2 + b.Size] = Element.Fire;
            Check(b.Swap(2, 2 + b.Size), "four");
        }

        private static void Survival()
        {
            TurnBattle b = Create(1, code: 1);
            b.Select(0);
            b.Hp = 1;
            b.Enemies[0].Thorns = 10;
            b.Bonuses.ConsumableRevives = 1;
            b.Bonuses.PermanentRevives = 1;
            Move(b);
            Check(!b.Lost && b.Hp == 1 && b.Bonuses.ConsumableRevives == 0 && b.Bonuses.PermanentRevives == 1 &&
                b.Events.Count(e => e.Kind == TurnEventKind.Revive) == 1, "protection");
            foreach (int saves in new[] { 0, 1 })
            {
                b = Create(1, fight: TurnFight.Elite);
                b.Hp = b.Enemies[0].Hp = 1;
                b.Enemies[0].Explosion = 100;
                b.Bonuses.ConsumableRevives = saves;
                Move(b);
                Check(b.Lost == (saves == 0) && b.Won == (saves > 0), "simultaneous");
            }
        }

        private static void FeverAndPotions()
        {
            TurnBattle b = Create(fever: 149);
            b.Moves = 1;
            Move(b);
            Check(b.FeverPrompt && b.Turn == 1 && !b.Swap(b.HintA, b.HintB), "last prompt");
            b.EndTurn();
            b.Moves = 1;
            Move(b);
            Check(!b.FeverPrompt && b.Turn == 3 && b.Fever == 150, "store");
            b = Create(fever: 150);
            b.Moves = 2;
            b.Sealed[0] = true;
            b.Potions[4] = 3;
            Check(b.UsePotion(3) && !b.UsePotion(4), "boost once");
            Check(b.StartFever() && !b.Sealed[0] && b.AttackBoost && !b.UsePotion(0), "cleanse");
            Check(!b.Tick(4) && b.FeverSeconds == 1 && b.Fever == 0 && !b.EndTurn(), "timer");
            Move(b);
            Check(b.Tick(6) && b.Moves == 2 && b.Turn == 1 && b.Fever == 0 && b.AttackBoost, "return");
            b.Hp = 90;
            b.Weapons[0].Ammo = 0;
            Check(b.UsePotion(0) && b.Hp == 100 && b.UsePotion(1) && b.Weapons[0].Ammo == 3, "potions");
            b = Create(fever: 149);
            b.Moves = 1;
            Move(b);
            Check(b.StartFever() && b.Tick(10) && b.Turn == 2 && b.Moves == 3, "zero return");
            b = Create(fever: 150);
            b.Moves = 2;
            b.MovePenalty = 1;
            Check(b.StartFever() && b.Moves == 3 && b.MovePenalty == 0, "fever restores moves");
            Check(b.Tick(10) && b.Moves == 3 && b.Turn == 1, "restored moves after fever");
            b = Create(fever: 150);
            b.Moves = 2;
            b.Bonuses.FeverExtra = 3;
            Check(b.StartFever() && b.FeverSeconds == 8 && b.IsValid() && !b.Tick(7), "long fever");
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Hp = 1;
            }
            b.Weapons = new[] { new TurnWeapon(8, Element.Fire) };
            Move(b);
            Check(!b.Won && b.InFever, "no kill in fever");
            Check(b.Tick(2) && b.Won && b.Fever == 0, "kill at fever end");
            RuneRelics();
            ApprovedFights();
            UselessPotions();
            SealedCells();
            FeverBatch();
        }

        // FEVER 중에는 쌓기만 하고 끝날 때 한 번만 처리한다. 저장·복원해도 같고 두 번 적용하지 않는다.
        private static void FeverBatch()
        {
            int shots = 0;
            for (int seed = 1; seed <= 40; seed++)
            {
                TurnBattle b = Create(seed, code: 2, count: 2, fever: 150);
                Dummies(b, 10000, 10000, 10000);
                b.Weapons[0].Ammo = 0;
                Check(b.StartFever(), "fever");
                for (int n = 0; n < 3; n++)
                {
                    Move(b);
                    Check(b.IsValid() && b.Enemies.All(e => e.Hp == 10000) && b.Armor == 0 && b.Earth == 0 &&
                        b.Weapons[0].Ammo == 0 && !b.Events.Any(x => x.Kind == TurnEventKind.Rune ||
                        x.Kind == TurnEventKind.Basic || x.Kind == TurnEventKind.Hit), $"held {seed}/{n}");
                }
                Check(b.HeldAttacks == 3 && Enumerable.Range(0, 5).Sum(x => b.HeldRunes((Element)x)) >= 9, "held count");

                TurnBattle copy = JsonSerializer.Deserialize<TurnBattle>(JsonSerializer.Serialize(b, Fields), Fields);
                Check(copy.IsValid() && copy.Pending.Count == b.Pending.Count, "held restore");
                int wind = b.HeldRunes(Element.Wind);
                Check(b.Tick(10) && copy.Tick(10) &&
                    JsonSerializer.Serialize(b, Fields) == JsonSerializer.Serialize(copy, Fields), "release replay");
                Check(b.IsValid() && b.Pending.Count == 0 && !b.InFever &&
                    b.Events.Count(x => x.Kind == TurnEventKind.Release) == 1, "released");
                Check(wind > 0 || !b.Events.Any(x => x.Kind == TurnEventKind.Basic && x.Slot == 0), "empty gun");
                shots += b.Events.Count(x => x.Kind == TurnEventKind.Basic);
                string after = JsonSerializer.Serialize(b, Fields);
                Check(!b.Tick(10) && JsonSerializer.Serialize(b, Fields) == after, "released once");
            }
            Check(shots > 0, "release shots");

            TurnBattle broken = Create(fever: 150);
            broken.Pending.Add(new FeverStep { Runes = new int[5], Shapes = new int[0], Elements = new int[0] });
            Check(!broken.IsValid(), "held outside fever");
        }

        // 유물은 룬 효과에만 붙고 FEVER 충전은 깨진 수 그대로다.
        private static void RuneRelics()
        {
            int chains = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                TurnBattle plain = TurnBattle.Create(seed, 0, 1, TurnFight.Boss, 100, 100,
                    new[] { new TurnWeapon(2, Element.Fire) }, new[] { -1, -1, -1 }, 0);
                TurnBattle boosted = TurnBattle.Create(seed, 0, 1, TurnFight.Boss, 100, 100,
                    new[] { new TurnWeapon(2, Element.Fire) }, new[] { -1, -1, -1 }, 0, false,
                    new TurnBonuses { WaterBonus = 1, FireBonus = 4, LightningBonus = 2, ChainDouble = true });
                Move(plain);
                Move(boosted);
                Check(plain.Fever == boosted.Fever, "rune relic fever");
                int depth = 0;
                var before = plain.Events.FindAll(x => x.Kind == TurnEventKind.Rune || x.Kind == TurnEventKind.Match);
                var after = boosted.Events.FindAll(x => x.Kind == TurnEventKind.Rune || x.Kind == TurnEventKind.Match);
                Check(before.Count == after.Count, "rune relic events");
                for (int i = 0; i < before.Count; i++)
                {
                    if (before[i].Kind == TurnEventKind.Match)
                    {
                        depth = before[i].Value;
                        chains += depth > 0 ? 1 : 0;
                        continue;
                    }
                    int scale = depth > 0 ? 2 : 1;
                    int value = before[i].Value;
                    switch (before[i].Element)
                    {
                        case Element.Water: value = value / 2 * 3 * scale; break;
                        case Element.Fire: value = value / 4 * 8 * scale; break;
                        case Element.Lightning: value = value / 2 * 4 * scale; break;
                        case Element.Wind: value *= scale; break;
                        default: continue;
                    }
                    Check(after[i].Value == value, $"rune relic {before[i].Element} depth {depth}");
                }
            }
            Check(chains > 0, "rune relic chains");
        }

        // 효과가 없는 포션은 거절하고 포션과 상태를 그대로 둔다.
        private static void UselessPotions()
        {
            TurnBattle b = Create();
            b.Potions = new[] { 0, 1, 2, 3, 4 };
            for (int i = 0; i < 3; i++)
            {
                int id = b.PotionId;
                Check(!b.UsePotion(i) && b.Potions[i] == i && b.PotionId == id && b.PotionBlock(i) != null, $"useless potion {i}");
            }
            Check(b.CanUsePotion(3) && b.UsePotion(4) && b.Armor == 20, "guard potion always");
            b.Hp--;
            Check(b.UsePotion(0) && b.Hp == b.MaxHp, "heal one");
            b.Weapons[0].Ammo--;
            Check(b.UsePotion(1) && b.Weapons[0].Ammo == b.Weapons[0].Capacity, "reload one");
            b.SealTurns = 1;
            Check(!b.CanUsePotion(2) && b.PlayerStatus == "", "broken seal is over");
            b.Sealed[0] = true;
            Check(b.PlayerStatus != "" && b.UsePotion(2) && !b.Sealed[0], "cleanse seal");
            b.Potions[2] = 2;
            b.MovePenalty = 1;
            Check(b.UsePotion(2) && b.MovePenalty == 0, "cleanse moves");
            b.Weapons = new[] { new TurnWeapon(8, Element.Fire) };
            b.Potions[1] = 1;
            Check(b.Weapons[0].Capacity == 0 && !b.CanUsePotion(1), "melee has no ammo");
        }

        private static void SealedCells()
        {
            TurnBattle b = Create();
            int a = b.HintA;
            int c = b.HintB;
            foreach (int cell in new[] { a, c })
            {
                b.Sealed[cell] = true;
                string board = string.Join(",", b.Board);
                int moves = b.Moves;
                Check(!b.Swap(a, c) && b.Events.Count == 0 && b.Moves == moves && string.Join(",", b.Board) == board, "sealed swap");
                b.Sealed[cell] = false;
            }
            Check(b.Swap(a, c), "unsealed swap");
        }

        // 2026-12-24 승인한 시험값: 보스 배수 6·8·8, 정예 반격 1.
        private static void ApprovedFights()
        {
            int[] hp = { 756, 1648, 2288 };
            for (int i = 0; i < 3; i++)
            {
                TurnBattle b = TurnBattle.Create(5, 0, (i + 1) * 10, TurnFight.Boss, 100, 100,
                    new[] { new TurnWeapon(2, Element.Fire) }, new[] { -1, -1, -1 }, 0);
                Check(b.Enemies[0].MaxHp == hp[i] && b.Enemies[0].Counter == 0, "boss hp");
            }
            Check(Create(fight: TurnFight.Elite).Enemies[0].Counter == 1, "elite counter");
            GentleMaximum();
        }

        // 2026-12-24 승인: 최고 난이도 1~10층만 정예 2.5배·특수 2웨이브, 그중 1~3층 일반전은 적 2명이다.
        private static void GentleMaximum()
        {
            TurnBattle At(int seed, int level, int floor, TurnFight kind) => TurnBattle.Create(seed, level, floor, kind,
                100, 100, new[] { new TurnWeapon(2, Element.Fire) }, new[] { -1, -1, -1 }, 0);
            Check(At(5, 3, 10, TurnFight.Elite).Enemies[0].MaxHp == 156 * 5 / 2, "gentle elite");
            Check(At(5, 3, 11, TurnFight.Elite).Enemies[0].MaxHp == 164 * 3 &&
                At(5, 2, 10, TurnFight.Elite).Enemies[0].MaxHp == 146 * 3, "other elites");
            var seeds = Enumerable.Range(1, 60).ToArray();
            Check(seeds.All(s => At(s, 3, 3, TurnFight.Normal).Enemies.Length == 2), "gentle pair");
            Check(seeds.Any(s => At(s, 3, 4, TurnFight.Normal).Enemies.Length == 3) &&
                seeds.Any(s => At(s, 2, 1, TurnFight.Normal).Enemies.Length == 3), "other counts");
            Check(seeds.All(s => At(s, 3, 10, TurnFight.Special).Waves == 2 && At(s, 3, 10, TurnFight.Special).IsValid()), "gentle waves");
            Check(seeds.Any(s => At(s, 3, 11, TurnFight.Special).Waves == 3) &&
                seeds.Any(s => At(s, 2, 10, TurnFight.Special).Waves == 3), "other waves");
        }

        private static void WavesAndBoss()
        {
            TurnBattle b = Create(fight: TurnFight.Special, fever: 150);
            b.Bonuses.FeverKeep = 45;
            b.StartFever();
            b.Tick(4);
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Hp = 1;
            }
            b.Weapons = new[] { new TurnWeapon(8, Element.Fire) };
            Move(b);
            Check(b.Wave == 1 && b.InFever, "wave waits for fever end");
            Check(b.Tick(2) && b.Wave == 2 && !b.Won && b.Moves == 3 && b.Fever == 45 && !b.InFever, "wave");
            b = Create(fight: TurnFight.Special);
            b.Bonuses.ExtraMoves = 2;
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Hp = 1;
            }
            b.Weapons = new[] { new TurnWeapon(8, Element.Fire) };
            Move(b);
            Check(b.Wave == 2 && b.Moves == 5, "wave extra moves");
            b = Create(fight: TurnFight.Boss);
            ForceFour(b);
            Check(b.Enemies[0].Cancelled, "boss cancel");
            // 대응 모양이 없는 판의 직선 3은 강타를 취소하거나 약화하지 않는다.
            TurnBattle small = Create(difficulty: 3, fight: TurnFight.Boss);
            Element[] plain =
            {
                Element.Wind, Element.Wind, Element.Water, Element.Lightning, Element.Earth,
                Element.Water, Element.Earth, Element.Wind, Element.Fire, Element.Lightning,
                Element.Earth, Element.Fire, Element.Lightning, Element.Water, Element.Fire,
                Element.Fire, Element.Lightning, Element.Water, Element.Earth, Element.Lightning,
                Element.Lightning, Element.Water, Element.Earth, Element.Fire, Element.Wind
            };
            plain.CopyTo(small.Board, 0);
            Check(small.Enemies[0].Action == TurnAction.Heavy && small.Swap(2, 7), "plain three");
            Check(!small.Enemies[0].Cancelled && !small.Enemies[0].Weakened &&
                !small.BossHint.Contains("아무"), "no alternate response");
            b.EndTurn();
            b.EndTurn();
            Check(b.Hp == 100 && b.Enemies[0].Action == TurnAction.Summon, "skip");
            b.EndTurn();
            Check(b.Enemies.Length == 3 && b.Enemies[1].Completed == 0, "summon");
            b.Enemies[0].Hp = b.Enemies[0].MaxHp / 2;
            b.Select(0);
            Move(b);
            Check(b.Enemies[0].Phase >= 2 && b.Events.Any(x => x.Kind == TurnEventKind.Phase), "phase");
            b.Enemies[0].Hp = 1;
            Move(b);
            Check(b.Won && !b.Events.Any(x => x.Kind == TurnEventKind.Blast), "owner");
        }

        private static void Effects()
        {
            TurnBattle b = Create();
            TurnEnemy e = b.Enemies[0];
            for (int i = 0; i < 2; i++)
            {
                e.Apply(TurnAilment.Burn, 2, 2, 0);
                e.Apply(TurnAilment.Poison, 3, 2, 0);
                e.Apply(TurnAilment.Bleed, 4, 2, 0);
            }
            e.Apply(TurnAilment.Stun, 1, 1, 0);
            Check(e.Disabled && e.Cancelled && e.Effects.Count == 5, "stacks");
            b.EndTurn();
            Check(!e.Disabled && !e.Cancelled && e.MaxHp - e.Hp == 14 &&
                e.Effects.Single(x => x.Type == TurnAilment.Bleed).Turns == 3, "ticks");
        }

        private static void Replay()
        {
            for (int seed = 1; seed <= 36; seed++)
            {
                TurnBattle b = Create(seed, seed % 4, (TurnFight)(seed % 4), seed - 1, 2, 150);
                for (int n = 0; n < 20 && !b.Finished; n++)
                {
                    if (b.CanFever)
                    {
                        b.StartFever();
                        b.Tick(3.25f);
                    }
                    string state = JsonSerializer.Serialize(b, Fields);
                    TurnBattle copy = JsonSerializer.Deserialize<TurnBattle>(state, Fields);
                    Check(copy.IsValid() && copy.Events.Count == 0, "restore");
                    Move(b);
                    Move(copy);
                    Check(JsonSerializer.Serialize(b, Fields) == JsonSerializer.Serialize(copy, Fields), "replay");
                    if (b.InFever)
                    {
                        b.Tick(4);
                    }
                }
            }
        }

        private static void RestorationBoundaries()
        {
            TurnBattle b = Create();
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Action = TurnAction.Attack;
                e.Ready = 1;
                e.Amount = 101;
            }
            b.EndTurn();
            Check(b.Lost && b.IsValid() && b.Events.Count(x => x.Kind == TurnEventKind.EnemyAction) == 1,
                "lethal first action");
            b = Create(fight: TurnFight.Boss);
            b.Enemies[0].SummonPeriod = 0;
            Check(!b.IsValid(), "invalid summon");
            b = Create();
            b.HintB = b.HintA;
            Check(!b.IsValid(), "invalid hint");
            b = Create();
            b.FeverSeconds = float.NaN;
            Check(!b.IsValid(), "invalid clock");

            // 긴 전투와 패배·승리 경계에서 손상된 준비 턴이나 소비 기록이 생기지 않아야 한다.
            for (int seed = 1; seed <= 500; seed++)
            {
                b = Create(seed, seed / 5 % 4, (TurnFight)(seed % 4), seed % 36);
                for (int move = 0; move < 100 && !b.Finished; move++)
                {
                    if (b.FeverPrompt)
                    {
                        b.EndTurn();
                    }
                    else
                    {
                        Move(b);
                    }
                    Check(b.IsValid(), $"state {seed}/{move}");
                }
            }
        }

        // (x+y)%4 배경에는 매치와 번개(4)가 없다. Swap(2,3)이 번개 L 5칸을 만든다.
        private static void LethalBoard(TurnBattle b)
        {
            for (int i = 0; i < b.Board.Length; i++)
            {
                b.Board[i] = (Element)((i % b.Size + i / b.Size) % 4);
                b.Sealed[i] = false;
            }
            foreach (int i in new[] { 0, 1, 3, 2 + b.Size, 2 + 2 * b.Size })
            {
                b.Board[i] = Element.Lightning;
            }
            b.HintA = 2;
            b.HintB = 3;
            b.Armor = 0;
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Shield = 0;
                e.Reflection = 0;
                e.Thorns = 0;
                e.Counter = 0;
                e.Explosion = 200;
                e.Hp = 1;
            }
        }

        // 윗줄에 교환 한 번으로 ㄱ자 5칸이 되는 판을 놓는다. 배경에는 element와 매치가 없다.
        private static void PlantElbow(TurnBattle b, Element element, int left)
        {
            for (int i = 0; i < b.Board.Length; i++)
            {
                b.Board[i] = (Element)(((int)element + 1 + (i % b.Size + i / b.Size) % 4) % 5);
                b.Sealed[i] = false;
            }
            foreach (int i in new[] { 0, 1, 3, 2 + b.Size, 2 + 2 * b.Size })
            {
                b.Board[left + i] = element;
            }
            b.HintA = left + 2;
            b.HintB = left + 3;
        }

        private static void DefeatCharge()
        {
            TurnBattle b = TurnBattle.Create(1, 3, 1, TurnFight.Normal, 100, 100,
                new[] { new TurnWeapon(19, Element.Lightning, 2) }, new[] { -1, -1, -1 }, 0, false,
                new TurnBonuses { SkillKeep = 3 });
            LethalBoard(b);
            Check(b.IsValid() && b.Swap(2, 3) && b.Lost, "lethal swap");
            Check(b.Weapons[0].Charge == 2 && b.IsValid(), "defeat charge");
            b.Weapons[0].Charge = 3;
            Check(b.IsValid(), "old defeat record");
            b.Weapons[0].Charge = 4;
            Check(!b.IsValid(), "over charge");
        }

        // 고정 시드의 무작위 입력. 수락한 행동마다 저장 검증을 통과해야 하며 사망 경로가 빠지면 실패한다.
        private static void RandomBattles()
        {
            int[] codes = { 2, 8, 14, 12, 13, 18, 19, 21, 23, 30, 31, 33, 35 };
            int swapDeaths = 0;
            int feverDeaths = 0;
            int turnDeaths = 0;
            int turnBlasts = 0;
            int counters = 0;
            int thorns = 0;
            int blasts = 0;
            int attacks = 0;
            int[] elbows = { 19, 21, 31, 33 };
            int leftovers = 0;
            for (int seed = 1; seed <= 4000; seed++)
            {
                Random random = new Random(seed);
                // 요구량 3 이하 무기, SkillKeep 3, 낮은 체력을 모아 처리 도중 사망을 자주 만든다.
                bool focus = seed % 4 == 0;
                TurnWeapon[] weapons = new TurnWeapon[1 + random.Next(4)];
                for (int i = 0; i < weapons.Length; i++)
                {
                    int[] pool = focus && i == 0 ? elbows : codes;
                    weapons[i] = new TurnWeapon(pool[random.Next(pool.Length)], (Element)random.Next(5));
                    weapons[i].Charge = random.Next(Math.Max(1, weapons[i].Required));
                }
                TurnBonuses bonuses = new TurnBonuses
                {
                    SkillKeep = focus ? 3 : random.Next(4),
                    ConsumableRevives = random.Next(8) == 0 ? 1 : 0,
                    PermanentRevives = random.Next(8) == 0 ? 1 : 0,
                    Shuffles = 1,
                    KeepArmor = random.Next(4) == 0,
                    FeverKeep = random.Next(4) == 0 ? 45 : 0,
                    FeverExtra = seed % 3 == 0 ? 5 : 0,
                    ChainDouble = seed % 5 == 0
                };
                TurnBattle b = TurnBattle.Create(seed, seed % 4, 1 + random.Next(30), (TurnFight)random.Next(4),
                    1 + random.Next(focus ? 20 : 40), 100, weapons, new[] { 0, 1, 2, 3, 4 },
                    random.Next(2) == 0 ? 150 : random.Next(150), false, bonuses);
                // 사망 경로가 고루 나오도록 일부 적에게 반격·가시·자폭을 더한다.
                foreach (TurnEnemy e in b.Enemies)
                {
                    switch (random.Next(focus ? 3 : 6))
                    {
                        case 0: e.Counter = 10 + random.Next(40); break;
                        case 1: e.Thorns = 10 + random.Next(40); break;
                        case 2:
                            e.Explosion = 10 + random.Next(40);
                            // 번개·화염 룬만으로도 처치되어 스킬 발사 전에 자폭한다.
                            e.Hp = focus ? 1 : e.Hp;
                            break;
                    }
                }
                // 지속 피해 처치와 자폭이 적 차례의 끝에 이어지는 구성이다.
                if (seed % 8 == 1)
                {
                    b.Enemies[0].Explosion = 500;
                    b.Enemies[0].Effects.Add(new TurnEffect { Type = TurnAilment.Burn, Amount = 100000, Turns = 2 });
                }
                Check(b.IsValid(), $"random start {seed}");
                for (int step = 0; step < 200 && !b.Finished; step++)
                {
                    bool fever = b.InFever;
                    bool swap = false;
                    bool accepted;
                    int pick = random.Next(12);
                    if (b.FeverPrompt)
                    {
                        accepted = pick < 8 ? b.StartFever() : b.EndTurn();
                    }
                    else if (fever && pick < 2)
                    {
                        // 만료 전의 Tick은 false지만 남은 시간이 바뀐다.
                        b.Tick(3.25f);
                        accepted = true;
                    }
                    else if (pick == 2)
                    {
                        accepted = b.EndTurn();
                    }
                    else if (pick == 3)
                    {
                        accepted = b.UsePotion(random.Next(5));
                    }
                    else if (pick == 4)
                    {
                        accepted = b.Shuffle();
                    }
                    else if (pick == 5 && b.CanFever)
                    {
                        accepted = b.StartFever();
                    }
                    else
                    {
                        swap = true;
                        // ㄱ자 매치는 무작위 판에 드물어 직접 놓는다.
                        if (focus && random.Next(2) == 0)
                        {
                            PlantElbow(b, b.Weapons[0].Element, random.Next(b.Size - 3));
                        }
                        accepted = b.Swap(b.HintA, b.HintB);
                    }
                    if (!accepted)
                    {
                        continue;
                    }
                    Check(b.IsValid(), $"random state {seed}/{step}");
                    if (!b.Lost)
                    {
                        continue;
                    }
                    int lose = b.Events.FindIndex(x => x.Kind == TurnEventKind.Lose);
                    TurnEventKind cause = b.Events.Take(lose).Last(x => x.Kind == TurnEventKind.Counter ||
                        x.Kind == TurnEventKind.Thorns || x.Kind == TurnEventKind.Blast ||
                        x.Kind == TurnEventKind.Damage || x.Kind == TurnEventKind.Fixed).Kind;
                    counters += cause == TurnEventKind.Counter ? 1 : 0;
                    thorns += cause == TurnEventKind.Thorns ? 1 : 0;
                    blasts += cause == TurnEventKind.Blast ? 1 : 0;
                    attacks += cause == TurnEventKind.Damage || cause == TurnEventKind.Fixed ? 1 : 0;
                    // 적 차례는 직접 끝내거나 마지막 교환·FEVER 만료 뒤에 이어진다.
                    bool ongoing = b.Events.Any(x => x.Kind == TurnEventKind.Hit && x.Text == "지속 피해");
                    bool enemyTurn = ongoing || b.Events.Any(x => x.Kind == TurnEventKind.EnemyAction) ||
                        (!swap && !fever);
                    if (enemyTurn)
                    {
                        turnDeaths++;
                        turnBlasts += ongoing && cause == TurnEventKind.Blast ? 1 : 0;
                    }
                    else if (fever)
                    {
                        feverDeaths++;
                    }
                    else
                    {
                        swapDeaths++;
                    }
                    // Lose 직전의 충전은 상한을 적용하기 전 값이다.
                    int[] charge = b.Events[lose - 1].Charge;
                    leftovers += b.Weapons.Where((w, i) => w.Required > 0 && charge[i] >= w.Required &&
                        b.Bonuses.SkillKeep >= w.Required).Any() ? 1 : 0;
                }
            }
            string counts = $"swap={swapDeaths} fever={feverDeaths} turn={turnDeaths} turnBlast={turnBlasts} " +
                $"counter={counters} thorns={thorns} blast={blasts} attack={attacks} leftover={leftovers}";
            Console.WriteLine("random defeats  " + counts);
            Check(swapDeaths > 0 && feverDeaths > 0 && turnDeaths > 0 && counters > 0 && thorns > 0 && blasts > 0 &&
                attacks > 0 && leftovers > 0 && turnBlasts > 0, "random coverage " + counts);
        }
    }
}
