using System;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class TurnBattle
    {
        // 지정이 없는 교환에서 뽑아 둔 표적. 교환마다 새로 뽑으며 저장하지 않는다.
        [NonSerialized] private int focus;

        /// <summary>
        /// 살아 있는 지정 적이 먼저다. 없으면 교환에서 처음 필요할 때 뽑은 적을 쓰러질 때까지 노린다.
        /// exclude를 주면 다중 공격의 둘째 표적이며 뽑아 둔 표적을 바꾸지 않는다.
        /// </summary>
        private int PickEnemy(int exclude = -1)
        {
            if (Target >= 0 && Target != exclude && Enemies[Target].Alive)
            {
                return Target;
            }
            if (exclude >= 0)
            {
                return RandomEnemy(exclude);
            }
            if (focus < 0 || !Enemies[focus].Alive)
            {
                focus = RandomEnemy(-1);
            }
            return focus;
        }

        // 광역 공격의 연출 기준점. 전원을 때리므로 표적을 뽑지 않는다.
        private int AreaAnchor() => Target >= 0 && Enemies[Target].Alive ? Target : Array.FindIndex(Enemies, e => e.Alive);

        private int RandomEnemy(int exclude)
        {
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

        private void ChargeWeapons(TurnBoard puzzle)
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
                        w.Charge += w.TileCharge(puzzle.Elements[i]);
                    }
                }
            }
        }

        // 찬 스킬과, direct면 기본 공격을 종류 순서대로 낸다. puzzle이 없으면 판을 바꾸지 않는다.
        private void FireWeapons(bool direct, TurnBoard puzzle)
        {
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
            int guard = Weapons[slot].Guard;
            Armor += guard;
            TurnEvent item = Emit(TurnEventKind.Skill, "보호막", guard, -1, slot);
            if (puzzle != null && Weapons[slot].Tier == 3 && puzzle.Removed.Count < Board.Length)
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

        /// <summary>지금 한 번 공격할 때 쓰는 탄약. FEVER에서는 절반(올림)이다.</summary>
        public int AmmoCost(TurnWeapon w) => InFever || releasing ? (w.Cost + 1) / 2 : w.Cost;

        private void Shoot(int slot, bool skill)
        {
            TurnWeapon w = Weapons[slot];
            if (!skill && w.Capacity > 0 && w.Ammo == 0)
            {
                return;
            }
            TurnAim aim = skill ? w.SkillAim : w.Aim;
            int first = aim == TurnAim.Area ? AreaAnchor() : PickEnemy();
            if (first < 0)
            {
                return;
            }
            int shots = Math.Max(1, w.Cost);
            if (!skill && w.Capacity > 0)
            {
                int cost = AmmoCost(w);
                int spent = Math.Min(cost, w.Ammo);
                w.Ammo -= spent;
                shots = spent == cost ? w.Cost : spent;
            }
            // 피해는 1/100 단위로 계산해 버림이 무기별로 누적되게 한다.
            int raw = w.Power * (100 + Bonuses.AttackPercent + (AttackBoost ? 30 : 0) + w.Pair);
            if (skill)
            {
                raw = raw * w.Tier * (100 + Bonuses.SkillPercent) / 100;
            }
            Emit(skill ? TurnEventKind.Skill : TurnEventKind.Basic, w.Name, shots, first, slot);
            // 이번 공격에 이미 맞은 적. 룬의 추가 피해·상태 이상·해제 횟수는 적마다 첫 타격에만 든다.
            int struck = 0;
            if (aim == TurnAim.Area)
            {
                for (int i = 0; i < Enemies.Length && Hp > 0; i++)
                {
                    WeaponHit(i, raw, slot, skill, 1, ref struck);
                }
                return;
            }
            if (aim == TurnAim.Multi)
            {
                WeaponHit(first, raw, slot, skill, 1, ref struck);
                if (Hp > 0 && (shots >= 2 || w.Cost == 0))
                {
                    WeaponHit(PickEnemy(first), raw, slot, skill, 1, ref struck);
                }
                return;
            }
            for (int n = 0; n < shots && first >= 0 && Hp > 0; n++)
            {
                if (!Enemies[first].Alive)
                {
                    first = PickEnemy();
                }
                WeaponHit(first, raw, slot, skill, shots - n, ref struck);
            }
        }

        // hits는 이번 공격이 이 적에게 줄 남은 타격 수다. 룬 추가 피해의 기준이 된다.
        private void WeaponHit(int i, int raw, int slot, bool skill, int hits, ref int struck)
        {
            if (i < 0 || !Enemies[i].Alive)
            {
                return;
            }
            TurnWeapon w = Weapons[slot];
            TurnEnemy e = Enemies[i];
            bool opening = (struck & 1 << i) == 0;
            struck |= 1 << i;
            long damage = raw;
            if (opening)
            {
                damage += RuneDamage(w, e, (long)raw * hits);
            }
            // 원소 갑옷은 무기 피해만 줄인다.
            damage = damage * (100 - e.ArmorCut(w)) / 100 + w.Spare;
            w.Spare = (int)(damage % 100);

            bool afflicts = opening && skill && w.MainRune > 0 && Hp > 0;
            // 기절·빙결은 타격 전에 걸어 그 타격의 반격을 막는다.
            bool early = afflicts && (w.Main == Element.Water || w.Main == Element.Lightning);
            if (early)
            {
                Inflict(i, w);
            }
            bool counted = opening && Hp > 0 && e.LightningCut >= 100 && e.LightningBreak > 0 &&
                w.Has(Element.Lightning);
            if (counted)
            {
                e.LightningHits++;
            }
            HitEnemy(i, (int)(damage / 100), slot);
            if (counted)
            {
                BreakWard(i);
            }
            if (afflicts && !early && e.Alive && Hp > 0)
            {
                Inflict(i, w);
            }
        }

        // 원소 추가 피해(1/100 단위). 감소·면역은 추가분에만 적용하고 짝과 합쳐 상한을 넘지 않는다.
        private static long RuneDamage(TurnWeapon w, TurnEnemy e, long basis)
        {
            if (w.Extra == null)
            {
                return 0;
            }
            long added = 0;
            int sum = 0;
            for (int i = 0; i < w.Extra.Length; i++)
            {
                sum += w.Extra[i];
                added += basis * w.Extra[i] * (100 - e.Cut((Element)i)) / 10000;
            }
            int room = RuneWeaponBonus.PercentLimit - w.Pair;
            return sum > room ? added * room / sum : added;
        }

        private void Inflict(int i, TurnWeapon w)
        {
            TurnEnemy e = Enemies[i];
            e.Apply(w.Ailment, w.Tier * 2, w.AilmentTurns, Next(100));
            Emit(TurnEventKind.Status, e.Status, 0, i);
        }

        // 다음 HitEnemy가 속성 면역에 막힌 타격이다. 바로 쓰고 지우며 저장하지 않는다.
        [NonSerialized] private bool warded;

        // 타일과 지속 피해에 원소 감소와 면역을 적용해 때린다. 면역이면 0 피해의 Hit을 "면역"으로 알린다.
        private void HitElement(int i, int damage, Element element, int slot = -1, bool ongoing = false)
        {
            if (i < 0 || !Enemies[i].Alive || Hp == 0)
            {
                return;
            }
            TurnEnemy e = Enemies[i];
            int cut = e.Cut(element);
            warded = cut >= 100;
            bool counted = element == Element.Lightning && cut >= 100 && e.LightningBreak > 0;
            if (counted)
            {
                e.LightningHits++;
            }
            HitEnemy(i, Reduced(damage, cut), slot, ongoing);
            // 횟수를 채운 타격까지는 면역에 막히고 다음 타격부터 들어간다.
            if (counted)
            {
                BreakWard(i);
            }
        }

        private void BreakWard(int i)
        {
            TurnEnemy e = Enemies[i];
            if (e.Alive && e.LightningHits >= e.LightningBreak)
            {
                e.LightningCut = 0;
                e.Groggy = TurnEnemy.GroggyTurns;
                e.Shield = 0;
                Emit(TurnEventKind.Status, "면역 해제 · 그로기", 0, i);
            }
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
            // 훈련의 적은 FEVER 일괄 공격 전에는 쓰러지지 않는다.
            if (Training && !releasing)
            {
                damage = Math.Min(damage, e.Hp - 1);
            }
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
            string label = warded ? "면역" : ongoing ? "지속 피해" : "타격";
            warded = false;
            Emit(TurnEventKind.Hit, label, damage, i, slot);
            if (!e.Alive)
            {
                Kill(i);
                return;
            }
            // 단계를 넘긴 타격은 넘기기 전의 반사를 따른다.
            int reflection = e.Reflection;
            if (e.Boss)
            {
                int percent = 100 * e.Hp / e.MaxHp;
                int phase = percent <= 33 ? 3 : 2;
                if (percent <= 66 && phase > e.Phase)
                {
                    e.Phase = phase;
                    // 시험값(2026-12-28 승인): 30층 보스는 2단계부터 반사한다.
                    if (Traits >= 2 && (Floor - 1) / Voyage.SectionFloors == 2)
                    {
                        e.Reflection = 10;
                    }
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
                Hurt(damage * reflection / 100, TurnEventKind.Thorns);
            }
        }

        private void Kill(int i)
        {
            TurnEnemy e = Enemies[i];
            if (e.Boss || e.Elite || e.Role == TurnRole.Captain)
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

        // raging이면 대지 약화가 피해를 같은 비율로 늘린다(Forecast와 같은 계산).
        private void Hurt(int value, TurnEventKind source, bool raging = false)
        {
            if (value <= 0 || Hp <= 0 || protectedNow)
            {
                return;
            }
            if (source == TurnEventKind.Damage || source == TurnEventKind.Counter)
            {
                value = Reduced(value, raging ? -Earth : Earth);
            }
            if (source != TurnEventKind.Fixed && Armor > 0)
            {
                int absorbed = Math.Min(Armor, value);
                value -= absorbed;
                Armor -= absorbed;
                Emit(TurnEventKind.Absorb, "방어 흡수", absorbed);
            }
            // 훈련에서는 지지 않는다.
            if (Training)
            {
                value = Math.Min(value, Hp - 1);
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
