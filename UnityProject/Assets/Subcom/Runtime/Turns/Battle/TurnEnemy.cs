using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public enum TurnAction { Heal, Guard, Boost, Curse, Attack, Heavy, Fixed, Summon }
    public enum TurnAilment { Burn, Poison, Bleed, Stun, Freeze, Slow, Weaken }

    [Serializable]
    public sealed class TurnEffect
    {
        public TurnAilment Type;
        public int Amount;
        public int Turns;
        public int Stacks = 1;
    }

    [Serializable]
    public sealed class TurnEnemy
    {
        public string Name;
        public int Hp;
        public int MaxHp;
        public int BaseSpeed;
        public int Ready;
        public int Phase;
        public bool Boss;
        public bool Elite;
        public bool Summon;
        public bool Enhanced;
        public bool Cancelled;
        public bool Weakened;
        public int Completed;
        public int Attack;
        public int Amount;
        public int Strikes = 1;
        public int Shield;
        public int Counter;
        public int Thorns;
        public int Explosion;
        public int Reflection;
        public int Reduction;
        public int SummonLimit;
        public int SummonPeriod;
        public TurnAction Action;
        public int[] Resist = new int[7];
        public List<TurnEffect> Effects = new List<TurnEffect>();

        public bool Alive => Hp > 0;
        public int Speed => Math.Max(0, BaseSpeed - Penalty(TurnAilment.Slow));
        public bool Disabled => Effects.Exists(x => x.Type == TurnAilment.Freeze || x.Type == TurnAilment.Stun);
        public int Damage => Math.Max(0, Amount - Penalty(TurnAilment.Weaken)) / (Weakened ? 2 : 1);

        private static readonly string[] Actions = { "회복", "방어", "강화", "약화", "공격", "강타", "고정", "소환" };
        private static readonly string[] Conditions = { "화상", "중독", "출혈", "기절", "빙결", "둔화", "약화" };

        internal static string ConditionName(TurnAilment type) => Conditions[(int)type];

        internal TurnEnemy Snapshot()
        {
            TurnEnemy copy = (TurnEnemy)MemberwiseClone();
            copy.Effects = Effects.ConvertAll(x => new TurnEffect
            {
                Amount = x.Amount, Stacks = x.Stacks, Type = x.Type, Turns = x.Turns
            });
            return copy;
        }

        internal bool IsValid()
        {
            return Hp >= 0 && Hp <= MaxHp && MaxHp > 0 && Ready > 0 && Strikes > 0 &&
                !string.IsNullOrEmpty(Name) && Attack >= 0 && Amount >= 0 && Shield >= 0 &&
                SummonLimit >= 0 && (SummonLimit == 0 || SummonPeriod > 0) &&
                (Action != TurnAction.Summon || (SummonLimit > 0 && (Boss || Elite))) &&
                (uint)Action <= (uint)TurnAction.Summon && Resist != null && Resist.Length == 7 &&
                !Array.Exists(Resist, x => x < 0 || x > 100) && Effects != null &&
                !Effects.Exists(x => x == null || (uint)x.Type >= 7 || x.Turns < 1 || x.Stacks < 1);
        }

        private int Penalty(TurnAilment type)
        {
            return Effects.Find(x => x.Type == type)?.Amount ?? 0;
        }

        public string Intent
        {
            get
            {
                if (Cancelled || Disabled)
                {
                    return "취소됨";
                }
                string name = Actions[(int)Action];
                if (Action == TurnAction.Fixed)
                {
                    return name + " " + Amount;
                }
                if (Action != TurnAction.Attack && Action != TurnAction.Heavy)
                {
                    return name;
                }
                return (Weakened ? "약화됨 " : "") + name + " " + Damage + (Strikes > 1 ? "×" + Strikes : "");
            }
        }

        public string Details
        {
            get
            {
                string text = "속도 " + Speed;
                if (Thorns > 0)
                {
                    text += " · 피격 시 가시 " + Thorns;
                }
                if (Counter > 0)
                {
                    text += " · 행동 가능 시 반격 " + Counter;
                }
                if (Explosion > 0)
                {
                    text += " · 사망 시 자폭 " + Explosion;
                }
                if (Reflection > 0)
                {
                    text += " · 반사 " + Reflection + "%";
                }
                if (Reduction > 0)
                {
                    text += " · 피해 감소 " + Reduction + "%";
                }
                if (SummonLimit > 0)
                {
                    text += " · 소환 " + SummonPeriod + "행동마다 최대 " + SummonLimit + "회";
                }
                for (int i = 0; i < Resist.Length; i++)
                {
                    if (Resist[i] > 0)
                    {
                        text += " · " + Conditions[i] + (Resist[i] == 100 ? " 면역" : " 저항 " + Resist[i] + "%");
                    }
                }
                return text;
            }
        }

        public string Status
        {
            get
            {
                List<string> parts = new List<string>();
                if (Shield > 0)
                {
                    parts.Add("방어 " + Shield);
                }
                int poison = 0;
                int longest = 0;
                foreach (TurnEffect x in Effects)
                {
                    if (x.Type == TurnAilment.Poison)
                    {
                        poison++;
                        longest = Math.Max(longest, x.Turns);
                        continue;
                    }
                    parts.Add(Conditions[(int)x.Type] + (x.Stacks > 1 ? "×" + x.Stacks : "") + " " + x.Turns + "턴");
                }
                if (poison > 0)
                {
                    parts.Add("중독×" + poison + " " + longest + "턴");
                }
                return string.Join(" · ", parts);
            }
        }

        internal void Apply(TurnAilment type, int value, int turns, int roll)
        {
            int resistance = Resist[(int)type];
            bool stop = type == TurnAilment.Stun || type == TurnAilment.Freeze;
            if (resistance >= 100 || (stop && roll < resistance))
            {
                return;
            }
            value = Math.Max(1, value * (100 - resistance) / 100);
            if (stop)
            {
                Cancelled = true;
                Shield = 0;
            }
            TurnEffect effect = Effects.Find(x => x.Type == type);
            if (effect == null || type == TurnAilment.Poison)
            {
                Effects.Add(new TurnEffect { Type = type, Amount = value, Turns = turns });
                return;
            }
            if (type == TurnAilment.Burn || type == TurnAilment.Weaken)
            {
                effect.Amount += value;
                effect.Stacks++;
                if (type == TurnAilment.Weaken)
                {
                    effect.Amount = Math.Min(Attack, effect.Amount);
                }
            }
            if (type == TurnAilment.Bleed)
            {
                effect.Turns += turns;
                effect.Stacks++;
                return;
            }
            if (type == TurnAilment.Slow)
            {
                if (value < effect.Amount)
                {
                    return;
                }
                effect.Amount = value;
            }
            effect.Turns = turns;
        }
    }
}
