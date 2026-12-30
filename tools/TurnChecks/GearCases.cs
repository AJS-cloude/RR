using System.Linq;
using static Subcom.Turns.ProgressCases;

namespace Subcom.Turns
{
    /// <summary>장비 5부위와 이전 3부위 기록의 변환 검사.</summary>
    public static class GearCases
    {
        public static void Run()
        {
            MaxHpNeverDrops();
            ConvertsOnce();
            GrantedGear();
            NoChest();
        }

        // 3부위 기록. 옵션은 최대 HP가 아닌 것만 넣어 기본 능력치를 비교한다.
        private static Voyage Old(int grade, int level, bool worn = true)
        {
            int[] options = grade < 2 ? new[] { 1 } : grade < 4 ? new[] { 1, 1 } : new[] { 1, 1, 2 };
            var run = new Voyage
            {
                Equipped = new[] { worn ? 0 : -1, -1, -1 },
                Levels = new[] { level, 3, 12 }
            };
            run.Inventory.Add(new Outfit { Slot = 0, Grade = grade, Options = options, Locked = new bool[options.Length] });
            return run;
        }

        private static void MaxHpNeverDrops()
        {
            for (int grade = 0; grade < 5; grade++)
            {
                for (int level = 0; level <= 25; level++)
                {
                    int before = 100 + 3 * (2 * (grade + 1) + level);
                    Voyage run = Old(grade, level);
                    run.UpgradeGear();
                    Check(run.IsValid() && run.MaxHp >= before, $"HP가 줄지 않음 {grade}/{level}");
                }
            }
            Voyage low = Old(0, 0);
            low.UpgradeGear();
            Check(low.MaxHp == 100 + 3 + 2 + 2, "일반 0강 올림");
            Voyage high = Old(4, 25);
            high.UpgradeGear();
            Check(high.MaxHp == 100 + 53 + 27 + 27, "전설 25강 올림");
        }

        private static void ConvertsOnce()
        {
            Voyage run = Old(3, 7);
            run.Stock.Add(new Product
            {
                Kind = ProductKind.Equipment, Code = 1 + 3 * 2,
                Gear = new Outfit { Slot = 1, Grade = 2, Options = new[] { 0, 1 }, Locked = new bool[2] }
            });
            run.UpgradeGear();
            run.UpgradeGear();
            Check(run.Inventory.Count == 3 && run.Stock[0].Code == 1 + 5 * 2, "지급과 상품 번호는 한 번");
            Check(run.Equipped.SequenceEqual(new[] { 0, -1, -1, 1, 2 }), "지급분 장착");
            Check(run.Levels.SequenceEqual(new[] { 7, 3, 12, 7, 7 }), "흉갑 강화 단계 복사");
            Check(run.Inventory.Skip(1).All(gear => gear.Granted && gear.Grade == 3 && gear.Options.Length == 0 &&
                run.GearUnique(gear) == ""), "같은 등급, 옵션과 고유 효과 없음");
        }

        private static void GrantedGear()
        {
            Voyage run = Old(2, 0);
            run.Coins = 500;
            run.Materials = 500;
            run.UpgradeGear();
            run = Reload(run);
            int materials = run.Materials;
            Check(!run.Dismantle(1) && !run.Dismantle(2) && run.Inventory.Count == 3 && run.Materials == materials,
                "지급분은 분해할 수 없음");
            Check(!run.Reroll(1) && !run.ToggleOption(1, 0) && run.Coins == 500, "지급분은 재설정할 수 없음");
            Check(run.Enhance(RuneRules.HeadSlot) && run.Levels[RuneRules.HeadSlot] == 1, "머리 강화");
            Check(run.Unequip(RuneRules.LegsSlot) && run.Equip(2) && run.Equipped[RuneRules.LegsSlot] == 2, "다리 재착용");
            run.Inventory[1].Options = new[] { 0 };
            run.Inventory[1].Locked = new bool[1];
            Check(!run.IsValid(), "옵션이 붙은 지급분 거부");
            run.Inventory[1] = new Outfit { Slot = RuneRules.NecklaceSlot, Granted = true };
            run.Equipped[RuneRules.HeadSlot] = -1;
            Check(!run.IsValid(), "지급분은 머리와 다리뿐");
        }

        private static void NoChest()
        {
            Voyage run = Old(1, 9, false);
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 3, Options = new[] { 1, 1 }, Locked = new bool[2] });
            run.Inventory.Add(new Outfit { Slot = 0, Grade = 0, Options = new[] { 1 }, Locked = new bool[1] });
            run.UpgradeGear();
            run.UpgradeGear();
            Check(run.IsValid() && run.Inventory.Count == 5 && run.Equipped.SequenceEqual(new[] { -1, -1, -1, 3, 4 }) &&
                run.Inventory[3].Grade == 3 && run.Inventory[4].Grade == 3 &&
                run.Levels.SequenceEqual(new[] { 9, 3, 12, 9, 9 }), "착용이 없으면 가장 높은 보유 등급으로 지급");
            // 나중에 흉갑을 입으면 이전 방어구보다 HP가 낮지 않다.
            Check(run.Equip(1) && run.MaxHp >= 100 + 3 * (2 * 4 + 9), "보유 방어구 착용 HP");

            Voyage bare = new Voyage { Equipped = new[] { -1, -1, -1 }, Levels = new[] { 9, 3, 12 } };
            bare.UpgradeGear();
            Check(bare.IsValid() && bare.Inventory.Count == 0 &&
                bare.Equipped.SequenceEqual(new[] { -1, -1, -1, -1, -1 }), "방어구가 없으면 지급 없음");
        }
    }
}
