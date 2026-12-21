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
        public long LastRunId;
        public long SettledRunId;
        public int BowWins;
        public int ShotgunWins;
        public int PriceResponse;
        public const int UnlockWins = 3;
        public string Checkpoint = "";
        public bool CanResume => !string.IsNullOrEmpty(Checkpoint);
        public static readonly int[] GemPrices = { 100, 300, 800 };
        public static readonly int[] ArmorPrices = { 0, 300, 900, 900, 2400, 2400 };

        public bool IsValid()
        {
            return Version == 1 && Gold >= 0 && Gems >= 0 && Armor >= 0 && Armor <= 5 &&
                LastRunId >= 0 && SettledRunId >= 0 && SettledRunId <= LastRunId &&
                BowWins >= 0 && BowWins <= UnlockWins && ShotgunWins >= 0 && ShotgunWins <= UnlockWins &&
                PriceResponse >= 0 && PriceResponse <= 3 &&
                Owned?.Length == 6 && Levels?.Length == 4 && Uses?.Length == 36 && Tickets?.Length == 36 &&
                (Armor == 0 || Owned[Armor]) && Available(Starter) &&
                Array.TrueForAll(Uses, v => v >= 0) && Array.TrueForAll(Tickets, v => v >= 0) &&
                Array.TrueForAll(Levels, v => v >= 0 && v <= 10);
        }

        public static int Required(int code) => 10 + 5 * (code / 12);

        public int Victories(int code)
        {
            switch (code)
            {
                case (int)WeaponKind.Bow: return BowWins;
                case (int)WeaponKind.Shotgun: return ShotgunWins;
                default: return 0;
            }
        }

        public bool Permanent(int code) => code == Pistol || Victories(code) == UnlockWins;

        public bool RecordVictory(RunProgress run)
        {
            if (run == null || run.RunId != LastRunId || run.RunId <= SettledRunId || !run.ClaimVictoryCredit())
            {
                return false;
            }

            // 같은 종류를 여러 슬롯에 장착해도 해당 T1의 승리는 전투당 한 번만 셉니다.
            if (run.IsEquipped((int)WeaponKind.Bow))
            {
                BowWins = Math.Min(UnlockWins, BowWins + 1);
            }

            if (run.IsEquipped((int)WeaponKind.Shotgun))
            {
                ShotgunWins = Math.Min(UnlockWins, ShotgunWins + 1);
            }

            return true;
        }

        public bool Available(int code)
        {
            return code >= 0 && code < 36 && (Permanent(code) || Uses[code] >= Required(code) || Tickets[code] > 0);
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
            if (code < 0 || code >= 36 || Permanent(code) || Gems < GemPrices[code / 12])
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

        public RunProgress DepartFirstVoyage(int seed, WeaponKind recommended = WeaponKind.Pistol)
        {
            if (recommended != WeaponKind.Pistol && !RunProgress.IsSupply(recommended))
            {
                return null;
            }

            RunProgress run = Depart(Pistol, 0, Element.Wind, Element.Fire, seed);
            if (run != null)
            {
                run.FirstVoyage = true;
                run.RecommendedWeapon = recommended;
            }

            return run;
        }

        public RunProgress Depart(int code, int difficulty, Element enemy, Element chosen, int seed)
        {
            if (CanResume || LastRunId == long.MaxValue || !Available(code) || difficulty < 0 || difficulty > 2 ||
                !ElementRules.IsValid(enemy) || !ElementRules.IsValid(chosen))
            {
                return null;
            }

            if (!Permanent(code))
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
                RunId = ++LastRunId,
                GrantRemaining = RunProgress.StartingGold,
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
            if (run == null || run.Settled || run.RunId != LastRunId ||
                (run.RunId != 0 && run.RunId <= SettledRunId))
            {
                return;
            }

            run.Settled = true;
            // 번호가 없던 기존 회차도 정산한 뒤에는 같은 저장본을 다시 지급하지 않습니다.
            if (run.RunId == 0)
            {
                LastRunId++;
            }

            SettledRunId = LastRunId;
            Checkpoint = "";
            // 시작 자금은 회차 전용이며 첫 단계 미완료 시 사용 기록도 남기지 않습니다.
            if (!run.HasClearedStage)
            {
                return;
            }

            Gold = (int)Math.Min(int.MaxValue, Gold + (long)run.CarryGold);
            for (int i = 0; i < Uses.Length; i++)
            {
                if (run.Used[i] && Uses[i] < int.MaxValue)
                {
                    Uses[i]++;
                }
            }
        }
    }
}
