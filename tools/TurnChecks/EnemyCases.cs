using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using Subcom.Realtime;

namespace Subcom.Turns
{
    // 새 적 4종과 20·30층 보스 차이(RR-PLAN-ENEMY-1228의 EN-01~07).
    public static class EnemyCases
    {
        private static readonly JsonSerializerOptions Fields = new JsonSerializerOptions
        {
            IncludeFields = true, IgnoreReadOnlyProperties = true
        };

        public static void Run()
        {
            Composition();
            ShieldKeeper();
            Drummer();
            MirrorJelly();
            SparkSac();
            BossVariants();
            SavedRules();
            RockFist();
            SemiElites();
            ForecastMatches();
            StormShield();
            VoyageRoster();
            Wards();
            Rage();
            StormAbilities();
            RosterSets();
            StormBreak();
        }

        // 번개 타격 10번째까지는 막히고 면역이 풀리며, 적 턴 두 번을 쉰 뒤 멈춘 예고부터 이어 간다.
        private static void StormBreak()
        {
            TurnBattle b = At(1, 0, 10, TurnFight.Boss, TurnBattle.NewTraits, TurnRole.StormShield);
            Endure(b);
            TurnEnemy boss = b.Enemies[0];
            boss.SummonLimit = 0;
            boss.Shield = 30;
            Strike(boss);
            boss.Ready = 2;
            b.Weapons = new[] { new TurnWeapon(0) };
            int hp = boss.Hp;
            for (int n = 0; n < 9; n++)
            {
                Invoke(b, "HitElement", 0, 10, Element.Lightning, -1, false);
            }
            Check(boss.LightningHits == 9 && boss.LightningCut == 100 && boss.Groggy == 0 && boss.Shield == 30 &&
                boss.Hp == hp && boss.Ward.StartsWith("번개 9/10") && b.IsValid(), "nine hits keep immunity");

            // 무기 타격은 면역에 막히지 않고 해제 횟수에도 들어가지 않는다.
            TurnBattle armed = Copy(b);
            WeaponStrike(armed, 10);
            Check(armed.Enemies[0].LightningHits == 9 && armed.Enemies[0].LightningCut == 100 &&
                armed.Enemies[0].Shield == 20, "weapon hit does not count");

            TurnBattle saved = Copy(b);
            b.Events.Clear();
            foreach (TurnBattle x in new[] { b, saved })
            {
                Invoke(x, "HitElement", 0, 10, Element.Lightning, -1, false);
            }
            Check(State(b) == State(saved), "restored count");
            Check(boss.LightningCut == 0 && boss.Groggy == 2 && boss.Shield == 0 && boss.Hp == hp &&
                boss.FireCut == 50 && boss.AmmoBurn == 25 && boss.Ready == 2 && b.Order(0) == 0 &&
                b.ExpectedDamage == 0 && b.IsValid(), "tenth hit breaks");

            for (int turn = 1; turn <= 2; turn++)
            {
                TurnBattle copy = Copy(b);
                int life = b.Hp;
                Check(b.EndTurn() && copy.EndTurn() && State(b) == State(copy), "groggy replay");
                Check(boss.Groggy == 2 - turn && boss.Ready == 2 && b.Hp == life && boss.Action == TurnAction.Attack,
                    "groggy waits " + turn);
            }
            Invoke(b, "HitElement", 0, 10, Element.Lightning, -1, false);
            Check(boss.Hp == hp - 10 && boss.LightningHits == 10 && boss.Groggy == 0, "lightning lands after break");
            Check(b.EndTurn() && boss.Ready == 1, "countdown resumes");
            int expected = b.ExpectedDamage;
            int before = b.Hp;
            Check(expected > 0 && b.EndTurn() && before - b.Hp == expected && b.IsValid(), "attack after groggy");

            // 이 규칙 전에 저장한 전투는 횟수를 세지 않고 면역을 지킨다.
            TurnBattle old = At(1, 0, 10, TurnFight.Boss, TurnBattle.NewTraits, TurnRole.StormShield);
            old.Enemies[0].LightningBreak = 0;
            for (int n = 0; n < 12; n++)
            {
                Invoke(old, "HitElement", 0, 10, Element.Lightning, -1, false);
            }
            Check(old.Enemies[0].LightningCut == 100 && old.Enemies[0].Groggy == 0 && old.IsValid(), "old battle immune");

            // 그로기 중에도 강타 대응과 단계 전환은 그대로이고 그로기는 유지된다.
            TurnBattle phase = At(1, 0, 10, TurnFight.Boss, TurnBattle.NewTraits, TurnRole.StormShield);
            TurnEnemy shield = phase.Enemies[0];
            shield.Groggy = 2;
            Invoke(phase, "HitEnemy", 0, shield.MaxHp * 2 / 5, -1, false);
            Check(shield.Phase == 2 && shield.Groggy == 2 && phase.ExpectedDamage == 0 && phase.IsValid(),
                "phase while groggy");
        }

