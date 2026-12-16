using System;
using System.Collections.Generic;

namespace Subcom.Realtime
{
    /// <summary>층 완료 시점에 직렬화하는 회차 데이터. 지도와 상품은 시드에서 복원합니다.</summary>
    [Serializable]
    public sealed class RunProgress
    {
        public int Seed;
        public int Region;
        public int Floor;
        public int[] Path = new int[10];
        public int Difficulty;
        public Element Element;
        public int Gold = 50;
        public int FreePurchases;
        public float Hp;
        public int Armor;
        public int[] Levels;
        public List<Gear> Weapons = new List<Gear>();
        public int Equipped = 1;
        public bool[] Used = new bool[36];
        public int[] Relics = new int[12];
        public List<int> Potions = new List<int>();
        public bool Settled;
        public int Kills;
        public float Seconds;
        [NonSerialized] private RunMap map;
        [NonSerialized] private bool active;
        [NonSerialized] private bool actionTaken;
        [NonSerialized] private BattleModel fight;
        public RunMap Map => map ?? (map = new RunMap(Seed + Region * 997));
        public int Stage => Region * 10 + Floor + 1;
        public NodeKind Node => Map.Nodes[Floor * 3 + Path[Floor]];
        public int Size => Sizes[Difficulty];
        public static readonly int[] Sizes = { 8, 7, 5 };
        public static readonly string[] RelicNames = { "강화 탄창", "방탄 조끼", "방호판", "조준경", "확장 탄창", "행운 주머니", "응급 키트", "풍 증폭기", "수 증폭기", "지 증폭기", "화 증폭기", "뇌 증폭기" };
        public static readonly string[] PotionNames = { "회복", "탄약", "풍 강화", "수 강화", "지 강화", "화 강화", "뇌 강화" };
        private static readonly int[] ArmorHp = { 0, 0, 10, 0, 20, 0 };
        private static readonly int[] ArmorAmmo = { 0, 0, 0, 5, 0, 10 };
        private static readonly int[] Protection = { 0, 5, 10, 10, 15, 15 };
        public float MaxHp => 100 + Levels[1] * 5 + ArmorHp[Armor] + 10 * Effect(1);
        public int Capacity => 30 + Levels[2] + ArmorAmmo[Armor] + Round(6 * Effect(4));
        public float Defense => Math.Min(.6f, (Protection[Armor] + Levels[3] + 4 * Effect(2)) / 100f);
        public bool Completed => actionTaken;
        public bool InNode => active;
        public int Reward { get; private set; }
        public Market Market { get; private set; }
        public float Effect(int id) => Relics[id] == 0 ? 0 : Gear.Grades[Relics[id] - 1];
        public static int Round(double v) => (int)Math.Round(v, MidpointRounding.AwayFromZero);

        public bool IsValid()
        {
            if (FreePurchases < 0 || FreePurchases > 3 || Seconds < 0 || Kills < 0 ||
                Settled || Region < 0 || Region > (int.MaxValue - 10) / 10 || Floor < 0 || Floor > 9 || Path?.Length != 10 || Gold < 0 ||
                Difficulty < 0 || Difficulty > 2 || !ElementRules.IsValid(Element) || Armor < 0 || Armor > 5 ||
                Levels?.Length != 4 || Used?.Length != 36 || Relics?.Length != 12 || Potions == null || Potions.Count > 3 ||
                Weapons == null || Equipped < 1 || Equipped > 6 || Weapons.Count < Equipped || Weapons.Count > Equipped + 3 ||
                !Array.TrueForAll(Relics, v => v >= 0 && v <= 5) || !Array.TrueForAll(Levels, v => v >= 0 && v <= 10) ||
                !Potions.TrueForAll(p => p >= 0 && p < 35) || !(Hp > 0 && Hp <= MaxHp))
            {
                return false;
            }

            for (int i = 0; i < Floor; i++)
            {
                if (Path[i] < 0 || Path[i] > 2 || (Map.Reachable(Path, i, i) & (1 << Path[i])) == 0)
                {
                    return false;
                }
            }

            return Weapons.TrueForAll(g => g != null && g.Code >= 0 && g.Code < 36 &&
                g.Grade >= 0 && g.Grade <= 4 && ElementRules.IsValid(g.Element) && g.Price >= 0);
        }

        public bool Enter(int lane)
        {
            if (Settled || active || lane < 0 || lane > 2 || (Map.Reachable(Path, Floor, Floor) & (1 << lane)) == 0)
            {
                return false;
            }

            Path[Floor] = lane;
            active = true;
            actionTaken = false;
            Reward = 0;
            Market = null;
            if (Node == NodeKind.Shop || Node == NodeKind.Elite)
            {
                Market = new Market(this, Node == NodeKind.Elite);
            }

            return true;
        }

