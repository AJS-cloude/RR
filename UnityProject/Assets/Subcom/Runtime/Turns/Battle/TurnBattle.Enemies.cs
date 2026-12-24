using System;
using System.Collections.Generic;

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
        private void SpawnWave()
        {
            Target = -1;
            bool boss = Kind == TurnFight.Boss;
            bool elite = Kind == TurnFight.Elite;
            int count = 1;
            if (!boss && !elite)
            {
                bool pair = Kind == TurnFight.Normal && Floor <= 3 && GentleStart(Difficulty, Floor);
                count = TutorialStep >= 0 || pair ? 2 : 2 + Next(2);
            }
            Enemies = new TurnEnemy[count];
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
                }
                else if (TutorialStep >= 0)
                {
                    hp = 38;
                    e.Attack = 5;
                }
                else if (i == 2 || (Floor >= 3 && Next(4) == 0))
                {
                    e.Enhanced = true;
                    e.Name = "주술사";
                    e.BaseSpeed = 10;
                    e.Thorns = 1;
                    e.Explosion = 3;
                }
                hp = hp * (100 + Bonuses.EnemyHp) / 100;
                e.MaxHp = hp;
                e.Hp = hp;
                if (Traits > 0)
                {
                    AddSectionTrait(e);
                }
                Enemies[i] = e;
                Plan(i);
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
            if (e.SummonLimit > 0 && (e.Completed + 1) % e.SummonPeriod == 0 &&
                Array.FindAll(Enemies, x => x != null && x.Alive).Length < 3)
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
            else if (e.Elite || e.Boss)
            {
                e.Action = e.Completed % 3 == 1 ? TurnAction.Curse : TurnAction.Attack;
                e.Strikes = 2;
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
            if (!enemies[i].Alive || enemies[i].Cancelled)
            {
                return 0;
            }
            int rank = 1;
            for (int j = 0; j < enemies.Length; j++)
            {
                TurnEnemy e = enemies[j];
                if (e.Alive && !e.Cancelled && (e.Ready < enemies[i].Ready ||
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
                            physical += Reduced(e.Damage + boost, earth) * e.Strikes;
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
                e.Ready = 0;
                if (!e.Cancelled)
                {
                    Emit(TurnEventKind.EnemyAction, e.Intent, 0, i);
                    Execute(i, ref boost);
                }
                protectedNow = false;
                e.Completed++;
                Plan(i);
                Emit(TurnEventKind.Intent, e.Intent, 0, i);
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
                    e.Shield += e.Amount;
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
                    for (int hit = 0; hit < e.Strikes && Hp > 0; hit++)
                    {
                        Hurt(fixedDamage ? e.Amount : e.Damage + boost,
                            fixedDamage ? TurnEventKind.Fixed : TurnEventKind.Damage);
                    }
                    break;
            }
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
                foreach (TurnEffect effect in e.Effects)
                {
                    if ((int)effect.Type <= (int)TurnAilment.Bleed)
                    {
                        damage += effect.Amount;
                    }
                    effect.Turns--;
                }
                e.Effects.RemoveAll(x => x.Turns == 0);
                if (damage > 0)
                {
                    HitEnemy(i, damage, -1, true);
                }
                if (e.Alive && stopped && !e.Disabled)
                {
                    Plan(i);
                    Emit(TurnEventKind.Intent, e.Intent, 0, i);
                }
            }
        }
    }
}
