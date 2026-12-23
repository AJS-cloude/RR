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
        // 연발의 타격 간격(초). 연발 그림의 한 발 구간을 이 시간에 맞춰 빠르게 재생한다.
        public const float BurstSeconds = 0.16f;
        // 근접 궤적은 타격보다 조금 먼저 시작하고, 읽히도록 원래보다 느리게 재생한다.
        public const float TrailLead = 0.03f;
        public const float TrailRate = 0.6f;

        public readonly WeaponKind Kind;
        /// <summary>모션 라이브러리의 Hero/{모델}/ 아래 한 번 공격하는 클립 이름. 무기 체험 화면도 쓴다.</summary>
        public readonly string Clip;
        /// <summary>타격마다 한 발씩 쏜다. 거짓이면 여러 명을 맞혀도 한 번만 쏜다.</summary>
        public bool Burst { get; private set; }
        /// <summary>투사체 크기.</summary>
        public float Pellet { get; private set; } = 19;
        /// <summary>발사할 때 몸이 밀리는 거리와 연발의 마지막 발에서 밀리는 거리.</summary>
        public float Kick { get; private set; }
        public float LastKick { get; private set; }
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

        /// <summary>전투에서 쓰는 클립.</summary>
        public string FightClip => Burst ? BurstClip : Clip;

        private const string SwingClip = "Swing";
        private const string ShotClip = "Shot1";
        private const string BurstClip = "Shot3";

        private static AttackMotion Gun(WeaponKind kind) => new(kind, ShotClip, false, true, true);
        private static AttackMotion Burster(WeaponKind kind, float pellet, float kick, float lastKick) =>
            new(kind, ShotClip, false, true, true) { Burst = true, Pellet = pellet, Kick = kick, LastKick = lastKick };
        private static AttackMotion Melee(WeaponKind kind) => new(kind, SwingClip, true, false, false);

        // WeaponKind 순서를 지킨다.
        private static readonly AttackMotion[] Table =
        {
            Gun(WeaponKind.Shotgun),
            Burster(WeaponKind.SubmachineGun, 15, 2, 2),
            Gun(WeaponKind.Pistol),
            Burster(WeaponKind.AssaultRifle, 22, 4, 9),
            Gun(WeaponKind.SniperRifle),
            Burster(WeaponKind.DoubleShotgun, 26, 8, 11),
            Burster(WeaponKind.Carbine, 19, 3, 3),
            Melee(WeaponKind.Sword),
            Melee(WeaponKind.Mace),
            Melee(WeaponKind.Spear),
            new(WeaponKind.Bow, ShotClip, false, true, false),
            new(WeaponKind.Staff, SwingClip, false, true, false)
        };

        public static AttackMotion Of(int kind) => Table[kind];
    }
}
