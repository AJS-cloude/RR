using System;

namespace Subcom.Realtime
{
    [Serializable]
    public sealed class Gear
    {
        public int Code;
        public Element Element;
        public int Grade;
        public int Price;
        public bool Free;
        public int Tier => Code / 12;
        public WeaponKind Kind => (WeaponKind)(Code % 12);
        public string Name => Names[Code];
        public int Sale => Free ? 0 : RunProgress.Round(Price * .6);

        // 6.1 표의 시험 수치. 기존 enum 순서는 씬/테스트 호환을 위해 유지합니다.
        public static readonly string[] Names =
        {
            "샷건", "기관단총", "권총", "돌격소총", "저격총", "쌍발 샷건", "카빈", "검", "메이스", "창", "활", "지팡이",
            "전투 샷건", "전술 기관단총", "매그넘", "전투 소총", "대물 저격총", "도살 샷건", "전투 카빈", "장검", "전투 메이스", "장창", "장궁", "마법 지팡이",
            "스톰 샷건", "레이저 기관단총", "핸드캐논", "레일 소총", "레일건", "화염 산탄포", "펄스 카빈", "대검", "워해머", "할버드", "강철 대궁", "대마법 지팡이"
        };
        public static readonly float[] Grades = { 1, 1.4f, 1.9f, 2.6f, 3.5f };
        public static readonly int[] Prices = { 30, 50, 80, 130, 200 };
        private static readonly int[] Range = { 2, 3, 4, 6, 7, 1, 5, 1, 1, 2, 6, 5 };
        private static readonly float[] Period = { 1.2f, .5f, .8f, .6f, 1.6f, 1.1f, .65f, .7f, 1.4f, 1, 1.3f, 1.5f };
        private static readonly int[] Power = { 18, 6, 9, 6, 16, 20, 7, 13, 26, 15, 13, 14 };
        private static readonly float[] Damage = { 1, 1.7f, 2.8f };
        private static readonly float[] Cost = { 1, 1.6f, 2.5f };

        public void Appraise(int region)
        {
            Price = (int)Math.Round(Prices[Grade] * Cost[Tier] * (1 + .15 * region), MidpointRounding.AwayFromZero);
        }

        public WeaponDefinition Build(float attack, float reach, float interval)
        {
            int k = (int)Kind;
            return new WeaponDefinition(Name, Kind, Element, (WeaponGrade)Grade, Range[k] * reach,
                Period[k] * interval, Power[k] * Damage[Tier] * attack);
        }
    }
}
