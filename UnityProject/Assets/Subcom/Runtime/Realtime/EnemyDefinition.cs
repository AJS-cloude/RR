using System;

namespace Subcom.Realtime
{
    public sealed class EnemyDefinition
    {
        public string Id { get; }
        public Element Element { get; }
        public float MaxHp { get; }
        public float Damage { get; }
        public float Speed { get; }
        public float Range { get; }
        public float Interval { get; }

        public EnemyDefinition(string id, Element element, float maxHp, float damage, float speed, float range, float interval)
        {
            if (string.IsNullOrWhiteSpace(id) || !ElementRules.IsValid(element))
            {
                throw new ArgumentException("Enemy ID and element are required");
            }

            if (!WeaponDefinition.IsPositiveFinite(maxHp) || !WeaponDefinition.IsPositiveFinite(damage) || !WeaponDefinition.IsPositiveFinite(speed) || !WeaponDefinition.IsPositiveFinite(range) || !WeaponDefinition.IsPositiveFinite(interval))
            {
                throw new ArgumentOutOfRangeException(nameof(maxHp));
            }

            Id = id;
            Element = element;
            MaxHp = maxHp;
            Damage = damage;
            Speed = speed;
            Range = range;
            Interval = interval;
        }
    }
}
