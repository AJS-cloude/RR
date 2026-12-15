using System;

namespace Subcom.Realtime
{
    public sealed class EnemySpawn
    {
        public EnemyDefinition Enemy { get; }
        public float Distance { get; }
        public float Delay { get; }

        public EnemySpawn(EnemyDefinition enemy, float distance, float delay)
        {
            if (enemy == null)
            {
                throw new ArgumentNullException(nameof(enemy));
            }

            if (!WeaponDefinition.IsPositiveFinite(distance) || delay < 0 || float.IsNaN(delay) || float.IsInfinity(delay))
            {
                throw new ArgumentOutOfRangeException(nameof(distance));
            }

            Enemy = enemy;
            Distance = distance;
            Delay = delay;
        }
    }
}