        // 원소 면역은 타일과 화상까지 0이다. 다른 타일과 무기 타격은 그대로 들어간다.
        private static void Wards()
        {
            var cases = new[]
            {
                (TurnRole.LightningKnight, Element.Lightning, Element.Fire),
                (TurnRole.AshGiant, Element.Fire, Element.Lightning)
            };
            foreach ((TurnRole role, Element blocked, Element open) in cases)
            {
                TurnBattle b = At(1, 0, 5, TurnFight.Elite, TurnBattle.NewTraits, role);
                TurnEnemy elite = b.Enemies[0];
                Check(b.IsValid() && elite.Role == role && elite.Elite && elite.Counter == 0 && elite.SummonLimit == 0 &&
                    elite.Action == TurnAction.Attack && elite.Strikes == 2 && elite.Ready == 1, "ward spawn " + role);
                b.Weapons = new[] { new TurnWeapon(0) };
                int hp = elite.Hp;
                Invoke(b, "HitElement", 0, 50, blocked, -1, false);
                Check(elite.Hp == hp && b.Events.Count(x => x.Kind == TurnEventKind.Hit && x.Text == "면역" &&
                    x.Value == 0) == 1, "ward blocks " + role);
                Invoke(b, "HitElement", 0, 30, open, -1, false);
                Check(elite.Hp == hp - 30 && b.Events.Last(x => x.Kind == TurnEventKind.Hit).Text == "타격",
                    "ward passes " + role);
                // 면역은 받지 않지만 약점 룬이 없어 원소 갑옷이 20을 15로 줄인다.
                WeaponStrike(b, 20);
                Check(elite.Hp == hp - 45 && b.Events.Last(x => x.Kind == TurnEventKind.Hit).Text == "타격",
                    "weapon ignores ward " + role);
            }

            TurnBattle burning = At(1, 0, 5, TurnFight.Elite, TurnBattle.NewTraits, TurnRole.AshGiant);
            Endure(burning);
            TurnEnemy giant = burning.Enemies[0];
            giant.Apply(TurnAilment.Burn, 10, 2, 0);
            int before = giant.Hp;
            Invoke(burning, "TickEffects");
            Check(giant.Hp == before, "burn immune");
            giant.Apply(TurnAilment.Bleed, 6, 2, 0);
            Invoke(burning, "TickEffects");
            Check(giant.Hp == before - 6 && giant.Effects.All(x => x.Type != TurnAilment.Burn), "bleed still hurts");
        }

        // 분노장수는 대지 약화와 약화 상태만큼 피해가 늘고 예상 피해가 실제와 같다.
        private static void Rage()
        {
            TurnBattle b = At(1, 0, 5, TurnFight.Elite, TurnBattle.NewTraits, TurnRole.RageGeneral);
            Endure(b);
            TurnEnemy rage = b.Enemies[0];
            int plain = b.ExpectedDamage;
            rage.Apply(TurnAilment.Weaken, 4, 3, 0);
            Check(rage.Damage == rage.Attack + 4 && b.ExpectedDamage == plain + 8, "weaken raises");
            b.Earth = 15;
            int expected = b.ExpectedDamage;
            int hp = b.Hp;
            Check(expected == 2 * ((rage.Attack + 4) * 115 / 100) && b.EndTurn() && hp - b.Hp == expected,
                "earth raises");
        }

        private static void StormAbilities()
        {
            TurnBattle old = At(1, 0, 10, TurnFight.Boss, 3, TurnRole.StormShield);
            Check(old.Enemies[0].LightningCut == 0 && old.Enemies[0].FireCut == 0 && old.Enemies[0].AmmoBurn == 0,
                "old storm unchanged");

            TurnBattle b = At(1, 0, 10, TurnFight.Boss, TurnBattle.NewTraits, TurnRole.StormShield);
            Endure(b);
            TurnEnemy boss = b.Enemies[0];
            Check(boss.LightningCut == 100 && boss.FireCut == 50 && boss.AmmoBurn == 25 && b.IsValid(), "storm wards");
            int hp = boss.Hp;
            Invoke(b, "HitElement", 0, 40, Element.Lightning, -1, false);
            Invoke(b, "HitElement", 0, 40, Element.Fire, -1, false);
            Check(hp - boss.Hp == 20, "storm cuts");

            b.Weapons = new[] { new TurnWeapon(0) };
            TurnWeapon gun = b.Weapons[0];
            int full = gun.Capacity;
            int loss = (full + 3) / 4;
            boss.SummonLimit = 0;
            Strike(boss);
            Check(full > 0 && b.EndTurn() && gun.Ammo == full - loss && b.IsValid(), "storm drains");
            gun.Ammo = 1;
            Strike(boss);
            Check(b.EndTurn() && gun.Ammo == 0 && b.IsValid(), "drain stops at zero");
            gun.Ammo = full;
            boss.Action = TurnAction.Guard;
            boss.Ready = 1;
            Check(b.EndTurn() && gun.Ammo == full, "guard keeps ammo");
        }

