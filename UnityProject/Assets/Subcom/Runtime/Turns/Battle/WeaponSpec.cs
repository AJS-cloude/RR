using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>
    /// 무기 계열 하나의 전투 수치. 수치를 바꿀 때 이 표의 행만 고친다.
    /// 계열을 더하면 저장한 무기 번호(등급 × 12 + 계열)의 뜻이 밀리므로 번호 규칙과 저장 호환을 먼저 정한다.
    /// §04 요구량 외 수치와 무기별 배치는 전투 시간 검증용 시험값이다.
    /// </summary>
    public sealed class WeaponSpec
    {
        public readonly WeaponKind Kind;
        /// <summary>탄창. 0이면 탄약을 쓰지 않는 근접 무기다.</summary>
        public readonly int Magazine;
        /// <summary>한 번 공격에 쓰는 탄약이자 발수.</summary>
        public readonly int Cost;
        public readonly int Power;
        public readonly RuneShape Shape;
        public readonly TurnAim Aim;
        public TurnAim SkillAim { get; private set; }
        public TurnAilment WindAilment { get; private set; } = TurnAilment.Slow;
        public TurnAilment FireAilment { get; private set; } = TurnAilment.Burn;

        private WeaponSpec(WeaponKind kind, int magazine, int cost, int power, RuneShape shape, TurnAim aim)
        {
            Kind = kind;
            Magazine = magazine;
            Cost = cost;
            Power = power;
            Shape = shape;
            Aim = aim;
            SkillAim = aim;
        }

        // 저장한 무기 번호가 가리키므로 WeaponKind 순서를 지킨다.
        private static readonly WeaponSpec[] Table =
        {
            new(WeaponKind.Shotgun, 6, 2, 6, RuneShape.Square, TurnAim.Multi),
            new(WeaponKind.SubmachineGun, 15, 3, 4, RuneShape.Long, TurnAim.Single),
            new(WeaponKind.Pistol, 5, 1, 10, RuneShape.Four, TurnAim.Single),
            new(WeaponKind.AssaultRifle, 12, 3, 4, RuneShape.Four, TurnAim.Single),
            new(WeaponKind.SniperRifle, 3, 1, 17, RuneShape.Long, TurnAim.Single),
            new(WeaponKind.DoubleShotgun, 6, 3, 5, RuneShape.Square, TurnAim.Multi),
            new(WeaponKind.Carbine, 8, 2, 6, RuneShape.Tee, TurnAim.Single) { SkillAim = TurnAim.Support },
            new(WeaponKind.Sword, 0, 0, 8, RuneShape.Elbow, TurnAim.Single) { FireAilment = TurnAilment.Bleed },
            new(WeaponKind.Mace, 0, 0, 7, RuneShape.Square, TurnAim.Area),
            new(WeaponKind.Spear, 0, 0, 7, RuneShape.Elbow, TurnAim.Multi),
            new(WeaponKind.Bow, 4, 1, 12, RuneShape.Long, TurnAim.Single) { WindAilment = TurnAilment.Poison },
            new(WeaponKind.Staff, 3, 1, 6, RuneShape.Tee, TurnAim.Area)
        };

        public static int Count => Table.Length;

        public static WeaponSpec Of(int kind) => Table[kind];
    }
}
