using UnityEngine;

namespace Subcom
{
    // 기존 RunArtwork와 독립적으로 교체할 수 있는 장비 그림 묶음입니다.
    public sealed class EquipmentArtwork : ScriptableObject
    {
        public Texture2D[] Weapons;
        public Texture2D[] Armor;
        public Texture2D[] Passives;
        public Texture2D[] Head;
        public Texture2D[] Legs;

        public Texture2D WeaponIcon(int code) => Lookup(Weapons, code);

        // 머리와 다리는 세 단계뿐이라 4·5등급은 임시로 마지막 그림을 쓴다.
        public Texture2D HeadIcon(int grade) => Lookup(Head, System.Math.Min(grade, 2));

        public Texture2D LegsIcon(int grade) => Lookup(Legs, System.Math.Min(grade, 2));

        // 프로필의 0은 미착용이므로 그림을 배정하지 않습니다.
        public Texture2D ArmorIcon(int id) => Lookup(Armor, id - 1);

        public Texture2D PassiveIcon(int index) => Lookup(Passives, index);

        private static Texture2D Lookup(Texture2D[] icons, int index)
        {
            return icons != null && index >= 0 && index < icons.Length ? icons[index] : null;
        }
    }
}