        // 속성 정예는 새로 출항한 항해에만 섞인다.
        private static void RosterSets()
        {
            var found = new System.Collections.Generic.HashSet<TurnRole>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var run = new Voyage { TutorialDone = true };
                Check(run.Start(seed) && run.RosterSet == Voyage.NewRosterSet &&
                    run.EnemyRule == TurnBattle.NewTraits, "new roster");
                run.Phase = VoyagePhase.Fight;
                run.Stop = StopKind.Elite;
                run.Floor = 1;
                found.Add(run.FoeRole);
                run.RosterSet = 0;
                Check(run.EnemyRule == 3 && run.FoeRole <= TurnRole.DrumMerchant, "old roster");
            }
            Check(found.Contains(TurnRole.LightningKnight) && found.Contains(TurnRole.AshGiant) &&
                found.Contains(TurnRole.RageGeneral), "ward elites appear");
        }

        private static void Composition()
        {
            bool[] middle = new bool[6];
            bool[] high = new bool[6];
            bool rock = false;
            bool noRock = false;
            bool one = false;
            bool two = false;
            for (int seed = 1; seed <= 200; seed++)
            {
                int level = seed % 4;
                foreach (TurnFight fight in new[] { TurnFight.Normal, TurnFight.Special })
                {
                    Check(At(seed, level, 3, fight).Enemies.All(e => e.Role == TurnRole.None), "no roles below 4");
                    TurnBattle b = At(seed, level, 5, fight);
                    Check(b.Enemies.All(e => e.Role == TurnRole.None || e.Role == TurnRole.RockFist) &&
                        b.Enemies[0].Role == TurnRole.None, "first section");
                    rock |= b.Enemies[1].Role == TurnRole.RockFist;
                    noRock |= b.Enemies[1].Role == TurnRole.None;
                    b = At(seed, level, 15, fight);
                    Check(b.Enemies.Count(e => e.Role != TurnRole.None) == 1 &&
                        (b.Enemies[1].Role == TurnRole.ShieldKeeper || b.Enemies[1].Role == TurnRole.Drummer ||
                        b.Enemies[1].Role == TurnRole.RockFist), "second section");
                    middle[(int)b.Enemies[1].Role] = true;
                    Stats(b, 15, level);
                    b = At(seed, level, 25, fight);
                    TurnRole front = b.Enemies[1].Role;
                    TurnRole back = b.Enemies[0].Role;
                    Check(front != TurnRole.None && back != front &&
                        b.Enemies.Skip(2).All(e => e.Role == TurnRole.None), "third section");
                    high[(int)front] = true;
                    one |= back == TurnRole.None;
                    two |= back != TurnRole.None;
                    Stats(b, 25, level);
                    Check(State(b) == State(At(seed, level, 25, fight)), "seeded");
                }
                foreach (TurnFight fight in new[] { TurnFight.Elite, TurnFight.Boss })
                {
                    Check(At(seed, level, 25, fight).Enemies.All(e => e.Role == TurnRole.None), "no roles in " + fight);
                }
            }
            Check(middle[1] && middle[2] && middle[5] && high.Skip(1).All(x => x) && one && two && rock && noRock,
                "role coverage");
            TurnBattle broken = At(1, 0, 25, TurnFight.Boss);
            broken.Enemies[0].Role = TurnRole.SparkSac;
            Check(!broken.IsValid(), "role on boss");
            broken = At(1, 0, 25, TurnFight.Normal);
            broken.Enemies[1].Role = (TurnRole)99;
            Check(!broken.IsValid(), "unknown role");
        }

