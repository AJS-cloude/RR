namespace Subcom.Realtime
{
    /// <summary>전달서 제안과 임시 적 수치를 모은 시험 설정입니다. 최종 밸런스가 아닙니다.</summary>
    public static class TrialBattleFactory
    {
        public static WeaponDefinition CreateWeapon(WeaponKind kind, Element element, WeaponGrade grade = WeaponGrade.Common)
        {
            string id = kind + "-" + element + "-" + grade;
            switch (kind)
            {
                case WeaponKind.Shotgun: return new WeaponDefinition(id, kind, element, grade, 2, 1.2f, 18);
                case WeaponKind.SubmachineGun: return new WeaponDefinition(id, kind, element, grade, 3, 0.5f, 6);
                case WeaponKind.Pistol: return new WeaponDefinition(id, kind, element, grade, 4, 0.8f, 9);
                case WeaponKind.AssaultRifle: return new WeaponDefinition(id, kind, element, grade, 6, 0.6f, 6);
                case WeaponKind.SniperRifle: return new WeaponDefinition(id, kind, element, grade, 8, 2, 16);
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static BattleModel Create()
        {
            var weapon = CreateWeapon(WeaponKind.Pistol, Element.Fire);
            // 적 표가 없으므로 전투 연결 검증용으로만 사용합니다.
            var enemy = new EnemyDefinition("trial-walker", Element.Wind, 45, 5, 0.65f, 1, 1.5f);
            return new BattleModel(new[] { weapon }, new[]
            {
                new WaveDefinition(new EnemySpawn(enemy, 8, 0), new EnemySpawn(enemy, 10, 2)),
                new WaveDefinition(new EnemySpawn(enemy, 8, 0), new EnemySpawn(enemy, 10, 2))
            }, 100, 30, 15, 1);
        }
    }
}
