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

        // RuneShape 순서의 스킬 요구량과 표시 이름.
        private static readonly int[] Points = { 0, 6, 5, 4, 3, 3 };
        private static readonly string[] Labels = { "직선 3", "직선 4", "2×2", "직선 5+", "T", "L" };

        public TurnWeapon(int code, Element element, int charge = 0)
        {
            Code = code;
            Element = element;
            Charge = charge;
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
        public int Required => Tier == 1 ? 0 : Points[(int)Shape];
        public TurnAim Aim => Spec.Aim;
        public TurnAim SkillAim => Spec.SkillAim;
    }
}
