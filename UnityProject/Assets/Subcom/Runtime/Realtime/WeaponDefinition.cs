using System;

namespace Subcom.Realtime
{
    /// <summary>표시와 분리된 무기 데이터입니다. 범위·주기·피해에는 확정 기본값을 두지 않습니다.</summary>
    public sealed class WeaponDefinition
    {
        public string Id { get; }
        public WeaponKind Kind { get; }
        public Element Element { get; }
        public WeaponGrade Grade { get; }
        public float Range { get; }
        public float Interval { get; }
        public float BaseDamage { get; }
        public float GradeMultiplier { get; }

        public WeaponDefinition(string id, WeaponKind kind, Element element, WeaponGrade grade, float range, float interval, float baseDamage)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Weapon ID is required", nameof(id));
            }

            if (!Enum.IsDefined(typeof(WeaponKind), kind) || !ElementRules.IsValid(element) || !Enum.IsDefined(typeof(WeaponGrade), grade))
            {
                throw new ArgumentOutOfRangeException(nameof(kind));
            }

            if (!IsPositiveFinite(range) || !IsPositiveFinite(interval) || !IsPositiveFinite(baseDamage))
            {
                throw new ArgumentOutOfRangeException(nameof(range));
            }

            Id = id;
            Kind = kind;
            Element = element;
            Grade = grade;
            Range = range;
            Interval = interval;
            BaseDamage = baseDamage;
            float[] multipliers = { 1f, 1.4f, 1.9f, 2.6f, 3.5f };
            GradeMultiplier = multipliers[(int)grade];
        }

        internal static bool IsPositiveFinite(float value) => value > 0 && !float.IsInfinity(value);
    }
}