        private static void Stats(TurnBattle b, int floor, int level)
        {
            int hp = 46 + floor * 8 + level * 10;
            int[] tenths = { 10, 10, 8, 9, 15, 13 };
            int[] speed = { 0, 10, 12, 6, 7, 3 };
            int[] ready = { 0, 1, 1, 2, 3, 3 };
            foreach (TurnEnemy e in b.Enemies.Where(x => x.Role != TurnRole.None))
            {
                int role = (int)e.Role;
                Check(e.MaxHp == hp * tenths[role] / 10 * (b.Kind == TurnFight.Normal ? 125 : 100) / 100 && e.BaseSpeed == speed[role] && e.Ready == ready[role] &&
                    !e.Enhanced && e.Explosion == 0 && e.Reflection == (e.Role == TurnRole.MirrorJelly ? 20 : 0),
                    "stats " + e.Role);
            }
        }

        private static void ShieldKeeper()
        {
            TurnBattle b = Find(15, TurnRole.ShieldKeeper, x => x.Enemies.Length == 3);
            Endure(b);
            foreach (TurnEnemy e in b.Enemies)
            {
                e.Shield = 0;
                e.Ready = 9;
            }
            b.Enemies[1].Ready = 1;
            b.Enemies[2].Hp = 0;
            Check(b.Enemies[1].Action == TurnAction.Guard && b.EndTurn(), "guard turn");
            Check(b.Enemies[0].Shield == b.Enemies[0].MaxHp / 10 && b.Enemies[1].Shield == b.Enemies[1].MaxHp / 10 &&
                b.Enemies[2].Shield == 0, "guard living");
            Check(b.Enemies[1].Action == TurnAction.Attack && b.Enemies[1].Ready == 1, "attack next");
            Check(b.EndTurn() && b.Enemies[1].Action == TurnAction.Guard, "guard again");
        }

        private static void Drummer()
        {
            foreach ((int armor, int earth) in new[] { (0, 0), (7, 20) })
            {
                TurnBattle b = Find(15, TurnRole.Drummer, x => true);
                Endure(b);
                foreach (TurnEnemy e in b.Enemies.Where(x => x.Role == TurnRole.None))
                {
                    Strike(e);
                }
                int boosted = b.Enemies[1].Attack / 2;
                Check(b.Enemies[1].Action == TurnAction.Boost && b.Enemies[1].Amount == boosted, "boost intent");
                b.Armor = armor;
                b.Earth = earth;
                int plain = b.Enemies.Where(x => x.Role == TurnRole.None)
                    .Sum(x => x.Amount * (100 - earth) / 100);
                int expected = b.ExpectedDamage;
                Check(expected == Math.Max(0, b.Enemies.Where(x => x.Role == TurnRole.None)
                    .Sum(x => (x.Amount + boosted) * (100 - earth) / 100) - armor), "boost forecast");
                TurnBattle killed = Copy(b);
                killed.Enemies[1].Hp = 0;
                Check(killed.ExpectedDamage == Math.Max(0, plain - armor), "killed drummer");
                TurnBattle stunned = Copy(b);
                stunned.Enemies[1].Apply(TurnAilment.Stun, 1, 1, 100);
                Check(stunned.ExpectedDamage == Math.Max(0, plain - armor), "stunned drummer");
                int before = b.Hp;
                Check(b.EndTurn() && before - b.Hp == expected, "boost damage");
                Check(b.Enemies[1].Action == TurnAction.Attack, "drummer attacks next");
            }
        }

        private static void MirrorJelly()
        {
            TurnBattle b = Find(25, TurnRole.MirrorJelly, x => true);
            Endure(b);
            b.Enemies[1].Shield = 0;
            b.Armor = 500;
            int hp = b.Hp;
            Hit(b, 1, 100, 0, false);
            // 30층 구간의 피해 감소 10%를 거친 90의 20%.
            Check(b.Armor == 500 - 18 && b.Hp == hp, "reflect into armor");
            Hit(b, 1, 50, -1, false);
            Hit(b, 1, 50, -1, true);
            Check(b.Armor == 500 - 18, "no reflect from runes");
            b.Enemies[1].Hp = 5;
            Hit(b, 1, 100, 0, false);
            Check(!b.Enemies[1].Alive && b.Armor == 500 - 18 && b.Hp == hp, "no reflect on kill");
        }

