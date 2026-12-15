using System;

namespace Subcom.Realtime
{
    [Serializable]
    public sealed class Profile
    {
        public const int Pistol = (int)WeaponKind.Pistol;
        public int Version = 1;
        public int Gold;
        public int Gems;
        public int Armor;
        public int Starter = Pistol;
        public bool[] Owned = new bool[6];
        public int[] Levels = new int[4];
        public int[] Uses = new int[36];
        public int[] Tickets = new int[36];
        public string Checkpoint = "";
        public bool CanResume => !string.IsNullOrEmpty(Checkpoint);
        public static readonly int[] GemPrices = { 100, 300, 800 };
        public static readonly int[] ArmorPrices = { 0, 300, 900, 900, 2400, 2400 };

        public bool IsValid()
        {
            return Version == 1 && Gold >= 0 && Gems >= 0 && Armor >= 0 && Armor <= 5 &&
                Owned?.Length == 6 && Levels?.Length == 4 && Uses?.Length == 36 && Tickets?.Length == 36 &&
                (Armor == 0 || Owned[Armor]) && Available(Starter) &&
                Array.TrueForAll(Uses, v => v >= 0) && Array.TrueForAll(Tickets, v => v >= 0) &&
                Array.TrueForAll(Levels, v => v >= 0 && v <= 10);
        }

        public static int Required(int code) => 10 + 5 * (code / 12);

        public bool Available(int code)
        {
            return code >= 0 && code < 36 && (code == Pistol || Uses[code] >= Required(code) || Tickets[code] > 0);
        }

        public int Charges(int code) => Uses[code] / Required(code) + Tickets[code];

        public bool SetStarter(int code)
        {
            if (!Available(code))
            {
                return false;
            }

            Starter = code;
            return true;
        }

        public bool BuyTicket(int code)
        {
            if (code < 0 || code >= 36 || code == Pistol || Gems < GemPrices[code / 12])
            {
                return false;
            }

            Gems -= GemPrices[code / 12];
            Tickets[code]++;
            return true;
        }

        public bool Equip(int index)
        {
            if (index < 0 || index >= Owned.Length)
            {
                return false;
            }

            if (!Owned[index])
            {
                if (Gems < ArmorPrices[index])
                {
                    return false;
                }

                Gems -= ArmorPrices[index];
                Owned[index] = true;
            }

            Armor = index;
            return true;
        }

        public int Improve(Random random)
        {
            int count = Array.FindAll(Levels, v => v < 10).Length;
            if (Gold < 100 || count == 0)
            {
                return -1;
            }

            int pick = random.Next(count);
            for (int i = 0; i < Levels.Length; i++)
            {
                if (Levels[i] < 10 && pick-- == 0)
                {
                    Gold -= 100;
                    Levels[i]++;
                    return i;
                }
            }

            return -1;
        }

        public RunProgress Depart(int code, int difficulty, Element enemy, Element chosen, int seed)
        {
            if (CanResume || !Available(code) || difficulty < 0 || difficulty > 2 ||
                !ElementRules.IsValid(enemy) || !ElementRules.IsValid(chosen))
            {
                return null;
            }

            if (code != Pistol)
            {
                if (Tickets[code] > 0)
                {
                    Tickets[code]--;
                }
                else
                {
                    Uses[code] -= Required(code);
                }
            }

            if (!Available(Starter))
            {
                Starter = Pistol;
            }

            var run = new RunProgress
            {
                Difficulty = difficulty,
                Element = enemy,
                Seed = seed,
                Armor = Armor,
                Levels = (int[])Levels.Clone()
            };
            var gear = new Gear { Code = code, Element = chosen };
            gear.Appraise(0);
            run.Weapons.Add(gear);
            run.Hp = run.MaxHp;
            return run;
        }

        public void Settle(RunProgress run)
        {
            if (run == null || run.Settled)
            {
                return;
            }

            run.Settled = true;
            Gold += run.Gold;
            for (int i = 0; i < Uses.Length; i++)
            {
                if (run.Used[i])
                {
                    Uses[i]++;
                }
            }

            Checkpoint = "";
        }
    }
}
