using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>
    /// 무기 계열 하나의 공격 연출. 계열별 모션을 바꿀 때 이 표의 행만 고친다.
    /// 피해, 발수, 순서는 모델이 정하며 여기서 바꾸지 않는다.
    /// </summary>
    public sealed class AttackMotion
    {
        // 보조 무기(2~6번 칸)의 동작 길이와 타격 시각(초).
        public const float AssistSeconds = 0.34f;
        public const float AssistHit = 0.14f;
        public const float AssistFlight = 0.1f;
        // 대표 무기의 투사체가 나는 시간과 도착 뒤 남는 시간(초).
        public const float HeroFlight = 1 / 24f;
        public const float ShotLinger = 0.085f;

        public readonly WeaponKind Kind;
        /// <summary>모션 라이브러리의 Hero/{모델}/ 아래 클립 이름.</summary>
        public readonly string Clip;
        /// <summary>표적 앞까지 달려가 때린다.</summary>
        public readonly bool Lunge;
        /// <summary>총구 섬광과 투사체를 그린다.</summary>
        public readonly bool Projectile;
        /// <summary>발사 순간 갑옷이 뒤로 밀린다.</summary>
        public readonly bool Recoil;

        private AttackMotion(WeaponKind kind, string clip, bool lunge, bool projectile, bool recoil)
        {
            Kind = kind;
            Clip = clip;
            Lunge = lunge;
            Projectile = projectile;
            Recoil = recoil;
        }

        /// <summary>휘두르는 전신 동작이면 갑옷이 그 자세를 따른다.</summary>
        public bool Swing => Clip == SwingClip;

        private const string SwingClip = "Swing";
        private const string ShotClip = "Shot1";

        private static AttackMotion Gun(WeaponKind kind) => new(kind, ShotClip, false, true, true);
        private static AttackMotion Melee(WeaponKind kind) => new(kind, SwingClip, true, false, false);

        // WeaponKind 순서를 지킨다.
        private static readonly AttackMotion[] Table =
        {
            Gun(WeaponKind.Shotgun),
            Gun(WeaponKind.SubmachineGun),
            Gun(WeaponKind.Pistol),
            Gun(WeaponKind.AssaultRifle),
            Gun(WeaponKind.SniperRifle),
            Gun(WeaponKind.DoubleShotgun),
            Gun(WeaponKind.Carbine),
            Melee(WeaponKind.Sword),
            Melee(WeaponKind.Mace),
            Melee(WeaponKind.Spear),
            new(WeaponKind.Bow, ShotClip, false, true, false),
            new(WeaponKind.Staff, SwingClip, false, true, false)
        };

        public static AttackMotion Of(int kind) => Table[kind];
    }
}