        private static void SparkSac()
        {
            TurnBattle start = Find(25, TurnRole.SparkSac, x => true);
            Endure(start);
            foreach (TurnEnemy e in start.Enemies.Where(x => x.Role != TurnRole.SparkSac))
            {
                e.Hp = 0;
            }
            TurnEnemy sac = start.Enemies[1];
            Check(sac.Ready == 3 && sac.Amount == sac.Attack * 3 && sac.Action == TurnAction.Attack, "count");

            TurnBattle b = Copy(start);
            int hp = b.Hp;
            Hit(b, 1, 100000, 0, false);
            Check(!b.Enemies[1].Alive && b.Hp == hp, "killed early");

            b = Copy(start);
            Check(b.EndTurn() && b.EndTurn() && b.Hp == hp && b.Enemies[1].Ready == 1, "counting");
            Check(Copy(b).Enemies[1].Ready == 1 && Copy(b).IsValid(), "restore count");
            b.Armor = 5;
            b.Earth = 10;
            int expected = sac.Attack * 3 * 90 / 100 - 5;
            Check(b.ExpectedDamage == expected, "burst forecast");
            TurnBattle lethal = Copy(b);
            Check(b.EndTurn() && hp - b.Hp == expected && !b.Enemies[1].Alive && b.Won && b.IsValid(), "burst wins");
            Check(b.Events.Count(x => x.Kind == TurnEventKind.Death) == 1 &&
                !b.Events.Any(x => x.Kind == TurnEventKind.Blast), "burst once");
            lethal.Hp = 1;
            Check(lethal.EndTurn() && lethal.Lost && lethal.IsValid(), "burst kills player");

            // 기절·빙결은 그 차례를 늦출 뿐이다.
            foreach (TurnAilment stop in new[] { TurnAilment.Stun, TurnAilment.Freeze })
            {
                b = Copy(start);
                Check(b.EndTurn() && b.Enemies[1].Ready == 2, "one count");
                b.Enemies[1].Apply(stop, 1, 1, 100);
                Check(b.EndTurn() && b.Enemies[1].Ready == 2 && !b.Enemies[1].Cancelled, "delayed at two");
                Check(b.EndTurn() && b.Enemies[1].Ready == 1, "counts again");
                b.Enemies[1].Apply(stop, 1, 1, 100);
                Check(b.EndTurn() && b.Enemies[1].Ready == 1 && b.Hp == hp, "delayed at one");
                Check(b.EndTurn() && !b.Enemies[1].Alive && b.Hp < hp, "bursts after delay");
            }
        }

        private static void BossVariants()
        {
            // 20층 수문장의 방어 차례는 Traits 2로 시작한 전투에만 남는다.
            foreach ((int floor, int traits) in new[] { (10, 3), (20, 2), (20, 3), (30, 2), (30, 3) })
            {
                TurnBattle b = At(1, 0, floor, TurnFight.Boss, traits);
                TurnEnemy boss = b.Enemies[0];
                boss.SummonLimit = 0;
                for (int done = 0; done < 14; done++)
                {
                    boss.Completed = done;
                    Invoke(b, "Plan", 0);
                    TurnAction expected = TurnAction.Attack;
                    if (done % 2 == 0)
                    {
                        expected = TurnAction.Heavy;
                    }
                    else if (done % 3 == 1)
                    {
                        expected = floor == 20 && traits == 2 ? TurnAction.Guard : TurnAction.Curse;
                    }
                    else if (floor == 30 && done % 6 == 3)
                    {
                        expected = TurnAction.Fixed;
                    }
                    Check(boss.Action == expected, $"boss {floor}/{done}");
                    Check(Copy(b).Enemies[0].Intent == boss.Intent && b.IsValid(), "boss restore");
                    Check(expected != TurnAction.Guard || boss.Amount == boss.MaxHp * 8 / 100, "boss guard");
                    Check(expected != TurnAction.Fixed || (boss.Amount == boss.Attack && boss.Strikes == 1), "boss fixed");
                }

                Endure(b);
                boss.Shield = 0;
                b.Armor = 500;
                int reduction = boss.Reduction;
                Hit(b, 0, boss.MaxHp * 40 / (100 - reduction), 0, false);
                Check(boss.Phase == 2 && b.Armor == 500 && boss.Reflection == (floor == 30 ? 10 : 0), "phase reflect");
                boss.Shield = 0;
                Hit(b, 0, 100, 0, false);
                int reflected = floor == 30 ? 100 * (100 - reduction) / 100 * 10 / 100 : 0;
                Check(b.Armor == 500 - reflected, "reflect after phase");
            }

            TurnBattle fixedTurn = At(1, 0, 30, TurnFight.Boss);
            Endure(fixedTurn);
            fixedTurn.Enemies[0].SummonLimit = 0;
            fixedTurn.Enemies[0].Completed = 3;
            Invoke(fixedTurn, "Plan", 0);
            fixedTurn.Armor = 500;
            int before = fixedTurn.Hp;
            int damage = fixedTurn.Enemies[0].Amount;
            Check(fixedTurn.ExpectedDamage == damage && fixedTurn.EndTurn() && before - fixedTurn.Hp == damage, "fixed hit");

            TurnBattle guard = At(1, 0, 20, TurnFight.Boss, 2);
            Endure(guard);
            guard.Enemies[0].SummonLimit = 0;
            guard.Enemies[0].Completed = 1;
            Invoke(guard, "Plan", 0);
            guard.Enemies[0].Shield = 0;
            Check(guard.EndTurn() && guard.Enemies[0].Shield == guard.Enemies[0].MaxHp * 8 / 100, "guard shield");
        }

