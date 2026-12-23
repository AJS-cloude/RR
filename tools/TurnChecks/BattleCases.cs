using System;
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
            Survival();
            FeverAndPotions();
            WavesAndBoss();
            Effects();
            RestorationBoundaries();
            Replay();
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
            void Shape(RuneShape shape, params int[] matching)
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
                    puzzle.Removed.Count == matching.Length, "shape " + shape);
            }
            Shape(RuneShape.Three, 0, 1, 2);
            Shape(RuneShape.Four, 0, 1, 2, 3);
            Shape(RuneShape.Square, 0, 1, 2, 3, 5, 6);
            Shape(RuneShape.Long, 0, 1, 2, 3, 4, 5, 6);
            Shape(RuneShape.Elbow, 0, 1, 2, 3, 4, 5, 10);
            Shape(RuneShape.Tee, 0, 1, 2, 3, 4, 7, 12);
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
            Check(!b.Tick(4) && b.FeverSeconds == 6 && b.Fever == 0 && !b.EndTurn(), "timer");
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
            Check(b.Wave == 2 && !b.Won && b.Moves == 3 && b.Fever == 90 && !b.InFever, "wave");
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
    }
}
