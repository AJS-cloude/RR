using RuneMotionV5;
using UnityEngine;

namespace Subcom
{
    // 속성별 그림은 Realtime.Element 순서입니다. 퍼즐 색 ID는 ElementRules로 변환합니다.
    public sealed class BattleArtwork : ScriptableObject
    {
        // 게임이 쓰는 시트만 담은 GameMotions다. 원본 전체는 Art/Generated/Library에 있다.
        public RuneMotionLibrary Library;
        public Texture2D[] Scenery;
        public Texture2D[] Runes;
        public Texture2D[] Potions;
        public Texture2D Health;
        public Texture2D Ammo;
        public Texture2D Pause;
        public Texture2D Resume;
        public Texture2D Speed;
        public Texture2D Hint;
        public Texture2D EmptySlot;
        public Texture2D Shield;
        public Texture2D Elite;
        public Texture2D Boss;
        public Texture2D Victory;
        public Texture2D Defeat;
        public Texture2D Divider;
        public Texture2D Coin;
        public Texture2D Chest;
        public Texture2D Compass;
        public Texture2D Shadow;
    }
}
