using System;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class TurnBattle
    {
        private int PickEnemy(int exclude = -1)
        {
            if (Target >= 0 && Target != exclude && Enemies[Target].Alive)
            {
                return Target;
            }
            int count = 0;
            int result = -1;
            for (int i = 0; i < Enemies.Length; i++)
            {
                if (i != exclude && Enemies[i].Alive && Next(++count) == 0)
                {
                    result = i;
                }
            }
            return result;
        }

        private void FireWeapons(TurnBoard puzzle, bool direct)
        {
            foreach (TurnWeapon w in Weapons)
            {
                if (w.Tier == 1)
                {
                    continue;
                }
                for (int i = 0; i < puzzle.Shapes.Count; i++)
                {
                    if (w.Shape == puzzle.Shapes[i])
                    {
                        w.Charge += w.Element == puzzle.Elements[i] ? 2 : 1;
                    }
                }
            }
            for (int phase = 0; phase <= (int)TurnAim.Single && Hp > 0; phase++)
            {
                for (int i = 0; i < Weapons.Length && Hp > 0; i++)
                {
                    TurnWeapon w = Weapons[i];
                    if (w.Required > 0 && (int)w.SkillAim == phase)
                    {
                        while (w.Charge >= w.Required && Hp > 0)
                        {
                            w.Charge -= w.Required;
                            if (w.SkillAim == TurnAim.Support)
                            {
                                Support(i, puzzle);
                            }
                            else
                            {
                                Shoot(i, true);
                            }
                        }
                    }
                }
                if (!direct)
                {
                    continue;
                }
                for (int i = 0; i < Weapons.Length && Hp > 0; i++)
                {
                    if ((int)Weapons[i].Aim == phase)
                    {
                        Shoot(i, false);
                    }
                }
            }
        }

        private void Support(int slot, TurnBoard puzzle)
        {
            int guard = Weapons[slot].Tier == 3 ? 16 : 10;
            Armor += guard;
            TurnEvent item = Emit(TurnEventKind.Skill, "보호막", guard, -1, slot);
            if (Weapons[slot].Tier == 3 && puzzle.Removed.Count < Board.Length)
            {
                // 스킬로 없앤 칸은 이미 끝난 매치 정산에 섞지 않고 낙하에만 참여한다.
                int index = Next(Board.Length);
                while (puzzle.Removed.Contains(index))
                {
                    index = (index + 1) % Board.Length;
                }
                puzzle.Removed.Add(index);
                item.Cells = new[] { index };
            }
        }

        private void Shoot(int slot, bool skill)
        {
            TurnWeapon w = Weapons[slot];
            if (!skill && w.Capacity > 0 && w.Ammo == 0)
            {
                return;
            }
            TurnAim aim = skill ? w.SkillAim : w.Aim;
            int first = PickEnemy();
            if (first < 0)
            {
                return;
            }
            int shots = Math.Max(1, w.Cost);
            if (!skill && w.Capacity > 0)
            {
                int cost = InFever ? (w.Cost + 1) / 2 : w.Cost;
                int spent = Math.Min(cost, w.Ammo);
                w.Ammo -= spent;
                shots = spent == cost ? w.Cost : spent;
            }
            int damage = w.Power * (100 + Bonuses.AttackPercent + (AttackBoost ? 30 : 0)) / 100;
            if (skill)
            {
                damage *= w.Tier;
            }
            Emit(skill ? TurnEventKind.Skill : TurnEventKind.Basic, w.Name, shots, first, slot);
            if (aim == TurnAim.Area)
            {
                for (int i = 0; i < Enemies.Length && Hp > 0; i++)
                {
                    WeaponHit(i, damage, slot, skill);
                }
                return;
            }
            if (aim == TurnAim.Multi)
            {
                WeaponHit(first, damage, slot, skill);
                if (Hp > 0 && (shots >= 2 || w.Cost == 0))
                {
                    WeaponHit(PickEnemy(first), damage, slot, skill);
                }
                return;
            }
            for (int n = 0; n < shots && first >= 0 && Hp > 0; n++)
            {
                if (!Enemies[first].Alive)
                {
                    first = PickEnemy();
                }
                WeaponHit(first, damage, slot, skill);
            }
        }

        private void WeaponHit(int i, int amount, int slot, bool skill)
        {
            if (i < 0 || !Enemies[i].Alive)
            {
                return;
            }
            TurnWeapon w = Weapons[slot];
            if (skill && (w.Element == Element.Water || w.Element == Element.Lightning))
            {
                Inflict(i, w);
            }
            HitEnemy(i, amount, slot);
            if (skill && Enemies[i].Alive && Hp > 0 && w.Element != Element.Water && w.Element != Element.Lightning)
            {
                Inflict(i, w);
            }
        }

        private void Inflict(int i, TurnWeapon w)
        {
            TurnEnemy e = Enemies[i];
            TurnAilment type;
            switch (w.Element)
            {
                case Element.Water: type = TurnAilment.Freeze; break;
                case Element.Lightning: type = TurnAilment.Stun; break;
                case Element.Wind: type = w.Spec.WindAilment; break;
                case Element.Earth: type = TurnAilment.Weaken; break;
                default: type = w.Spec.FireAilment; break;
            }
            e.Apply(type, w.Tier * 2, w.Tier - 1, Next(100));
            Emit(TurnEventKind.Status, e.Status, 0, i);
        }

        private void HitEnemy(int i, int damage, int slot = -1, bool ongoing = false)
        {
            if (i < 0 || !Enemies[i].Alive || Hp == 0)
            {
                return;
            }
            TurnEnemy e = Enemies[i];
            damage = Reduced(damage, e.Reduction);
            int absorbed = Math.Min(e.Shield, damage);
            e.Shield -= absorbed;
            damage = Math.Min(e.Hp, damage - absorbed);
            e.Hp -= damage;
            if (!ongoing)
            {
                Hits++;
                TotalDamage += damage;
            }
            DamageId++;
            if (!e.Alive && Target == i)
            {
                Target = -1;
            }
            Emit(TurnEventKind.Hit, ongoing ? "지속 피해" : "타격", damage, i, slot);
            if (!e.Alive)
            {
                Kill(i);
                return;
            }
            if (e.Boss)
            {
                int percent = 100 * e.Hp / e.MaxHp;
                int phase = percent <= 33 ? 3 : 2;
                if (percent <= 66 && phase > e.Phase)
                {
                    e.Phase = phase;
                    // 시험 정책: 새 외형과 함께 구간 첫 예고로 교체한다.
                    if (!e.Disabled)
                    {
                        Plan(i);
                    }
                    Emit(TurnEventKind.Phase, "보스 " + phase + "단계", phase, i);
                }
            }
            if (slot >= 0)
            {
                if (!e.Disabled)
                {
                    Hurt(e.Counter, TurnEventKind.Counter);
                }
                Hurt(e.Thorns, TurnEventKind.Thorns);
                Hurt(damage * e.Reflection / 100, TurnEventKind.Thorns);
            }
        }

        private void Kill(int i)
        {
            TurnEnemy e = Enemies[i];
            if (e.Boss || e.Elite)
            {
                for (int j = 1; j < Enemies.Length; j++)
                {
                    if (Enemies[j].Summon && Enemies[j].Alive)
                    {
                        Enemies[j].Hp = 0;
                        Enemies[j].Cancelled = true;
                        if (Target == j)
                        {
                            Target = -1;
                        }
                        Emit(TurnEventKind.Death, "소환 해제", 0, j);
                    }
                }
            }
            Emit(TurnEventKind.Death, "처치", 0, i);
            Hurt(e.Explosion, TurnEventKind.Blast);
        }

        private static int Reduced(int value, int percent)
        {
            return value * (100 - percent) / 100;
        }

        private void Hurt(int value, TurnEventKind source)
        {
            if (value <= 0 || Hp <= 0 || protectedNow)
            {
                return;
            }
            if (source == TurnEventKind.Damage || source == TurnEventKind.Counter)
            {
                value = Reduced(value, Earth);
            }
            if (source != TurnEventKind.Fixed && Armor > 0)
            {
                int absorbed = Math.Min(Armor, value);
                value -= absorbed;
                Armor -= absorbed;
                Emit(TurnEventKind.Absorb, "방어 흡수", absorbed);
            }
            Hp = Math.Max(0, Hp - value);
            DamageId++;
            Emit(source, DamageLabel(source), value);
            if (Hp == 0 && (Bonuses.ConsumableRevives > 0 || Bonuses.PermanentRevives > 0))
            {
                if (Bonuses.ConsumableRevives > 0)
                {
                    Bonuses.ConsumableRevives--;
                }
                else
                {
                    Bonuses.PermanentRevives--;
                }
                Hp = 1;
                protectedNow = true;
                Emit(TurnEventKind.Revive, "부활 · 행동 종료까지 보호", 1);
            }
        }

        private static string DamageLabel(TurnEventKind source)
        {
            switch (source)
            {
                case TurnEventKind.Fixed: return "고정 피해";
                case TurnEventKind.Thorns: return "가시";
                case TurnEventKind.Counter: return "반격";
                case TurnEventKind.Blast: return "자폭";
                default: return "피해";
            }
        }

        private bool ResolveOutcome()
        {
            protectedNow = false;
            if (Hp > 0 && Array.Exists(Enemies, e => e.Alive))
            {
                return false;
            }
            if (InFever && Hp > 0)
            {
                FinishFever();
            }
            if (Hp > 0 && Wave < Waves)
            {
                ResetDefense();
                Wave++;
                Turn++;
                // 2026-12-21 사용자 결정: 새 웨이브도 평소 턴처럼 추가 행동을 바로 더한다.
                Moves = 3 + Bonuses.ExtraMoves;
                MovePenalty = 0;
                SpawnWave();
                RefreshBoard();
                Emit(TurnEventKind.Wave, "웨이브 " + Wave, Wave);
                return true;
            }
            Won = Hp > 0;
            Lost = !Won;
            FeverSeconds = 0;
            foreach (TurnWeapon w in Weapons)
            {
                // 처리 도중 사망하면 발사하지 못한 충전이 남는다. 저장 검증 범위 안으로 줄인다.
                w.Charge = Math.Min(Math.Min(w.Charge, Bonuses.SkillKeep), Math.Max(0, w.Required - 1));
            }
            Emit(Won ? TurnEventKind.Win : TurnEventKind.Lose, Won ? "승리" : "패배");
            return true;
        }
    }
}
