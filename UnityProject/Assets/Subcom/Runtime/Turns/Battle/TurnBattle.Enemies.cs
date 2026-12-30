using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class TurnBattle
    {
        public int SealTurns;
        public int MovePenalty;
        private bool HasSeal => Array.IndexOf(Sealed, true) >= 0;
        // 봉인된 칸이 매치로 깨지면 남은 턴이 있어도 봉인은 풀린 것이다.
        public string PlayerStatus => (SealTurns > 0 && HasSeal ? "봉인 " + SealTurns + "턴 " : "") +
            (MovePenalty > 0 ? "이동 -" + MovePenalty : "");
        public string BossHint
        {
            get
            {
                TurnEnemy boss = Enemies[0];
                if (!boss.Boss || !boss.Alive || boss.Action != TurnAction.Heavy)
                {
                    return "";
                }
                if (boss.Cancelled)
                {
                    return "강타 취소됨";
                }
                if (boss.Groggy > 0)
                {
                    return "그로기 중 · 남은 강타도 직선 4 취소 · 네모 약화";
                }
                return "강타 " + boss.Ready + "턴 · " + (boss.Weakened ? "약화됨 · " : "") + "직선 4 취소 · 네모 약화";
            }
        }

        private void RespondToShape(TurnBoard puzzle)
        {
            TurnEnemy boss = Enemies[0];
            if (!boss.Boss || !boss.Alive || boss.Cancelled || boss.Action != TurnAction.Heavy)
            {
                return;
            }
            // 2026-12-21 사용자 결정: 대응 모양을 만들 수 없는 판에도 대체 조건은 없다. 강타는 그대로 들어온다.
            if (puzzle.Shapes.Contains(RuneShape.Four))
            {
                boss.Cancelled = true;
                Emit(TurnEventKind.Cancel, "강타 취소됨", 0, 0);
            }
            else if (!boss.Weakened && puzzle.Shapes.Contains(RuneShape.Square))
            {
                boss.Weakened = true;
                Emit(TurnEventKind.Weaken, "강타 약화됨", boss.Damage, 0);
            }
        }

        /// <summary>최고 난이도의 첫 구간인지 여부. 이 구간은 특수 전투가 2웨이브이고 정예 HP가 2.5배다(2026-12-24 승인).</summary>
        public static bool GentleStart(int difficulty, int floor) => difficulty == 3 && floor <= Voyage.SectionFloors;

        // 개체별 체력, 행동 계수와 구간은 §06, §14 검증용이다.
        private void SpawnWave(TurnRole foe = TurnRole.None)
        {
            Target = -1;
            bool boss = Kind == TurnFight.Boss;
            bool elite = Kind == TurnFight.Elite;
            bool semi = Kind == TurnFight.Normal && (foe == TurnRole.Lancer || foe == TurnRole.Captain);
            int count = 1;
            if (semi)
            {
                // 준정예는 혼자 서거나 일반 적 하나와 선다.
                count = 1 + Next(2);
            }
            else if (!boss && !elite)
            {
                bool pair = Kind == TurnFight.Normal && Floor <= 3 && GentleStart(Difficulty, Floor);
                count = TutorialStep >= 0 || pair ? 2 : 2 + Next(2);
            }
            Enemies = new TurnEnemy[count];
            TurnRole[] roles = PickRoles(count);
            for (int i = 0; i < count; i++)
            {
                int hp = 46 + Floor * 8 + Difficulty * 10 + (Wave - 1) * 6;
                int attack = 6 + Difficulty + Floor / 4;
                TurnEnemy e = new TurnEnemy
                {
                    Name = i == 0 ? "사수" : "전사",
                    BaseSpeed = 8 - i, Attack = attack, Elite = elite, Boss = boss
                };
                if (boss || elite)
                {
                    // 시험값(2026-12-24 사용자 승인): 보스는 10층 6배, 20·30층 8배. 정예는 3배.
                    int tenths = boss ? (Floor <= Voyage.SectionFloors ? 60 : 80) : GentleStart(Difficulty, Floor) ? 25 : 30;
                    hp = hp * tenths / 10;
                    e.Name = boss ? "수문장" : "정예 전사";
                    e.Resist[(int)TurnAilment.Stun] = boss ? 50 : 25;
                    e.Resist[(int)TurnAilment.Freeze] = boss ? 50 : 25;
                    e.Resist[(int)TurnAilment.Poison] = boss ? 100 : 30;
                    e.SummonLimit = boss ? 3 : 1;
                    e.SummonPeriod = 2;
                    e.Counter = boss ? 0 : 1;
                    e.Phase = boss ? 1 : 0;
                    e.Attack += 3;
                    if (foe != TurnRole.None && (boss ? foe == TurnRole.StormShield :
                        foe >= TurnRole.ThunderArcher && foe != TurnRole.StormShield))
                    {
                        hp = ApplyRole(e, foe, hp);
                    }
                    if (e.Role == TurnRole.StormShield && Traits >= 4)
                    {
                        // 시험값(2026-12-29 사용자 요청).
                        e.LightningCut = 100;
                        e.FireCut = 50;
                        e.AmmoBurn = 25;
                        e.LightningBreak = 10;
                        // 번개가 막히고 화염이 반감돼 전투가 길어지는 만큼 HP를 낮춘다(교환 25회 안팎, 2026-12-29).
                        hp = hp * 65 / 100;
                    }
                }
                else if (semi && i == 0)
                {
                    hp = ApplyRole(e, foe, hp);
                }
                else if (TutorialStep >= 0)
                {
                    hp = 38;
                    e.Attack = 5;
                }
                else if (roles[i] != TurnRole.None)
                {
                    hp = ApplyRole(e, roles[i], hp);
                }
                else if (i == 2 || (Floor >= 3 && Next(4) == 0))
                {
                    e.Enhanced = true;
                    e.Name = "주술사";
                    e.BaseSpeed = 10;
                    e.Thorns = 1;
                    e.Explosion = 3;
                }
                // 레벨디자인 시험값(2026-12-29 사용자 승인): 2·3구간 일반전이 적 행동 전에 끝나는 일을 줄인다.
                if (Kind == TurnFight.Normal && Floor > Voyage.SectionFloors)
                {
                    hp = hp * 125 / 100;
                }
                hp = TuneNewFoe(e, hp);
                hp = hp * (100 + Bonuses.EnemyHp) / 100;
                e.MaxHp = hp;
                e.Hp = hp;
                if (Traits > 0)
                {
                    AddSectionTrait(e);
                }
                Enemies[i] = e;
                Plan(i);
                // 한 번만 때리는 새 정예와 구름선장은 첫 행동 전에 쓰러지지 않게 첫 준비를 1턴으로 줄인다.
                if (IsSoloElite(e.Role) || e.Role == TurnRole.Captain)
                {
                    e.Ready = 1;
                }
            }
        }

        // 시험값(2026-12-28 승인): 일반·특수 전투의 11~20층은 전사 자리에 E1·E2 중 하나,
        // 21~30층은 전사 자리에 E1~E4 중 하나를 세우고 절반의 확률로 사수 자리에 다른 하나를 더한다.
        // 바위주먹은 같은 후보에 들고, 4~10층에서는 전사 자리에 25%로 선다.
        private TurnRole[] PickRoles(int count)
        {
            TurnRole[] roles = new TurnRole[count];
            int section = (Floor - 1) / Voyage.SectionFloors;
            if (Traits < 2 || TutorialStep >= 0 || count < 2 ||
                (Kind != TurnFight.Normal && Kind != TurnFight.Special))
            {
                return roles;
            }
            bool rock = Traits >= 3;
            if (section == 0)
            {
                if (rock && Floor >= 4 && Next(4) == 0)
                {
                    roles[1] = TurnRole.RockFist;
                }
                return roles;
            }
            if (section == 1)
            {
                int pick = Next(rock ? 3 : 2);
                roles[1] = pick == 2 ? TurnRole.RockFist : (TurnRole)(1 + pick);
                return roles;
            }
            // 값 1~4는 새 역할, 5는 바위주먹이다.
            int pool = rock ? 5 : 4;
            int front = 1 + Next(pool);
            roles[1] = (TurnRole)front;
            if (Next(2) == 0)
            {
                int other = 1 + Next(pool - 1);
                roles[0] = (TurnRole)(other < front ? other : other + 1);
            }
            return roles;
        }

        // 시험값(2026-12-28 승인). 일반 적의 HP를 받아 역할의 HP를 돌려준다.
        private static int ApplyRole(TurnEnemy enemy, TurnRole role, int hp)
        {
            enemy.Role = role;
            switch (role)
            {
                case TurnRole.ShieldKeeper:
                    enemy.Name = "방패지기";
                    enemy.BaseSpeed = 10;
                    return hp;
                case TurnRole.Drummer:
                    enemy.Name = "북잡이";
                    enemy.BaseSpeed = 12;
                    return hp * 8 / 10;
                case TurnRole.MirrorJelly:
                    enemy.Name = "해파리";
                    enemy.BaseSpeed = 6;
                    enemy.Reflection = 20;
                    return hp * 9 / 10;
                case TurnRole.SparkSac:
                    enemy.Name = "폭뢰낭";
                    enemy.BaseSpeed = 7;
                    return hp * 15 / 10;
                case TurnRole.RockFist:
                    enemy.Name = "바위주먹";
                    enemy.BaseSpeed = 3;
                    return hp * 13 / 10;
                case TurnRole.Lancer:
                    enemy.Name = "가시창병";
                    enemy.BaseSpeed = 8;
                    enemy.Counter = 2;
                    return hp * 16 / 10;
                case TurnRole.Captain:
                    enemy.Name = "구름선장";
                    enemy.BaseSpeed = 6;
                    enemy.SummonLimit = 2;
                    enemy.SummonPeriod = 2;
                    return hp * 18 / 10;
                case TurnRole.StormShield:
                    // HP, 저항, 소환은 수문장과 같다.
                    enemy.Name = "폭풍방패";
                    return hp;
                default:
                    ApplyElite(enemy, role);
                    return hp;
            }
        }

        private static bool IsSoloElite(TurnRole role) => role >= TurnRole.ThunderArcher && role <= TurnRole.Jailer;

        // 레벨디자인 시험값(2026-12-29): 반격과 소환이 없는 새 정예를 정예 전사 수준으로 맞춘다.
        // 북채장수는 한 번에 4배를 때리므로 공격을 덜 올린다. 잿불거인은 화염 면역만큼 HP를 낮춘다.
        private static int TuneNewFoe(TurnEnemy enemy, int hp)
        {
            if (IsSoloElite(enemy.Role))
            {
                int percent = enemy.Role == TurnRole.DrumMerchant ? 130 : 180;
                enemy.Attack = (enemy.Attack * percent + 50) / 100;
                return hp * 13 / 10;
            }
            if (enemy.Role == TurnRole.Captain)
            {
                return hp * 13 / 10;
            }
            return enemy.Role == TurnRole.AshGiant ? hp * 7 / 10 : hp;
        }

        // 새 정예는 HP 배수와 저항을 정예 전사와 같이 쓰고 반격과 소환은 없다.
        private static void ApplyElite(TurnEnemy enemy, TurnRole role)
        {
            enemy.Role = role;
            enemy.Counter = 0;
            enemy.SummonLimit = 0;
            switch (role)
            {
                case TurnRole.ThunderArcher:
                    enemy.Name = "뇌운궁수";
                    enemy.BaseSpeed = 9;
                    break;
                case TurnRole.Lighthouse:
                    enemy.Name = "철벽등대";
                    enemy.BaseSpeed = 4;
                    break;
                case TurnRole.DrumMerchant:
                    enemy.Name = "북채장수";
                    enemy.BaseSpeed = 8;
                    break;
                case TurnRole.MossTree:
                    enemy.Name = "이끼거목";
                    enemy.BaseSpeed = 3;
                    break;
                case TurnRole.Jailer:
                    enemy.Name = "족쇄간수";
                    enemy.BaseSpeed = 7;
                    break;
                case TurnRole.LightningKnight:
                    enemy.Name = "피뢰기사";
                    enemy.BaseSpeed = 8;
                    enemy.LightningCut = 100;
                    break;
                case TurnRole.AshGiant:
                    enemy.Name = "잿불거인";
                    enemy.BaseSpeed = 5;
                    enemy.FireCut = 100;
                    break;
                default:
                    enemy.Name = "분노장수";
                    enemy.BaseSpeed = 9;
                    enemy.Raging = true;
                    break;
            }
        }

        // 대부분 특수 행동과 공격을 번갈아 하고, 폭뢰낭의 공격은 한 번뿐인 폭발이다.
        private void PlanRole(TurnEnemy e)
        {
            bool opening = e.Completed % 2 == 0;
            e.Ready = 1;
            switch (e.Role)
            {
                case TurnRole.ShieldKeeper:
                    if (opening)
                    {
                        e.Action = TurnAction.Guard;
                        e.Amount = e.MaxHp / 10;
                    }
                    break;
                case TurnRole.Drummer:
                    if (opening)
                    {
                        e.Action = TurnAction.Boost;
                        e.Amount = e.Attack / 2;
                    }
                    break;
                case TurnRole.MirrorJelly:
                    e.Ready = 2;
                    break;
                case TurnRole.SparkSac:
                    e.Ready = 3;
                    e.Amount = e.Attack * 3;
                    break;
                case TurnRole.RockFist:
                    e.Ready = 3;
                    e.Action = TurnAction.Heavy;
                    e.Amount = e.Attack * 3;
                    break;
                case TurnRole.Captain:
                    e.Ready = 2;
                    if (!opening && e.SummonLimit > 0 &&
                        Array.FindAll(Enemies, x => x != null && x.Alive).Length < 3)
                    {
                        e.Action = TurnAction.Summon;
                    }
                    break;
                case TurnRole.ThunderArcher:
                    e.Ready = 2;
                    if (opening)
                    {
                        e.Action = TurnAction.Fixed;
                    }
                    break;
                case TurnRole.Lighthouse:
                    if (opening)
                    {
                        e.Action = TurnAction.Guard;
                        e.Amount = e.MaxHp * 15 / 100;
                    }
                    else
                    {
                        e.Action = TurnAction.Heavy;
                        e.Amount = e.Attack * 2;
                    }
                    break;
                case TurnRole.DrumMerchant:
                    e.Ready = 2;
                    if (opening)
                    {
                        // 혼자 서므로 강화 차례는 예고이며, 다음 3연타의 첫 타에 더한다(ChargeBonus).
                        e.Action = TurnAction.Boost;
                        e.Amount = e.Attack;
                    }
                    else
                    {
                        e.Strikes = 3;
                    }
                    break;
                case TurnRole.MossTree:
                    if (!opening)
                    {
                        e.Action = TurnAction.Heal;
                        e.Amount = e.MaxHp / 10;
                    }
                    break;
                case TurnRole.Jailer:
                    if (opening)
                    {
                        e.Action = TurnAction.Curse;
                    }
                    else
                    {
                        e.Strikes = 2;
                    }
                    break;
                case TurnRole.LightningKnight:
                case TurnRole.AshGiant:
                case TurnRole.RageGeneral:
                    e.Strikes = 2;
                    break;
            }
        }

        // 시험값(2026-12-28 승인): 30층 보스는 6행동마다 한 번 고정 피해를 준다.
        // 20층의 방어 차례는 Traits 2로 시작한 전투에만 남고 이후에는 폭풍방패가 방어한다.
        private void VaryBoss(TurnEnemy e)
        {
            int section = (Floor - 1) / Voyage.SectionFloors;
            if (Traits < 2)
            {
                return;
            }
            if (Traits == 2 && section == 1 && e.Action == TurnAction.Curse)
            {
                e.Action = TurnAction.Guard;
                e.Amount = e.MaxHp * 8 / 100;
                e.Strikes = 1;
            }
            else if (section == 2 && e.Action == TurnAction.Attack && e.Completed % 6 == 3)
            {
                e.Action = TurnAction.Fixed;
                e.Strikes = 1;
            }
        }

        // 시험값: 11~20층은 시작 방어막(최대 HP의 10%), 21~30층은 피해 감소 10%. 소환병에는 붙이지 않는다.
        private void AddSectionTrait(TurnEnemy enemy)
        {
            int section = (Floor - 1) / Voyage.SectionFloors;
            if (section == 1)
            {
                enemy.Shield = enemy.MaxHp / 10;
            }
            else if (section == 2)
            {
                enemy.Reduction = 10;
            }
        }

        private void Plan(int i)
        {
            TurnEnemy e = Enemies[i];
            e.Cancelled = false;
            e.Weakened = false;
            e.Strikes = 1;
            e.Ready = e.Summon ? 1 : i % 2 + 1;
            e.Action = TurnAction.Attack;
            e.Amount = e.Attack;
            if (e.Role != TurnRole.None && !e.Boss)
            {
                PlanRole(e);
                return;
            }
            // 폭풍방패는 방어가 소환에 밀리지 않게 4행동에 한 번만 소환한다.
            bool storm = e.Role == TurnRole.StormShield;
            bool summonTurn = e.SummonLimit > 0 &&
                (storm ? e.Completed % 4 == 3 : (e.Completed + 1) % e.SummonPeriod == 0);
            if (summonTurn && Array.FindAll(Enemies, x => x != null && x.Alive).Length < 3)
            {
                e.Action = TurnAction.Summon;
            }
            else if (e.Boss && (e.Completed % 2 == 0 || e.Phase == 3))
            {
                e.Action = TurnAction.Heavy;
                e.Ready = e.Phase == 3 ? 1 : 2;
                e.Amount = e.Attack * (e.Phase == 1 ? 3 : 2);
                e.Strikes = e.Phase == 1 ? 1 : 2;
            }
            else if (e.Elite && e.Hp * 2 < e.MaxHp && e.Completed % 3 == 0)
            {
                e.Action = TurnAction.Heal;
                e.Amount = e.MaxHp / 8;
            }
            else if (storm)
            {
                e.Strikes = 2;
                if (e.Completed % 4 == 1)
                {
                    e.Action = TurnAction.Guard;
                    e.Amount = e.MaxHp * 8 / 100;
                    e.Strikes = 1;
                }
            }
            else if (e.Elite || e.Boss)
            {
                e.Action = e.Completed % 3 == 1 ? TurnAction.Curse : TurnAction.Attack;
                e.Strikes = 2;
                if (e.Boss)
                {
                    VaryBoss(e);
                }
            }
            else if (e.Enhanced)
            {
                e.Ready = 1;
                e.Action = (TurnAction)Next(7);
                e.Amount = e.Action == TurnAction.Boost ? 5 : e.Attack;
                if (e.Action == TurnAction.Heavy)
                {
                    e.Ready = 2;
                    e.Amount *= 2;
                }
            }
        }

        private void Summon()
        {
            TurnEnemy owner = Enemies[0];
            owner.SummonLimit--;
            for (int slot = 1; slot <= 2; slot++)
            {
                if (slot < Enemies.Length && Enemies[slot].Alive)
                {
                    continue;
                }
                if (slot == Enemies.Length)
                {
                    Array.Resize(ref Enemies, slot + 1);
                }
                int hp = owner.MaxHp / 8;
                Enemies[slot] = new TurnEnemy
                {
                    Name = "소환병", Hp = hp, MaxHp = hp, BaseSpeed = 5,
                    Attack = owner.Attack / 2, Summon = true, Explosion = 3
                };
                Plan(slot);
                Emit(TurnEventKind.Intent, "소환", 0, slot);
            }
        }

        private static int Priority(TurnAction action)
        {
            switch (action)
            {
                case TurnAction.Heal: return 0;
                case TurnAction.Guard:
                case TurnAction.Boost: return 1;
                case TurnAction.Curse: return 2;
                case TurnAction.Summon: return 4;
                default: return 3;
            }
        }

        private static int Compare(TurnEnemy[] enemies, int i, int j)
        {
            int speed = enemies[j].Speed.CompareTo(enemies[i].Speed);
            int order = Priority(enemies[i].Action).CompareTo(Priority(enemies[j].Action));
            if (speed != 0)
            {
                return speed;
            }
            return order != 0 ? order : i.CompareTo(j);
        }

        internal static int Rank(TurnEnemy[] enemies, int i)
        {
            if (!enemies[i].Alive || enemies[i].Cancelled || enemies[i].Groggy > 0)
            {
                return 0;
            }
            int rank = 1;
            for (int j = 0; j < enemies.Length; j++)
            {
                TurnEnemy e = enemies[j];
                if (e.Alive && !e.Cancelled && e.Groggy == 0 && (e.Ready < enemies[i].Ready ||
                    (e.Ready == enemies[i].Ready && Compare(enemies, j, i) < 0)))
                {
                    rank++;
                }
            }
            return rank;
        }

        public int Order(int i) => Rank(Enemies, i);
        public int ExpectedDamage => Forecast(Enemies, Armor, Earth);

        internal static int Forecast(TurnEnemy[] enemies, int armor, int earth)
        {
            int physical = 0;
            int fixedDamage = 0;
            int boost = 0;
            for (int rank = 1; rank <= enemies.Length; rank++)
            {
                for (int i = 0; i < enemies.Length; i++)
                {
                    TurnEnemy e = enemies[i];
                    if (e.Ready != 1 || Rank(enemies, i) != rank)
                    {
                        continue;
                    }
                    switch (e.Action)
                    {
                        case TurnAction.Boost:
                            boost += e.Amount;
                            break;
                        case TurnAction.Fixed:
                            fixedDamage += e.Amount * e.Strikes;
                            break;
                        case TurnAction.Heavy:
                        case TurnAction.Attack:
                            // 폭발은 공격 강화를 받지 않는다.
                            int power = e.Damage + (e.Role == TurnRole.SparkSac ? 0 : boost);
                            // 대지 약화의 버림은 실제 피해처럼 타격마다 따로 한다.
                            int cut = e.Raging ? -earth : earth;
                            physical += Reduced(power + e.ChargeBonus, cut) + Reduced(power, cut) * (e.Strikes - 1);
                            break;
                    }
                }
            }
            return fixedDamage + Math.Max(0, physical - armor);
        }

        private void EnemyTurn()
        {
            EnemyTurns++;
            Moves = 0;
            AttackBoost = false;
            if (SealTurns > 0 && --SealTurns == 0)
            {
                Array.Clear(Sealed, 0, Sealed.Length);
            }
            MovePenalty = 0;
            List<int> due = new List<int>();
            for (int i = 0; i < Enemies.Length; i++)
            {
                TurnEnemy e = Enemies[i];
                // 그로기는 기절·빙결과 겹쳐도 적 턴마다 줄고, 예고와 남은 턴은 그대로 남는다.
                if (e.Alive && e.Groggy > 0)
                {
                    if (--e.Groggy == 0)
                    {
                        Emit(TurnEventKind.Intent, e.Intent, 0, i);
                    }
                    continue;
                }
                if (!e.Alive || e.Disabled)
                {
                    continue;
                }
                if (e.Ready == 1)
                {
                    due.Add(i);
                }
                else
                {
                    e.Ready--;
                }
            }
            due.Sort((i, j) => Compare(Enemies, i, j));
            int boost = 0;
            foreach (int i in due)
            {
                TurnEnemy e = Enemies[i];
                // 취소된 폭뢰낭은 새 예고를 세우지 않는다. 카운트를 처음부터 다시 세면 안 된다.
                if (e.Cancelled && e.Role == TurnRole.SparkSac)
                {
                    continue;
                }
                e.Ready = 0;
                if (!e.Cancelled)
                {
                    Emit(TurnEventKind.EnemyAction, e.Intent, 0, i);
                    Execute(i, ref boost);
                }
                protectedNow = false;
                e.Completed++;
                // 쓰러진 적도 저장 검사(Ready > 0)를 지켜야 하므로 예고는 세우되 알리지는 않는다.
                Plan(i);
                if (e.Alive)
                {
                    Emit(TurnEventKind.Intent, e.Intent, 0, i);
                }
                if (Hp == 0)
                {
                    ResolveOutcome();
                    return;
                }
            }
            ResetDefense();
            Turn++;
            Moves = Math.Max(1, 3 + Bonuses.ExtraMoves - MovePenalty);
            TickEffects();
            if (!ResolveOutcome())
            {
                RefreshBoard();
                Emit(TurnEventKind.EnemyEnd, "내 차례", Turn);
                ArmTrainingFever();
            }
        }

        private void Execute(int i, ref int boost)
        {
            TurnEnemy e = Enemies[i];
            switch (e.Action)
            {
                case TurnAction.Heal:
                    foreach (TurnEnemy ally in Enemies)
                    {
                        if (ally.Alive)
                        {
                            ally.Hp = Math.Min(ally.MaxHp, ally.Hp + e.Amount);
                        }
                    }
                    Emit(TurnEventKind.Heal, "회복", e.Amount, i);
                    break;
                case TurnAction.Guard:
                    if (e.Role != TurnRole.ShieldKeeper)
                    {
                        e.Shield += e.Amount;
                        break;
                    }
                    foreach (TurnEnemy ally in Enemies)
                    {
                        if (ally.Alive)
                        {
                            ally.Shield += ally.MaxHp / 10;
                        }
                    }
                    break;
                case TurnAction.Boost:
                    boost += e.Amount;
                    break;
                case TurnAction.Curse:
                    MovePenalty++;
                    Sealed[Next(Board.Length)] = true;
                    SealTurns = 1;
                    Emit(TurnEventKind.Status, "이동 감소 · 봉인");
                    break;
                case TurnAction.Summon:
                    Summon();
                    break;
                default:
                    bool fixedDamage = e.Action == TurnAction.Fixed;
                    bool burst = e.Role == TurnRole.SparkSac;
                    // 룬 반격으로 보스 단계가 넘어가 예고가 바뀌어도 이번 공격은 처음 값으로 끝낸다.
                    int strikes = e.Strikes;
                    int power = fixedDamage ? e.Amount : e.Damage + (burst ? 0 : boost);
                    int extra = fixedDamage ? 0 : e.ChargeBonus;
                    for (int hit = 0; hit < strikes && Hp > 0 && e.Alive; hit++)
                    {
                        Hurt(power + (hit == 0 ? extra : 0),
                            fixedDamage ? TurnEventKind.Fixed : TurnEventKind.Damage, e.Raging);
                        // 착용 화염 룬의 반격. 무기 타격이 아니라 적의 반격·가시를 부르지 않는다.
                        if (Bonuses.Counter > 0)
                        {
                            HitElement(i, Bonuses.Counter, Element.Fire);
                        }
                    }
                    if (e.AmmoBurn > 0 && !fixedDamage)
                    {
                        DrainAmmo(e.AmmoBurn);
                    }
                    if (burst && e.Alive)
                    {
                        Burst(i);
                    }
                    break;
            }
        }

        // 터진 폭뢰낭은 사라진다. 처치가 아니므로 자폭 피해는 따로 없다.
        private void Burst(int i)
        {
            Enemies[i].Hp = 0;
            if (Target == i)
            {
                Target = -1;
            }
            Emit(TurnEventKind.Death, "폭발", 0, i);
        }

        private void Cleanse()
        {
            // 2026-12-21 사용자 결정: FEVER 발동의 해제도 정화 포션처럼 줄어든 이동을 돌려준다.
            if (MovePenalty > 0)
            {
                Moves += Math.Min(MovePenalty, 2 + Bonuses.ExtraMoves);
            }
            MovePenalty = 0;
            SealTurns = 0;
            Array.Clear(Sealed, 0, Sealed.Length);
        }

        private void ResetDefense()
        {
            Earth = 0;
            AttackBoost = false;
            if (!Bonuses.KeepArmor)
            {
                Armor = 0;
            }
        }

        private void TickEffects()
        {
            for (int i = 0; i < Enemies.Length && Hp > 0; i++)
            {
                TurnEnemy e = Enemies[i];
                if (!e.Alive)
                {
                    continue;
                }
                bool stopped = e.Disabled;
                int damage = 0;
                int burn = 0;
                foreach (TurnEffect effect in e.Effects)
                {
                    if (effect.Type == TurnAilment.Burn)
                    {
                        burn += effect.Amount;
                    }
                    else if ((int)effect.Type <= (int)TurnAilment.Bleed)
                    {
                        damage += effect.Amount;
                    }
                    effect.Turns--;
                }
                e.Effects.RemoveAll(x => x.Turns == 0);
                // 화상은 화염 피해라 감소·면역을 따른다. 면역에 화상만 있으면 0 피해를 알린다.
                damage += Reduced(burn, e.FireCut);
                if (damage > 0)
                {
                    HitEnemy(i, damage, -1, true);
                }
                else if (burn > 0 && e.FireCut >= 100)
                {
                    HitElement(i, burn, Element.Fire, -1, true);
                }
                if (e.Alive && stopped && !e.Disabled)
                {
                    // 폭뢰낭은 남은 턴을 이어 센다.
                    if (e.Role == TurnRole.SparkSac)
                    {
                        e.Cancelled = false;
                    }
                    else
                    {
                        Plan(i);
                    }
                    Emit(TurnEventKind.Intent, e.Intent, 0, i);
                }
            }
        }
    }
}
