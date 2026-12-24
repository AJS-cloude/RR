using System;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public enum RuneShape { Three, Four, Square, Long, Tee, Elbow }
    public enum TurnAim { Support, Area, Multi, Single }

    [Serializable]
    public sealed class TurnWeapon
    {
        public int Code;
        public Element Element;
        public int Charge;
        public int Ammo;
        public bool Tuned;
        // 공격력 %에서 버린 나머지(1/100 단위). 100이 모이면 다음 타격에 피해 1을 더한다.
        public int Spare;

        // RuneShape 순서의 스킬 요구량과 표시 이름.
        private static readonly int[] Points = { 0, 6, 5, 4, 3, 3 };
        private static readonly string[] Labels = { "직선 3", "직선 4", "2×2", "직선 5+", "T", "L" };

        public TurnWeapon(int code, Element element, int charge = 0, bool tuned = false)
        {
            Code = code;
            Element = element;
            Charge = charge;
            Tuned = tuned;
            Ammo = Capacity;
        }

        public int Kind => Code % 12;
        public WeaponSpec Spec => WeaponSpec.Of(Kind);
        public int Tier => Code / 12 + 1;
        public string Name => Gear.Names[Code];
        public int Capacity => Spec.Magazine;
        public int Cost => Spec.Cost;
        public int Power => Spec.Power + (Tier - 1) * 2;
        public RuneShape Shape => Spec.Shape;
        public string ShapeName => Labels[(int)Shape];
        public int Required => Tier == 1 ? 0 : Points[(int)Shape] - (Tuned ? 1 : 0);
        public TurnAim Aim => Spec.Aim;
        public TurnAim SkillAim => Spec.SkillAim;

        /// <summary>스킬이 맞은 적에게 거는 상태 이상.</summary>
        public TurnAilment Ailment => Element switch
        {
            Element.Water => TurnAilment.Freeze,
            Element.Lightning => TurnAilment.Stun,
            Element.Wind => Spec.WindAilment,
            Element.Earth => TurnAilment.Weaken,
            _ => Spec.FireAilment
        };
        public int AilmentTurns => Tier - 1;
        // 카빈 스킬이 주는 방어도.
        public int Guard => Tier == 3 ? 16 : 10;

        // 화면마다 다르게 적지 않도록 전투가 쓰는 값으로 한 번만 만든다.
        public string AttackInfo => $"위력 {Power} · {Range}";
        public string AmmoInfo => Capacity == 0 ? "근접" : $"탄창 {Capacity}발";
        public string SkillInfo
        {
            get
            {
                if (Tier == 1)
                {
                    return "스킬 없음 · 속성에 따른 전투 차이 없음";
                }
                string effect = SkillAim == TurnAim.Support ? $"보호막 {Guard}" + (Tier == 3 ? " · 룬 1개 제거" : "") :
                    $"피해 {Tier}배 · {TurnEnemy.ConditionName(Ailment)} {AilmentTurns}턴";
                return $"{ShapeName} 모양 {Required}점 발동 · {effect}";
            }
        }

        private string Range => Aim switch
        {
            TurnAim.Area => "적 전체",
            TurnAim.Multi => "적 2명",
            _ => Cost > 1 ? $"적 1명에게 {Cost}회" : "적 1명"
        };
    }
}
