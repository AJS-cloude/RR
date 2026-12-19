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

        // §04 요구량 외 수치와 무기별 배치는 전투 시간 검증용 시험값이다.
        private static readonly int[] Magazines = { 6, 15, 5, 12, 3, 6, 8, 0, 0, 0, 4, 3 };
        private static readonly int[] Costs = { 2, 3, 1, 3, 1, 3, 2, 0, 0, 0, 1, 1 };
        private static readonly int[] Powers = { 6, 4, 10, 4, 17, 5, 6, 8, 7, 7, 12, 6 };
        private static readonly RuneShape[] Shapes =
        {
            RuneShape.Square, RuneShape.Long, RuneShape.Four, RuneShape.Four,
            RuneShape.Long, RuneShape.Square, RuneShape.Tee, RuneShape.Elbow,
            RuneShape.Square, RuneShape.Elbow, RuneShape.Long, RuneShape.Tee
        };
        private static readonly int[] Points = { 0, 6, 5, 4, 3, 3 };
        private static readonly string[] Labels = { "직선 3", "직선 4", "2×2", "직선 5+", "T", "L" };
        private static readonly TurnAim[] Aims =
        {
            TurnAim.Multi, TurnAim.Single, TurnAim.Single, TurnAim.Single,
            TurnAim.Single, TurnAim.Multi, TurnAim.Single, TurnAim.Single,
            TurnAim.Area, TurnAim.Multi, TurnAim.Single, TurnAim.Area
        };

        public TurnWeapon(int code, Element element, int charge = 0)
        {
            Code = code;
            Element = element;
            Charge = charge;
            Ammo = Capacity;
        }

        public int Kind => Code % 12;
        public int Tier => Code / 12 + 1;
        public string Name => Gear.Names[Code];
        public int Capacity => Magazines[Kind];
        public int Cost => Costs[Kind];
        public int Power => Powers[Kind] + (Tier - 1) * 2;
        public RuneShape Shape => Shapes[Kind];
        public string ShapeName => Labels[(int)Shape];
        public int Required => Tier == 1 ? 0 : Points[(int)Shape];
        public TurnAim Aim => Aims[Kind];
        public TurnAim SkillAim => Kind == 6 ? TurnAim.Support : Aim;
    }
}
