using UnityEngine;

namespace Subcom
{
    // 화면에 함께 쓰는 원본 프레임과 조작 아이콘을 한 곳에서 참조합니다.
    public sealed class InterfaceArtwork : ScriptableObject
    {
        public Texture2D Frame;
        public Texture2D Card;
        public Texture2D Modal;
        public Texture2D Navy;
        public Texture2D Action;
        public Texture2D ActionDown;
        public Texture2D Teal;
        public Texture2D Disabled;
        public Texture2D Focus;
        public Texture2D Board;
        public Texture2D Socket;
        public Texture2D MeterTrack;
        public Texture2D Health;
        public Texture2D EnemyHealth;
        public Texture2D BossHealth;
        public Texture2D Magic;

        public Texture2D Veil;
        public Texture2D Spark;
        public Texture2D Track;
        public Texture2D Disc;
        public Texture2D Orbit;
        public Texture2D Wing;

        public Texture2D Tile;
        public Texture2D TileRim;
        public Texture2D Go;
        public Texture2D GoRim;
        public Texture2D FadeTop;
        public Texture2D Diamond;
        public Texture2D DiamondRim;

        public Texture2D Needle;
        public Texture2D Temple;
        // Element 순서로 풍, 수, 지, 화, 뇌입니다.
        public Texture2D[] Jewels;

        public Texture2D ShopIcon;
        public Texture2D HomeIcon;
        public Texture2D Gem;
        public Texture2D Plus;
        public Texture2D Back;
        public Texture2D Lock;
        public Texture2D Feather;
        public Texture2D Chest;
        public Texture2D Eye;
    }
}
