using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public enum TurnAction { Heal, Guard, Boost, Curse, Attack, Heavy, Fixed, Summon }
    public enum TurnAilment { Burn, Poison, Bleed, Stun, Freeze, Slow, Weaken }
    // 저장하는 값이므로 순서를 바꾸지 않고 뒤에만 더한다. 0은 역할 없는 적이다.
    // RockFist까지는 일반, Lancer·Captain은 준정예, StormShield는 보스, 나머지 ThunderArcher부터는 정예다.
    public enum TurnRole
    {
        None, ShieldKeeper, Drummer, MirrorJelly, SparkSac, RockFist, Lancer, Captain,
        ThunderArcher, Lighthouse, DrumMerchant, MossTree, Jailer, StormShield,
        LightningKnight, AshGiant, RageGeneral
    }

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
        // 속성 피해 감소율(100은 면역)과 특수 능력. 생길 때 정하므로 이전에 저장한 전투는 모두 0이다.
        public int FireCut;
        public int LightningCut;
        /// <summary>공격할 때 모든 무기의 탄을 용량의 이 비율만큼 줄인다.</summary>
        public int AmmoBurn;
        /// <summary>약화를 걸면 공격이 줄지 않고 같은 만큼 늘어난다.</summary>
        public bool Raging;
        // 번개 타격을 LightningBreak번 받으면 번개 면역이 풀리고 그로기가 된다. 0은 풀리지 않는 적(이전 저장 포함)이다.
        public int LightningBreak;
        public int LightningHits;
        /// <summary>행동하지 않고 준비 턴이 멈춰 있는 남은 적 턴 수.</summary>
        public int Groggy;
        public const int GroggyTurns = 2;
        public int SummonLimit;
        public int SummonPeriod;
        public TurnAction Action;
        public TurnRole Role;
        public int[] Resist = new int[7];
        public List<TurnEffect> Effects = new List<TurnEffect>();

        public bool Alive => Hp > 0;
        public bool SemiElite => Role == TurnRole.Lancer || Role == TurnRole.Captain;
        /// <summary>북채장수의 3연타에서 첫 타에만 더하는 강화. 총합은 공격력의 4배다.</summary>
        public int ChargeBonus => Role == TurnRole.DrumMerchant && Action == TurnAction.Attack ? Attack : 0;
        public int Speed => Math.Max(0, BaseSpeed - Penalty(TurnAilment.Slow));
        public bool Disabled => Effects.Exists(x => x.Type == TurnAilment.Freeze || x.Type == TurnAilment.Stun);
        public int Damage => Math.Max(0, Amount + (Raging ? 1 : -1) * Penalty(TurnAilment.Weaken)) / (Weakened ? 2 : 1);
        public int Cut(Element element) =>
            element == Element.Fire ? FireCut : element == Element.Lightning ? LightningCut : 0;
        // 원소 갑옷(시험값): 피뢰기사와 잿불거인은 약점 룬이 없는 무기의 피해를 줄인다.
        public const int ArmorPercent = 25;
        public Element? Weakness => Role == TurnRole.LightningKnight ? Element.Earth :
            Role == TurnRole.AshGiant ? Element.Water : (Element?)null;
        public int ArmorCut(TurnWeapon w) => Weakness is Element weak && !w.Has(weak) ? ArmorPercent : 0;

        /// <summary>적 위에 붙이는 짧은 표시. 해당하는 능력이 없으면 빈 문자열이다.</summary>
        public string Ward
        {
            get
            {
                if (FireCut >= 100)
                {
                    return "화염 면역";
                }
                string fire = FireCut > 0 ? "·화염 -" + FireCut + "%" : "";
                if (Groggy > 0)
                {
                    return "그로기 " + Groggy + "턴" + fire;
                }
                if (LightningCut >= 100)
                {
                    return (LightningBreak > 0 ? "번개 " + LightningHits + "/" + LightningBreak : "번개 면역") + fire;
                }
                if (FireCut > 0)
                {
                    return "화염 -" + FireCut + "%";
                }
                return Raging ? "약화 역효과" : "";
            }
        }

        private static readonly string[] Actions = { "회복", "방어", "강화", "약화", "공격", "강타", "고정", "소환" };
        private static readonly string[] Conditions = { "화상", "중독", "출혈", "기절", "빙결", "둔화", "약화" };
        // RockFist부터의 설명. 반격과 소환은 아래의 공통 문구가 말한다.
        private static readonly string[] RoleNotes =
        {
            " · 세 턴마다 강타",
            "",
            "",
            " · 고정 피해와 공격을 번갈아 함",
            " · 방어(최대 HP 15%)와 강타를 번갈아 함",
            " · 힘을 모은 다음 차례에 세 번 공격하고 첫 타에 강화를 더함",
            " · 회복(최대 HP 10%)과 공격을 번갈아 함",
            " · 이동 감소·봉인과 두 번 공격을 번갈아 함",
            " · 방어(최대 HP 8%)를 섞고 강타를 씀",
            " · 매 차례 두 번 공격",
            " · 매 차례 두 번 공격",
            " · 매 차례 두 번 공격"
        };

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
                (Action != TurnAction.Summon || (SummonLimit > 0 && (Boss || Elite || Role == TurnRole.Captain))) &&
                (uint)Action <= (uint)TurnAction.Summon && Resist != null && Resist.Length == 7 &&
                !Array.Exists(Resist, x => x < 0 || x > 100) && Effects != null &&
                (uint)FireCut <= 100 && (uint)LightningCut <= 100 && (uint)AmmoBurn <= 100 &&
                LightningBreak >= 0 && LightningHits >= 0 && LightningHits <= LightningBreak &&
                (uint)Groggy <= GroggyTurns &&
                (uint)Role <= (uint)TurnRole.RageGeneral && ValidRole() &&
                !Effects.Exists(x => x == null || (uint)x.Type >= 7 || x.Turns < 1 || x.Stacks < 1);
        }

        // 역할마다 설 수 있는 격이 정해져 있다.
        private bool ValidRole()
        {
            if (Role == TurnRole.None)
            {
                return true;
            }
            if (Summon || Enhanced)
            {
                return false;
            }
            if (Role == TurnRole.StormShield)
            {
                return Boss && !Elite;
            }
            return !Boss && Elite == (Role >= TurnRole.ThunderArcher);
        }

        private int Penalty(TurnAilment type)
        {
            return Effects.Find(x => x.Type == type)?.Amount ?? 0;
        }

        public string Intent
        {
            get
            {
                if (Groggy > 0)
                {
                    return "그로기";
                }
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
                if (Role == TurnRole.SparkSac)
                {
                    return "폭발 " + Damage;
                }
                return (Weakened ? "약화됨 " : "") + name + " " + Damage + (Strikes > 1 ? "×" + Strikes : "") +
                    (ChargeBonus > 0 ? " +" + ChargeBonus : "");
            }
        }

        public string Details
        {
            get
            {
                string text = "속도 " + Speed;
                if (Role == TurnRole.ShieldKeeper)
                {
                    text += " · 전원 방어(최대 HP 10%)와 공격을 번갈아 함";
                }
                else if (Role == TurnRole.Drummer)
                {
                    text += " · 아군 공격 강화와 공격을 번갈아 함";
                }
                else if (Role == TurnRole.SparkSac)
                {
                    text += " · 남은 턴이 끝나면 폭발하고 사라짐 · 먼저 처치하면 피해 없음";
                }
                else if (Role >= TurnRole.RockFist)
                {
                    text += RoleNotes[Role - TurnRole.RockFist];
                }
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
                if (LightningCut > 0)
                {
                    text += LightningCut >= 100 ? " · 번개 피해 면역" : " · 번개 피해 " + LightningCut + "% 감소";
                }
                if (LightningBreak > 0)
                {
                    text += LightningCut >= 100 ?
                        " · 번개를 " + LightningBreak + "번 받으면 면역이 풀리고 " + GroggyTurns + "턴 그로기(" +
                        LightningHits + "/" + LightningBreak + ")" : " · 번개 면역 해제";
                }
                if (Groggy > 0)
                {
                    text += " · 그로기 " + Groggy + "턴: 행동하지 않음";
                }
                if (FireCut > 0)
                {
                    text += FireCut >= 100 ? " · 화염 피해 면역(화상 포함)" : " · 화염 피해 " + FireCut + "% 감소";
                }
                if (Raging)
                {
                    text += " · 약화를 걸면 공격이 오히려 세짐";
                }
                if (Weakness.HasValue)
                {
                    text += " · 무기 피해 " + ArmorPercent + "% 감소(" +
                        (Weakness == Element.Earth ? "대지" : "물") + " 룬 무기는 감소 없음)";
                }
                if (AmmoBurn > 0)
                {
                    text += " · 공격할 때 모든 무기 탄 " + AmmoBurn + "% 감소";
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
