using UnityEngine;

namespace Subcom
{
    // 기존 PNG의 GUID를 참조해 원본 파일 이동이나 복제 없이 빌드에 포함합니다.
    public sealed class RunArtwork : ScriptableObject
    {
        public Texture2D Cover;
        public Texture2D CoverCrest;
        public Texture2D CoverTitle;
        public Texture2D CoverEnglishTitle;
        public Texture2D CoverTagline;
        public Texture2D CoverStart;
        public Texture2D Lobby;
        public Texture2D EquipmentPort;
        public Texture2D[] Breathing;
        public Texture2D[] Jackets;
        public Texture2D JacketBack;
        public Texture2D Merchant;
        public Texture2D Engineer;
        public Texture2D Dial;
        public Texture2D Title;
        public Texture2D Divider;
        public Texture2D Treasure;
        public Texture2D[] Armor;
        public Texture2D[] Icons;
        public Texture2D[] Nodes;
        // 1~10층, 11~20층, 21~30층 순서입니다.
        public Texture2D[] Skies;
        public Texture2D Shop;
        public Texture2D[] MerchantFrames;
        public Texture2D[] ShopFrames;
        public Texture2D Counter;
        public Texture2D[] Campfire;
        public Texture2D Sanctuary;
        public Texture2D Heart;
        public Texture2D Bag;
        public Texture2D Sell;
        public Texture2D Replay;
        public Texture2D GemRelaunch;
        // RunProgress.RelicNames 순서이며 마지막 5개는 풍·수·지·화·뇌 증폭기입니다.
        public Texture2D[] RelicIcons;

        // 검수 씬의 상인과 가게 배경은 같은 프레임으로 움직입니다.
        public static int ShopFrame(double seconds) => (int)(seconds * 5 % 10);

        public static int CampfireFrame(double seconds) => (int)(seconds * 7 % 3);

        // V5.2의 로비 원화와 정비사 파츠는 같은 호흡 박자를 사용합니다.
        private static readonly int[] Lift = { 0, 0, 1, 2, 3, 3, 3, 2, 1, 0 };

        public static int BreathingFrame(double seconds)
        {
            return (int)(System.Math.Max(0, seconds) / .32 % Lift.Length);
        }

        public static int BreathingLift(int frame) => Lift[frame];
    }
}
