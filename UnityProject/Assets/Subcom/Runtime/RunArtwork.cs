using UnityEngine;

namespace Subcom
{
    // 기존 PNG의 GUID를 참조해 원본 파일 이동이나 복제 없이 빌드에 포함합니다.
    public sealed class RunArtwork : ScriptableObject
    {
        public Texture2D Lobby;
        public Texture2D Merchant;
        public Texture2D Engineer;
        public Texture2D Dial;
        public Texture2D Title;
        public Texture2D Divider;
        public Texture2D Win;
        public Texture2D Loss;
        public Texture2D Treasure;
        public Texture2D[] Armor;
        public Texture2D[] Potions;
        public Texture2D[] Icons;
        public Texture2D[] Nodes;
        public Texture2D Map;
        public Texture2D Shop;
        public Texture2D[] Tiles;
        public Texture2D[] Heroes;
        public Texture2D[] Enemies;
        public Texture2D[] Scenery;
    }
}
