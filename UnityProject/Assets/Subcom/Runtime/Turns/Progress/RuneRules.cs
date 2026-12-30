using System;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public enum RunePlace { Storage, Bag, Worn, Weapon }

    /// <summary>두 원소의 짝. 착용 짝 선택을 저장하므로 순서를 바꾸지 않는다. 선언 순서가 자동 채움의 동률 순서다.</summary>
    public enum RunePairKind { Shock, Flame, Ocher, Storm, Lava }

    /// <summary>룬 개체 하나. Id 0은 빈 칸을 뜻하므로 쓰지 않는다.</summary>
    [Serializable]
    public sealed class Rune
    {
        public int Id;
        public Element Element;
        public int Tier;
        public RunePlace Place;
        public bool Gained; // 이번 항해에서 얻음
        public bool Marked; // 보조 무기에 끼운 획득 룬. 정산 때 메인 무기에 있지 않으면 파편
    }

    /// <summary>장비 하나의 룬 칸. 길이는 얻을 때 정해지고 값은 룬 Id다. 첫 칸이 주 룬이다.</summary>
    [Serializable]
    public sealed class RuneSockets
    {
        public int[] Ids = new int[0];

        public RuneSockets()
        {
        }

        public RuneSockets(int count)
        {
            Ids = new int[count];
        }

        public bool Has(int index) => Ids != null && index >= 0 && index < Ids.Length;
    }

    /// <summary>RR-PLAN-RUNE-1230 v3의 칸 수와 난수. 수치는 모두 시험값이다.</summary>
    public static class RuneRules
    {
        public const int MaxTier = 5;
        public const int GearSlots = 5;
        public const int ChestSlot = 0;
        public const int NecklaceSlot = 1;
        public const int RingSlot = 2;
        public const int HeadSlot = 3;
        public const int LegsSlot = 4;
        public const int StartPistolSockets = 2;
        public const int MaxWeaponSockets = 3;

        /// <summary>출항 무기와 이전 기록의 칸. weaponTier는 1~3이며 티어와 같다. 시작 권총만 예외다.</summary>
        public static int BaseWeaponSockets(int weaponTier) => weaponTier;

        public static readonly string[] TierNames = { "일반", "고급", "희귀", "영웅", "전설" };
        // Element 번호 순서.
        public static readonly string[] ElementNames = { "바람", "물", "대지", "화염", "번개" };

        /// <summary>상품과 도감에서 쓰는 원소×티어 번호(0~24).</summary>
        public const int CodeCount = MaxTier * 5;
        public static int Code(Element element, int tier) => (int)element + 5 * (tier - 1);
        public static Element ElementOf(int code) => (Element)(code % 5);
        public static int TierOf(int code) => code / 5 + 1;

        // 난이도(0~3) × 10층 구간의 티어 1~5 확률(%). RR-PLAN-RUNE-1230 8절의 시험값이다.
        private static readonly int[][][] DropTiers =
        {
            new[] { new[] { 95, 5, 0, 0, 0 }, new[] { 75, 22, 3, 0, 0 }, new[] { 60, 30, 10, 0, 0 } },
            new[] { new[] { 90, 10, 0, 0, 0 }, new[] { 65, 28, 7, 0, 0 }, new[] { 45, 38, 15, 2, 0 } },
            new[] { new[] { 85, 15, 0, 0, 0 }, new[] { 55, 33, 12, 0, 0 }, new[] { 35, 40, 20, 5, 0 } },
            new[] { new[] { 80, 20, 0, 0, 0 }, new[] { 45, 38, 17, 0, 0 }, new[] { 25, 39, 27, 8, 1 } }
        };

        /// <summary>lowest보다 낮은 티어는 빼고 남은 확률의 비율대로 뽑는다.</summary>
        public static int RollDropTier(int difficulty, int floor, int lowest, ref int randomState)
        {
            int[] table = DropTiers[difficulty][Math.Min(2, (floor - 1) / 10)];
            int total = 0;
            for (int i = lowest - 1; i < table.Length; i++)
            {
                total += table[i];
            }
            if (total == 0)
            {
                return lowest;
            }
            int roll = Draw(ref randomState, total);
            int tier = lowest;
            while (roll >= table[tier - 1])
            {
                roll -= table[tier - 1];
                tier++;
            }
            return tier;
        }

        // 공명과 동률에 쓰는 기획의 원소 순서. Element의 저장 번호 순서와 다르다.
        public static readonly Element[] Order =
            { Element.Fire, Element.Water, Element.Lightning, Element.Wind, Element.Earth };

        private static readonly int[] ChestSockets = { 1, 2, 2, 3, 3 };
        private static readonly int[] PartSockets = { 1, 1, 1, 2, 2 };
        private static readonly int[] ExtraChance = { 10, 8, 6, 4, 0 };

        public static int BaseGearSockets(int slot, int grade) =>
            slot == ChestSlot ? ChestSockets[grade] : PartSockets[grade];

        public static int MaxGearSockets(int slot) => slot == ChestSlot ? 3 : 2;

        /// <summary>상점과 보상에서 새로 만드는 장비만 쓴다. 출항·기존·지급 장비는 기본 칸이다.</summary>
        public static int RollGearSockets(int slot, int grade, ref int randomState)
        {
            int count = BaseGearSockets(slot, grade);
            if (Draw(ref randomState, 100) < ExtraChance[grade])
            {
                count++;
            }
            return Math.Min(count, MaxGearSockets(slot));
        }

        /// <summary>weaponTier는 T1~T3의 1~3이다. T1의 +1칸 10%와 +2칸 2%는 서로 겹치지 않는다.</summary>
        public static int RollWeaponSockets(int weaponTier, ref int randomState)
        {
            int roll = Draw(ref randomState, 100);
            if (weaponTier == 1)
            {
                return roll < 2 ? 3 : roll < 12 ? 2 : 1;
            }
            if (weaponTier == 2)
            {
                return roll < 8 ? 3 : 2;
            }
            return 3;
        }

        internal static int Draw(ref int randomState, int count)
        {
            uint next = unchecked((uint)randomState * 1664525u + 1013904223u);
            randomState = unchecked((int)next);
            return (int)(((ulong)next * (uint)count) >> 32);
        }
    }
}
