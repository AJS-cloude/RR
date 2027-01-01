using System;
using System.Collections.Generic;
using System.Linq;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public readonly struct RunePair
    {
        public RunePair(RunePairKind kind, int tier)
        {
            Kind = kind;
            Tier = tier;
        }

        public RunePairKind Kind { get; }
        public int Tier { get; }
        public int Value => RunePairs.Value(Kind, Tier);
    }

    /// <summary>켜진 짝을 고른다. 티어는 두 원소의 가장 높은 룬 중 낮은 쪽이다.</summary>
    public static class RunePairs
    {
        /// <summary>RunePairKind 순서의 표시 이름.</summary>
        public static readonly string[] Names = { "감전", "불길", "옥토", "폭풍", "용암" };

        private static readonly Element[,] Elements =
        {
            { Element.Water, Element.Lightning },
            { Element.Fire, Element.Wind },
            { Element.Water, Element.Earth },
            { Element.Lightning, Element.Wind },
            { Element.Fire, Element.Earth }
        };

        private static readonly int[][] Values =
        {
            new[] { 4, 5, 6, 8, 10 },
            new[] { 10, 15, 20, 25, 30 },
            new[] { 4, 5, 6, 8, 10 },
            new[] { 6, 8, 10, 13, 16 },
            new[] { 4, 5, 7, 9, 12 }
        };

        /// <summary>착용 짝의 효과 값.</summary>
        public static int Value(RunePairKind kind, int tier) => Values[(int)kind][tier - 1];

        public static List<RunePair> Active(IReadOnlyList<Rune> runes)
        {
            var pairs = new List<RunePair>();
            for (int i = 0; i < Values.Length; i++)
            {
                int tier = Math.Min(Best(runes, Elements[i, 0]), Best(runes, Elements[i, 1]));
                if (tier > 0)
                {
                    pairs.Add(new RunePair((RunePairKind)i, tier));
                }
            }
            return pairs;
        }

        private static int Best(IReadOnlyList<Rune> runes, Element element)
        {
            int best = 0;
            foreach (Rune rune in runes)
            {
                if (rune.Element == element)
                {
                    best = Math.Max(best, rune.Tier);
                }
            }
            return best;
        }
    }

    /// <summary>착용 장비 전체의 룬 효과. 상한을 적용한 값이며 Capped면 화면에 ‘상한’을 보인다.</summary>
    public sealed class RuneGearBonus
    {
        public const int WornPairLimit = 2;

        private static readonly int[] CounterByTier = { 2, 3, 4, 5, 6 };
        private static readonly int[] HealthByTier = { 3, 4, 6, 8, 10 };
        private static readonly int[] ArmorByTier = { 3, 4, 5, 7, 9 };
        private static readonly int[] ReloadByTier = { 1, 1, 2, 2, 3 };
        private static readonly int[] EarthByTier = { 3, 5, 7, 9, 12 };

        // Element 번호 순서: 바람, 물, 대지, 화염, 번개
        private static readonly int[][] TileByTier =
        {
            new[] { 1, 1, 2, 2, 3 },
            new[] { 1, 1, 1, 2, 2 },
            new[] { 1, 1, 1, 1, 2 },
            new[] { 1, 1, 2, 2, 3 },
            new[] { 1, 1, 1, 2, 2 }
        };
        private static readonly int[] TileCaps = { 4, 3, 2, 4, 2 };

        public int Counter;       // 화염 반격
        public int HealthPercent; // 물 방어구 + 옥토
        public int StartArmor;    // 번개 방어구 + 용암
        public int WindReload;    // %p
        public int EarthCap;      // %p
        public int[] TileAdd = new int[5]; // Element 번호, 장신구
        public int AttackPercent; // 감전
        public int FeverStart;    // 불길
        public int SkillPercent;  // 폭풍
        public List<RunePair> Pairs = new List<RunePair>();
        public Element? Resonance;
        public int ResonanceBonus;
        public bool Capped;

        /// <summary>
        /// gear는 부위 번호 순서이며 착용하지 않은 부위는 null이다.
        /// 계산만 하며 pouch를 바꾸지 않아 장비 비교와 미리보기에 써도 된다.
        /// 고른 짝·공명만 켜고 조건이 깨지면 꺼진다. 빈 자리를 채워 남기는 것은 RunePouch.KeepWorn이다.
        /// </summary>
        public static RuneGearBonus Of(RunePouch pouch, RuneSockets[] gear) =>
            Of(pouch, gear, pouch.WornPairs, pouch.WornResonance);

        /// <summary>gear로 바꾼 뒤의 효과. KeepWorn이 빈 자리에 채울 짝과 공명까지 계산하며 pouch를 바꾸지 않는다.</summary>
        public static RuneGearBonus AfterChange(RunePouch pouch, RuneSockets[] gear)
        {
            var (pairs, resonance) = Kept(pouch, gear);
            return Of(pouch, gear, pairs, resonance);
        }

        /// <summary>빈 자리를 켜진 짝과 공명으로 채운 선택. 있는 선택은 그대로다.</summary>
        internal static (int[] pairs, int resonance) Kept(RunePouch pouch, RuneSockets[] gear)
        {
            List<Rune> worn = Worn(pouch, gear);
            return (FillPairs(worn, pouch.WornPairs),
                pouch.WornResonance == 0 ? AutoResonance(worn) : pouch.WornResonance);
        }

        private static RuneGearBonus Of(RunePouch pouch, RuneSockets[] gear, int[] pairs, int resonance)
        {
            var bonus = new RuneGearBonus();
            var worn = new List<Rune>();
            for (int slot = 0; slot < gear.Length && slot < RuneRules.GearSlots; slot++)
            {
                bool accessory = slot == RuneRules.NecklaceSlot || slot == RuneRules.RingSlot;
                foreach (Rune rune in RuneWeaponBonus.Socketed(pouch, gear[slot]))
                {
                    worn.Add(rune);
                    if (accessory)
                    {
                        bonus.TileAdd[(int)rune.Element] += TileByTier[(int)rune.Element][rune.Tier - 1];
                    }
                    else
                    {
                        bonus.AddArmor(rune);
                    }
                }
            }
            bonus.AddPairs(worn, pairs);
            bonus.AddResonance(worn, resonance);
            bonus.Limit();
            return bonus;
        }

        internal static List<Rune> Worn(RunePouch pouch, RuneSockets[] gear)
        {
            var worn = new List<Rune>();
            for (int slot = 0; slot < gear.Length && slot < RuneRules.GearSlots; slot++)
            {
                worn.AddRange(RuneWeaponBonus.Socketed(pouch, gear[slot]));
            }
            return worn;
        }

        private void AddArmor(Rune rune)
        {
            int tier = rune.Tier - 1;
            switch (rune.Element)
            {
                case Element.Fire:
                    Counter += CounterByTier[tier];
                    break;
                case Element.Water:
                    HealthPercent += HealthByTier[tier];
                    break;
                case Element.Lightning:
                    StartArmor += ArmorByTier[tier];
                    break;
                case Element.Wind:
                    WindReload += ReloadByTier[tier];
                    break;
                case Element.Earth:
                    EarthCap += EarthByTier[tier];
                    break;
            }
        }

        /// <summary>저장한 선택을 자리 수에 맞춘 사본. 조건이 깨진 선택도 남긴다.</summary>
        internal static int[] CopyPairs(int[] stored)
        {
            var copy = new int[WornPairLimit];
            if (stored != null)
            {
                Array.Copy(stored, copy, Math.Min(stored.Length, copy.Length));
            }
            return copy;
        }

        /// <summary>고른 적 없는 빈 자리만 켜진 짝으로 채운 사본.</summary>
        internal static int[] FillPairs(List<Rune> worn, int[] stored)
        {
            int[] chosen = CopyPairs(stored);
            // OrderByDescending은 같은 티어의 표 순서를 지킨다.
            foreach (RunePair pair in RunePairs.Active(worn).OrderByDescending(p => p.Tier))
            {
                int empty = Array.IndexOf(chosen, 0);
                if (empty >= 0 && Array.IndexOf(chosen, (int)pair.Kind + 1) < 0)
                {
                    chosen[empty] = (int)pair.Kind + 1;
                }
            }
            return chosen;
        }

        /// <summary>처음 고르는 공명(Element + 1, 없으면 0).</summary>
        internal static int AutoResonance(List<Rune> worn)
        {
            int chosen = 0;
            int most = 2;
            foreach (Element element in RuneRules.Order)
            {
                int found = worn.Count(r => r.Element == element);
                if (found > most)
                {
                    most = found;
                    chosen = (int)element + 1;
                }
            }
            return chosen;
        }

        private void AddPairs(List<Rune> worn, int[] stored)
        {
            List<RunePair> active = RunePairs.Active(worn);
            // 고른 짝 가운데 지금 조건이 맞는 것만 켠다.
            foreach (int code in CopyPairs(stored).Distinct())
            {
                int found = active.FindIndex(p => (int)p.Kind + 1 == code);
                if (found >= 0)
                {
                    Pairs.Add(active[found]);
                }
            }
            foreach (RunePair pair in Pairs)
            {
                switch (pair.Kind)
                {
                    case RunePairKind.Shock:
                        AttackPercent += pair.Value;
                        break;
                    case RunePairKind.Flame:
                        FeverStart += pair.Value;
                        break;
                    case RunePairKind.Ocher:
                        HealthPercent += pair.Value;
                        break;
                    case RunePairKind.Storm:
                        SkillPercent += pair.Value;
                        break;
                    case RunePairKind.Lava:
                        StartArmor += pair.Value;
                        break;
                }
            }
        }

        private void AddResonance(List<Rune> worn, int stored)
        {
            int count = worn.Count(r => (int)r.Element + 1 == stored);
            if (count >= 3)
            {
                Resonance = (Element)(stored - 1);
                ResonanceBonus = count >= 5 ? 8 : 4;
            }
        }

        private void Limit()
        {
            Counter = Cap(Counter, 15);
            HealthPercent = Cap(HealthPercent, 40);
            StartArmor = Cap(StartArmor, 30);
            WindReload = Cap(WindReload, 6);
            EarthCap = Cap(EarthCap, 20);
            for (int i = 0; i < TileAdd.Length; i++)
            {
                TileAdd[i] = Cap(TileAdd[i], TileCaps[i]);
            }
            AttackPercent = Cap(AttackPercent, 10);
            FeverStart = Cap(FeverStart, 30);
            SkillPercent = Cap(SkillPercent, 16);
        }

        private int Cap(int value, int limit)
        {
            Capped |= value > limit;
            return Math.Min(value, limit);
        }
    }

    /// <summary>
    /// 무기 하나의 룬 효과. 짝과 공명은 더하기만 한다.
    /// TotalPercent만 상한을 적용하며, 상한에 걸렸을 때 원소별 추가분을 줄이는 방법은 전투 연결에서 정한다.
    /// </summary>
    public sealed class RuneWeaponBonus
    {
        public const int PercentLimit = 50;
        private const int ResonanceCount = 3;
        private const int OwnResonance = 4;

        private static readonly int[] PercentByTier = { 6, 8, 10, 13, 16 };

        public Element? Main;              // 상태 이상과 충전 2를 정한다
        public int[] Extra = new int[5];   // Element 번호별 추가 피해 %
        public int PairPercent;            // 무기 공격력 %
        public int TotalPercent;
        public bool Capped;

        public int TileCharge(Element tile) => Main == tile ? 2 : 1;

        public static RuneWeaponBonus Of(RunePouch pouch, RuneSockets weapon, RuneGearBonus worn)
        {
            var bonus = new RuneWeaponBonus();
            List<Rune> runes = Socketed(pouch, weapon);
            if (weapon != null && weapon.Has(0))
            {
                bonus.Main = pouch.Find(weapon.Ids[0])?.Element;
            }
            foreach (Element element in RuneRules.Order)
            {
                List<Rune> same = runes.Where(r => r.Element == element).ToList();
                if (same.Count == 0)
                {
                    continue;
                }
                int extra = same.Sum(r => PercentByTier[r.Tier - 1]);
                if (same.Count >= ResonanceCount)
                {
                    extra += OwnResonance;
                }
                if (worn != null && worn.Resonance == element)
                {
                    extra += worn.ResonanceBonus;
                }
                bonus.Extra[(int)element] = extra;
            }
            bonus.PairPercent = RunePairs.Active(runes).Sum(p => PercentByTier[p.Tier - 1]);
            int raw = bonus.Extra.Sum() + bonus.PairPercent;
            bonus.TotalPercent = Math.Min(raw, PercentLimit);
            bonus.Capped = raw > PercentLimit;
            return bonus;
        }

        internal static List<Rune> Socketed(RunePouch pouch, RuneSockets sockets)
        {
            var runes = new List<Rune>();
            if (sockets?.Ids == null)
            {
                return runes;
            }
            foreach (int id in sockets.Ids)
            {
                Rune rune = pouch.Find(id);
                if (rune != null)
                {
                    runes.Add(rune);
                }
            }
            return runes;
        }
    }
}