        // 이전에 저장한 전투는 새 웨이브에도 이전 적 구성을 지킨다.
        private static void SavedRules()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                TurnBattle b = At(seed, 0, 25, TurnFight.Special);
                b.Traits = 1;
                foreach (TurnEnemy e in b.Enemies)
                {
                    e.Hp = 0;
                }
                Invoke(b, "ResolveOutcome");
                Check(b.Wave == 2 && b.Traits == 1 && b.Enemies.All(e => e.Role == TurnRole.None) && b.IsValid(),
                    "old composition");
            }
        }

        private static void RockFist()
        {
            TurnBattle b = Find(5, TurnRole.RockFist, x => true);
            Endure(b);
            TurnEnemy rock = b.Enemies[1];
            Check(rock.Action == TurnAction.Heavy && rock.Ready == 3 && rock.Amount == rock.Attack * 3 &&
                rock.Name == "바위주먹", "rock intent");
        }

        private static void SemiElites()
        {
            foreach (TurnRole role in new[] { TurnRole.Lancer, TurnRole.Captain })
            {
                bool alone = false;
                bool paired = false;
                for (int seed = 1; seed <= 100; seed++)
                {
                    TurnBattle b = At(seed, 0, 15, TurnFight.Normal, 3, role);
                    TurnEnemy semi = b.Enemies[0];
                    int hp = 46 + 15 * 8;
                    Check(b.IsValid() && semi.Role == role && semi.SemiElite && !semi.Elite && !semi.Boss &&
                        semi.MaxHp == (role == TurnRole.Lancer ? hp * 16 / 10 * 125 / 100 : hp * 18 / 10 * 125 / 100 * 13 / 10) &&
                        semi.BaseSpeed == (role == TurnRole.Lancer ? 8 : 6) &&
                        b.Enemies.Skip(1).All(e => !e.SemiElite), "semi " + role);
                    alone |= b.Enemies.Length == 1;
                    paired |= b.Enemies.Length == 2;
                }
                Check(alone && paired, "semi company");
            }

            TurnBattle lancer = At(1, 0, 15, TurnFight.Normal, 3, TurnRole.Lancer);
            Endure(lancer);
            lancer.Enemies[0].Shield = 0;
            int before = lancer.Hp;
            Hit(lancer, 0, 10, 0, false);
            Check(before - lancer.Hp == 2, "lancer counter");

            TurnBattle captain = At(1, 0, 15, TurnFight.Normal, 3, TurnRole.Captain);
            Endure(captain);
            Check(captain.Enemies[0].Action == TurnAction.Attack && captain.Enemies[0].Ready == 1 && captain.EndTurn() &&
                captain.Enemies[0].Action == TurnAction.Summon && captain.EndTurn() && captain.EndTurn(), "captain turns");
            Check(captain.Enemies.Any(e => e.Summon && e.Alive) && captain.Enemies[0].SummonLimit == 1 &&
                captain.IsValid(), "captain summon");
            Hit(captain, 0, 100000, -1, false);
            Check(captain.Enemies.Where(e => e.Summon).All(e => !e.Alive), "summons leave with captain");
        }

        // 새 적과 폭풍방패는 여러 차례를 지나는 동안 예상 피해와 실제 피해가 같고 복원해도 같은 예고다.
        private static void ForecastMatches()
        {
            var cases = new[]
            {
                (15, TurnFight.Normal, TurnRole.Lancer), (25, TurnFight.Normal, TurnRole.Captain),
                (5, TurnFight.Elite, TurnRole.ThunderArcher), (5, TurnFight.Elite, TurnRole.Lighthouse),
                (5, TurnFight.Elite, TurnRole.DrumMerchant), (15, TurnFight.Elite, TurnRole.MossTree),
                (25, TurnFight.Elite, TurnRole.Jailer), (10, TurnFight.Boss, TurnRole.StormShield),
                (20, TurnFight.Boss, TurnRole.StormShield), (5, TurnFight.Elite, TurnRole.LightningKnight),
                (15, TurnFight.Elite, TurnRole.AshGiant), (25, TurnFight.Elite, TurnRole.RageGeneral)
            };
            foreach ((int floor, TurnFight kind, TurnRole role) in cases)
            {
                for (int seed = 1; seed <= 20; seed++)
                {
                    TurnBattle b = At(seed, seed % 4, floor, kind, TurnBattle.NewTraits, role);
                    Endure(b);
                    Check(b.Enemies[0].Role == role && b.IsValid(), "spawn " + role);
                    for (int turn = 0; turn < 12; turn++)
                    {
                        int expected = b.ExpectedDamage;
                        int before = b.Hp;
                        TurnBattle copy = Copy(b);
                        Check(b.EndTurn() && copy.EndTurn() && State(b) == State(copy), "replay " + role);
                        Check(before - b.Hp == expected && b.IsValid(), $"forecast {role}/{seed}/{turn}");
                    }
                }
            }
            TurnBattle drum = At(1, 0, 5, TurnFight.Elite, 3, TurnRole.DrumMerchant);
            Endure(drum);
            Check(drum.Enemies[0].Action == TurnAction.Boost && drum.Enemies[0].Ready == 1 && drum.EndTurn(), "charge");
            TurnEnemy merchant = drum.Enemies[0];
            Check(merchant.Action == TurnAction.Attack && merchant.Strikes == 3 && merchant.Amount == merchant.Attack &&
                merchant.ChargeBonus == merchant.Attack, "three strikes");
            Check(merchant.Ready == 2 && drum.EndTurn() && drum.ExpectedDamage == merchant.Attack * 4, "charged total");
            // 타격마다 버림하는 대지 약화에서도 예상과 실제가 같다.
            drum.Earth = 15;
            int charged = drum.ExpectedDamage;
            int hp = drum.Hp;
            Check(charged == merchant.Attack * 2 * 85 / 100 + merchant.Attack * 85 / 100 * 2 && drum.EndTurn() &&
                hp - drum.Hp == charged, "charged with earth");
        }

        private static void StormShield()
        {
            TurnBattle b = At(1, 0, 10, TurnFight.Boss, 3, TurnRole.StormShield);
            TurnEnemy boss = b.Enemies[0];
            Check(boss.Name == "폭풍방패" && boss.MaxHp == (46 + 80) * 6 && boss.SummonLimit == 3, "storm stats");
            boss.SummonLimit = 0;
            for (int done = 0; done < 12; done++)
            {
                boss.Completed = done;
                Invoke(b, "Plan", 0);
                TurnAction expected = TurnAction.Heavy;
                if (done % 2 == 1)
                {
                    expected = done % 4 == 1 ? TurnAction.Guard : TurnAction.Attack;
                }
                Check(boss.Action == expected && b.IsValid(), "storm order " + done);
                Check(expected != TurnAction.Guard || boss.Amount == boss.MaxHp * 8 / 100, "storm guard");
            }
        }

        private static void VoyageRoster()
        {
            bool stormFirst = false;
            bool stormSecond = false;
            int semis = 0;
            for (int seed = 1; seed <= 300; seed++)
            {
                var run = new Voyage { TutorialDone = true };
                Check(run.Start(seed) && run.RosterRule == 1 && run.BossAt(10) == TurnRole.None &&
                    run.BossAt(20) == TurnRole.None, "warden before first gate");
                run.RosterRule = 2;
                Check((run.BossAt(10) == TurnRole.StormShield) != (run.BossAt(20) == TurnRole.StormShield) &&
                    run.BossAt(30) == TurnRole.None, "bosses differ");
                stormFirst |= run.BossAt(10) == TurnRole.StormShield;
                stormSecond |= run.BossAt(20) == TurnRole.StormShield;
                int random = run.RandomState;
                for (int section = 0; section < 3; section++)
                {
                    TurnRole[] found = Enumerable.Range(section * 10 + 1, 10).Select(run.SemiAt).ToArray();
                    int count = found.Count(x => x != TurnRole.None);
                    Check(count <= Voyage.SemiPerSection, "semi limit");
                    Check(section > 0 || (found.Take(3).All(x => x == TurnRole.None) &&
                        !found.Contains(TurnRole.Captain)), "early semi");
                    Check(found[9] == TurnRole.None, "no semi on boss");
                    semis += count;
                }
                Elites(run);
                Check(run.RandomState == random, "roster draws nothing");
            }
            Check(stormFirst && stormSecond && semis > 600, "roster coverage " + semis);
            SemiGold();

            var gate = new Voyage { TutorialDone = true };
            Check(gate.Start(7), "sail");
            gate.Phase = VoyagePhase.Fight;
            gate.Stop = StopKind.Boss;
            gate.Floor = 10;
            Check(gate.Win() && gate.GateBeaten, "gate beaten");
            var next = new Voyage { TutorialDone = true, GateBeaten = true };
            Check(next.Start(7) && next.RosterRule == 2, "lottery after gate");
        }

        // 구간의 정예를 차례로 지나면 목록을 다 쓰기 전에는 겹치지 않는다.
        private static void Elites(Voyage run)
        {
            run.Phase = VoyagePhase.Fight;
            run.Stop = StopKind.Elite;
            foreach (int first in new[] { 1, 11 })
            {
                var seen = new System.Collections.Generic.List<TurnRole>();
                run.Steps.Clear();
                for (int floor = 1; floor < first; floor++)
                {
                    run.Steps.Add(-1);
                }
                for (int floor = first; floor < first + 9; floor++)
                {
                    int node = Array.IndexOf(run.MapStops(floor), StopKind.Elite);
                    run.Steps.Add(node);
                    if (node >= 0)
                    {
                        run.Floor = floor;
                        seen.Add(run.FoeRole);
                    }
                }
                Check(seen.Distinct().Count() == seen.Count, "elite repeat");
                Check(first > 1 || !seen.Any(x => x == TurnRole.MossTree || x == TurnRole.Jailer), "late elite early");
            }
        }

        // 준정예 일반전은 난수를 더 쓰지 않고 골드만 절반 늘어난다.
        private static void SemiGold()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var run = new Voyage { TutorialDone = true };
                Check(run.Start(seed), "sail");
                int floor = Enumerable.Range(4, 6).FirstOrDefault(x => run.SemiAt(x) != TurnRole.None);
                if (floor == 0)
                {
                    continue;
                }
                var old = new Voyage { TutorialDone = true };
                Check(old.Start(seed), "sail");
                old.RosterRule = 0;
                foreach (Voyage v in new[] { run, old })
                {
                    v.Phase = VoyagePhase.Fight;
                    v.Stop = StopKind.Normal;
                    v.Floor = floor;
                    Check(v.Win(), "win");
                }
                Check(run.Packs[0].Gold == old.Packs[0].Gold * 3 / 2 && run.RandomState == old.RandomState, "semi gold");
                return;
            }
            throw new InvalidOperationException("enemy semi seed");
        }

        private static TurnBattle At(int seed, int level, int floor, TurnFight kind, int traits = TurnBattle.NewTraits,
            TurnRole foe = TurnRole.None) => TurnBattle.Create(seed, level, floor, kind, 100, 100,
            new[] { new TurnWeapon(2) }, new[] { -1, -1, -1 }, 0, false, null, traits, foe);

        // 두 번째 자리에 원하는 역할이 서는 일반 전투.
        private static TurnBattle Find(int floor, TurnRole role, Func<TurnBattle, bool> extra)
        {
            for (int seed = 1; seed <= 500; seed++)
            {
                TurnBattle b = At(seed, 0, floor, TurnFight.Normal);
                if (b.Enemies[1].Role == role && b.Enemies[0].Role == TurnRole.None && extra(b))
                {
                    return b;
                }
            }
            throw new InvalidOperationException("seed for " + role);
        }

        private static void Endure(TurnBattle b)
        {
            b.MaxHp = 10000;
            b.Hp = 10000;
        }

        private static void Strike(TurnEnemy e)
        {
            e.Action = TurnAction.Attack;
            e.Ready = 1;
            e.Amount = e.Attack;
            e.Strikes = 1;
        }

        private static void Hit(TurnBattle b, int enemy, int damage, int slot, bool ongoing) =>
            Invoke(b, "HitEnemy", enemy, damage, slot, ongoing);

        // 룬 없는 0번 무기의 기본 공격 한 번. 피해는 1/100 단위로 넘긴다.
        private static void WeaponStrike(TurnBattle b, int damage) =>
            Invoke(b, "WeaponHit", 0, damage * 100, 0, false, 1, 0);

        private static void Invoke(TurnBattle b, string name, params object[] args) =>
            typeof(TurnBattle).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(b, args);

        private static string State(TurnBattle b) => JsonSerializer.Serialize(b, Fields);

        private static TurnBattle Copy(TurnBattle b) => JsonSerializer.Deserialize<TurnBattle>(State(b), Fields);

        private static void Check(bool condition, string name)
        {
            if (!condition)
            {
                throw new InvalidOperationException("enemy " + name);
            }
        }
    }
}
