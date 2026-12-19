using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        public static readonly string[] GradeNames = { "일반", "고급", "희귀", "영웅", "전설" };
        public static readonly string[] SlotNames = { "방어구", "목걸이", "반지" };
        public static readonly string[] OptionNames = { "최대 HP", "시작 방어도", "공격력", "대지 상한" };
        private static readonly int[] OptionCounts = { 1, 1, 2, 2, 3 };
        private static readonly string[] HeroSkills = { "전투당 생존 1회", "스킬 충전 1 유지", "재배치 1회" };
        private static readonly string[] LegendSkills = { "방어도 유지", "FEVER 45 유지", "추가 행동 +1" };

        public int EnhanceCost(int slot) => (Levels[slot] + 1) * 5;
        public int EnhanceChance(int slot)
        {
            int level = Levels[slot];
            if (level >= 25)
            {
                return 0;
            }
            return level < 10 ? 100 : 80 - (level - 10) / 5 * 20;
        }

        public bool Enhance(int slot)
        {
            if (Phase != VoyagePhase.Port || slot < 0 || slot >= 3 || Equipped[slot] < 0 ||
                Levels[slot] >= 25 || Materials < EnhanceCost(slot))
            {
                return false;
            }
            // 시도 성공과 강화 성공을 구분한다. 강화 실패도 재료 소모가 저장된다.
            Materials -= EnhanceCost(slot);
            if (Draw(100) < EnhanceChance(slot))
            {
                Levels[slot]++;
            }
            return Commit();
        }

        private bool AtPort(int index) => Phase == VoyagePhase.Port && index >= 0 && index < Inventory.Count;

        public bool Equip(int index)
        {
            if (!AtPort(index) || Equipped[Inventory[index].Slot] == index)
            {
                return false;
            }
            Equipped[Inventory[index].Slot] = index;
            return Commit();
        }

        public bool Unequip(int slot)
        {
            if (Phase != VoyagePhase.Port || slot < 0 || slot >= 3 || Equipped[slot] < 0)
            {
                return false;
            }
            Equipped[slot] = -1;
            return Commit();
        }

        public int DismantleYield(int index) => 5 << Inventory[index].Grade;

        public bool Dismantle(int index)
        {
            if (!AtPort(index))
            {
                return false;
            }
            Materials += DismantleYield(index);
            Inventory.RemoveAt(index);
            for (int i = 0; i < Equipped.Length; i++)
            {
                if (Equipped[i] == index)
                {
                    Equipped[i] = -1;
                }
                else if (Equipped[i] > index)
                {
                    Equipped[i]--;
                }
            }
            return Commit();
        }

        public int RerollCost(int index)
        {
            return 10 + Array.FindAll(Inventory[index].Locked, value => value).Length * 15;
        }

        public bool ToggleOption(int index, int option)
        {
            if (!AtPort(index) || option < 0 || option >= Inventory[index].Locked.Length)
            {
                return false;
            }
            Outfit gear = Inventory[index];
            gear.Locked[option] = !gear.Locked[option];
            return Commit();
        }

        public bool Reroll(int index)
        {
            if (!AtPort(index) || Coins < RerollCost(index) || Array.TrueForAll(Inventory[index].Locked, value => value))
            {
                return false;
            }
            Coins -= RerollCost(index);
            DrawOptions(Inventory[index]);
            return Commit();
        }

        private Outfit DrawOutfit(int slot, int grade)
        {
            Outfit gear = new Outfit
            {
                Slot = slot,
                Grade = grade,
                Options = new int[OptionCounts[grade]],
                Locked = new bool[OptionCounts[grade]]
            };
            DrawOptions(gear);
            return gear;
        }

        private void DrawOptions(Outfit gear)
        {
            int[] counts = new int[OptionNames.Length];
            for (int i = 0; i < gear.Options.Length; i++)
            {
                if (gear.Locked[i])
                {
                    counts[gear.Options[i]]++;
                }
            }
            List<int> choices = new List<int>();
            for (int i = 0; i < gear.Options.Length; i++)
            {
                if (gear.Locked[i])
                {
                    continue;
                }
                choices.Clear();
                for (int option = 0; option < counts.Length; option++)
                {
                    if (counts[option] < 2)
                    {
                        choices.Add(option);
                    }
                }
                gear.Options[i] = choices[Draw(choices.Count)];
                counts[gear.Options[i]]++;
            }
        }

        private int BaseValue(Outfit gear)
        {
            int value = 2 * (gear.Grade + 1) + Levels[gear.Slot];
            return gear.Slot == 0 ? value * 3 : value;
        }

        private int OptionValue(Outfit gear) => gear.Grade + 1 + Levels[gear.Slot] / 5;

        private static string StatLabel(int stat, int amount)
        {
            return OptionNames[stat] + " +" + amount + (stat >= 2 ? "%" : "");
        }

        public string GearBase(Outfit gear) => StatLabel(gear.Slot, BaseValue(gear));
        public string Option(Outfit gear, int option) => StatLabel(gear.Options[option], OptionValue(gear));

        public string GearUnique(Outfit gear)
        {
            if (gear.Grade < 3)
            {
                return "";
            }
            return gear.Grade == 3 ? HeroSkills[gear.Slot] : LegendSkills[gear.Slot];
        }

        private bool Unique(int slot, int grade)
        {
            return Equipped[slot] >= 0 && Inventory[Equipped[slot]].Grade == grade;
        }

        private int Stat(int stat)
        {
            int total = 0;
            foreach (int index in Equipped)
            {
                if (index < 0)
                {
                    continue;
                }
                Outfit gear = Inventory[index];
                if (gear.Slot == stat)
                {
                    total += BaseValue(gear);
                }
                foreach (int option in gear.Options)
                {
                    if (option == stat)
                    {
                        total += OptionValue(gear);
                    }
                }
            }
            return total;
        }
    }
}