        public BattleModel StartFight()
        {
            if (!active || fight != null || actionTaken || (Node != NodeKind.Battle && Node != NodeKind.Elite && Node != NodeKind.Boss))
            {
                return null;
            }

            var weapons = new WeaponDefinition[Equipped];
            for (int i = 0; i < Equipped; i++)
            {
                Gear gear = Weapons[i];
                Used[gear.Code] = true;
                weapons[i] = gear.Build(1 + .02f * Levels[0], 1 + .1f * Effect(3), 1 - .06f * Effect(0));
            }

            fight = new BattleModel(weapons, Encounters.Create(this), MaxHp, Capacity, Capacity / 2, 1, Defense, Hp);
            for (int i = 0; i < 5; i++)
            {
                fight.SetAmplifier((Element)i, .5f * Effect(i + 7));
            }

            fight.Start();
            return fight;
        }

        // 저장한 포션 번호에는 등급도 포함됩니다. 그림과 사용 효과는 같은 종류를 참조합니다.
        public static int PotionType(int encoded) => encoded % PotionNames.Length;

        public bool Drink(int index)
        {
            if (fight == null || index < 0 || index >= Potions.Count)
            {
                return false;
            }

            int p = Potions[index];
            if (!fight.UsePotion(PotionType(p), Gear.Grades[p / PotionNames.Length]))
            {
                return false;
            }

            Potions.RemoveAt(index);
            return true;
        }

        public bool Win()
        {
            if (!active || actionTaken || fight?.Phase != BattlePhase.Won)
            {
                return false;
            }

            Hp = Math.Min(MaxHp, fight.Hp + MaxHp * .05f * Effect(6));
            Kills += fight.Kills;
            GrantGold();
            return true;
        }

        public bool ClaimBonus()
        {
            if (!active || actionTaken || Node != NodeKind.Bonus)
            {
                return false;
            }

            GrantGold();
            return true;
        }

        public int PreviewGold()
        {
            var random = new Random(Seed + Stage * 31 + Path[Floor]);
            int amount;
            switch (Node)
            {
                case NodeKind.Bonus: amount = random.Next(80, 121); break;
                case NodeKind.Elite: amount = random.Next(25, 36); break;
                case NodeKind.Boss: amount = random.Next(70, 91); break;
                default: amount = random.Next(8, 15); break;
            }

            float luck = Node == NodeKind.Bonus ? 1 : 1 + .08f * Effect(5);
            return Round(amount * (1 + .18 * Region) * (1 + .3 * Difficulty) * luck);
        }

        private void GrantGold()
        {
            Reward = PreviewGold();
            Gold += Reward;
            actionTaken = true;
        }

        public bool CanRest => Hp < MaxHp || Weapons.Exists(g => g.Grade < 4);

        public bool Rest(int index)
        {
            if (!active || Node != NodeKind.Rest || actionTaken || index < -1 || index >= Weapons.Count)
            {
                return false;
            }

            if (index < 0)
            {
                if (Hp == MaxHp)
                {
                    return false;
                }

                Hp = Math.Min(MaxHp, Hp + .3f * MaxHp);
            }
            else
            {
                Gear gear = Weapons[index];
                if (gear.Grade >= 4)
                {
                    return false;
                }

                gear.Grade++;
                gear.Appraise(Region);
            }

            actionTaken = true;
            return true;
        }

        public bool Manage(int index, int target, bool sell)
        {
            if (!active || Node != NodeKind.Shop || index < 0 || index >= Weapons.Count)
            {
                return false;
            }

            Gear gear = Weapons[index];
            if (sell)
            {
                if (gear.Free || (index < Equipped && Equipped == 1))
                {
                    return false;
                }

                Gold += gear.Sale;
                Weapons.RemoveAt(index);
                if (index < Equipped)
                {
                    Equipped--;
                }
            }
            else if (target >= 0 && target < Weapons.Count && index != target)
            {
                Weapons[index] = Weapons[target];
                Weapons[target] = gear;
            }
            else if (target == -1 && index < Equipped && Equipped > 1 && Weapons.Count - Equipped < 3)
            {
                Weapons.RemoveAt(index);
                Weapons.Add(gear);
                Equipped--;
            }
            else if (target == -1 && index >= Equipped && Equipped < 6)
            {
                Weapons.RemoveAt(index);
                Weapons.Insert(Equipped++, gear);
            }
            else
            {
                return false;
            }

            return true;
        }

        public bool Advance()
        {
            if (!active || Settled || (!actionTaken && Node != NodeKind.Shop && !(Node == NodeKind.Rest && !CanRest)) ||
                (Node == NodeKind.Elite && !Market.Claimed))
            {
                return false;
            }

            if (Node == NodeKind.Boss)
            {
                Hp = MaxHp;
                Region++;
                Floor = 0;
                Array.Clear(Path, 0, Path.Length);
                map = null;
            }
            else
            {
                Floor++;
            }

            active = false;
            actionTaken = false;
            fight = null;
            Market = null;
            return true;
        }
    }
}
