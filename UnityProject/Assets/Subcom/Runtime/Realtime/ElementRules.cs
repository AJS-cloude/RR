using System;

namespace Subcom.Realtime
{
    public static class ElementRules
    {
        public static bool IsValid(Element element) => element >= Element.Wind && element <= Element.Lightning;

        public static bool IsCounter(Element attack, Element target)
        {
            if (!IsValid(attack) || !IsValid(target))
            {
                throw new ArgumentOutOfRangeException(nameof(attack));
            }

            switch (attack)
            {
                case Element.Wind: return target == Element.Earth || target == Element.Water;
                case Element.Water: return target == Element.Fire || target == Element.Earth;
                case Element.Earth: return target == Element.Lightning || target == Element.Fire;
                case Element.Fire: return target == Element.Lightning || target == Element.Wind;
                default: return target == Element.Water || target == Element.Wind;
            }
        }

        // 비카운터 1배는 전달서의 시험 제안입니다. 불리한 속성의 감소는 없습니다.
        public static float DamageMultiplier(Element attack, Element target) => IsCounter(attack, target) ? 1.6f : 1f;

        public static Element FromTileColor(int color)
        {
            // 기존 퍼즐 색 ID를 유지하면서 의미만 명시적으로 연결합니다.
            switch (color)
            {
                case 0: return Element.Fire;
                case 1: return Element.Water;
                case 2: return Element.Wind;
                case 3: return Element.Earth;
                case 4: return Element.Lightning;
                default: throw new ArgumentOutOfRangeException(nameof(color));
            }
        }
    }
}
