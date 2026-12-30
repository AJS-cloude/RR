using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        private static readonly ProductKind[] Guarantees =
        {
            ProductKind.Weapon, ProductKind.Weapon, ProductKind.Equipment, ProductKind.Relic,
            ProductKind.Potion, ProductKind.Potion
        };
        private static readonly int[] PotionPrices = { 18, 20, 25, 30, 22 };
        private static readonly int[] GradePrices = { 30, 50, 80, 125, 190 };
        public int Discount(Product product) => Math.Min(70, product.Discount + Bonus(8, 20) + ShopDeal);
        public int Price(Product product) => (product.BasePrice * (100 - Discount(product)) + 99) / 100;
        public int RefreshCost => 10 + GoldRefreshes * 5;
        public bool CanRefresh => Phase == VoyagePhase.Shop && PendingAd == 0 &&
            Stock.Exists(item => !item.Locked && !item.Sold);

        private void OpenShop()
        {
            Phase = VoyagePhase.Shop;
            GoldRefreshes = 0;
            Stock.Clear();
            for (int i = 0; i < 10; i++)
            {
                Stock.Add(new Product());
            }
            for (int i = 0; i < Carried.Count; i++)
            {
                Stock[Guarantees.Length + i] = Carried[i];
            }
            Carried.Clear();
            RefreshStock();
        }

        private bool Listed(ProductKind kind, int code)
        {
            return Stock.Exists(item => item != null && !item.Sold && item.Kind == kind && item.Code == code);
        }

        private Product NextProduct(ProductKind kind)
        {
            List<int> choices = new List<int>();
            switch (kind)
            {
                case ProductKind.Weapon:
                    int chance = Draw(1000);
                    int tier = chance < 100 + Difficulty * 25 ? 1 : 0;
                    if (chance < 3 + Difficulty)
                    {
                        tier = 2;
                    }
                    // 진열은 10칸이라 한 티어의 12종이 모두 걸려 있는 일은 없다.
                    for (int code = tier * 12; code < tier * 12 + 12; code++)
                    {
                        if (!Listed(kind, code))
                        {
                            choices.Add(code);
                        }
                    }
                    int picked = choices[Draw(choices.Count)];
                    return new Product
                    {
                        Kind = kind, Code = picked,
                        WeaponSockets = RuneRules.RollWeaponSockets(picked / 12 + 1, ref RuneState)
                    };
                case ProductKind.Potion:
                    for (int code = 0; code < PotionNames.Length; code++)
                    {
                        if (!Listed(kind, code))
                        {
                            choices.Add(code);
                        }
                    }
                    if (choices.Count == 0)
                    {
                        return null;
                    }
                    return new Product { Kind = kind, Code = choices[Draw(choices.Count)] };
                case ProductKind.Equipment:
                    int grade = DrawGrade();
                    for (int slot = 0; slot < RuneRules.GearSlots; slot++)
                    {
                        if (!Listed(kind, slot + RuneRules.GearSlots * grade))
                        {
                            choices.Add(slot);
                        }
                    }
                    if (choices.Count == 0)
                    {
                        for (int code = 0; code < RuneRules.GearSlots * GradeNames.Length; code++)
                        {
                            if (!Listed(kind, code))
                            {
                                choices.Add(code);
                            }
                        }
                        int key = choices[Draw(choices.Count)];
                        return EquipmentProduct(key % RuneRules.GearSlots, key / RuneRules.GearSlots);
                    }
                    return EquipmentProduct(choices[Draw(choices.Count)], grade);
                default:
                    foreach (Product item in Stock)
                    {
                        if (item != null && !item.Sold && item.Kind == ProductKind.Relic)
                        {
                            choices.Add(item.Code);
                        }
                    }
                    int id = DrawRelic(0, 4, choices, null);
                    return id < 0 ? null : new Product { Kind = kind, Code = id };
            }
        }

        private static int ListPrice(Product item)
        {
            switch (item.Kind)
            {
                case ProductKind.Weapon:
                    // T1 무기만 올린 시험값(30 → 60).
                    int tierPrice = item.Code < 12 ? 60 : GradePrices[item.Code / 12 * 2];
                    return tierPrice + item.Code % 12;
                case ProductKind.Equipment:
                    return GradePrices[item.Gear.Grade] + item.Gear.Slot * 3;
                case ProductKind.Relic:
                    return GradePrices[RelicGrade(item.Code)] + item.Code % 4;
                default:
                    return PotionPrices[item.Code];
            }
        }

        private Product DrawProduct(int index)
        {
            ProductKind kind = index < Guarantees.Length ? Guarantees[index] : (ProductKind)Draw(4);
            for (int attempt = 0; attempt < 4; attempt++)
            {
                Product product = NextProduct(kind);
                if (product != null)
                {
                    product.BasePrice = ListPrice(product);
                    product.Discount = Draw(100) < 30 ? 10 * (1 + Draw(6)) : 0;
                    return product;
                }
                kind = (ProductKind)(((int)kind + 1) % 4);
            }
            return new Product { Sold = true };
        }

        private void RefreshStock()
        {
            // 재추첨 전에 대상 칸만 비워 이월·잠금 상품과의 중복을 먼저 제외한다.
            for (int i = 0; i < Stock.Count; i++)
            {
                if (!Stock[i].Sold && !Stock[i].Locked)
                {
                    Stock[i] = null;
                }
            }
            for (int i = 0; i < Stock.Count; i++)
            {
                if (Stock[i] == null)
                {
                    Stock[i] = DrawProduct(i);
                }
            }
        }

        public bool Refresh()
        {
            if (!CanRefresh || Gold < RefreshCost)
            {
                return false;
            }
            Gold -= RefreshCost;
            GoldRefreshes++;
            RefreshStock();
            return Commit();
        }

        private bool Available(int index)
        {
            return Phase == VoyagePhase.Shop && PendingAd == 0 && index >= 0 && index < Stock.Count && !Stock[index].Sold;
        }

        public bool LockStock(int index)
        {
            if (!Available(index))
            {
                return false;
            }
            Stock[index].Locked = !Stock[index].Locked;
            return Commit();
        }

        private void Pay(Product item, int cost)
        {
            Gold -= cost;
            item.Sold = true;
            item.Locked = false;
        }

        public bool Buy(int index)
        {
            if (!Available(index) || Gold < Price(Stock[index]))
            {
                return false;
            }

            Product item = Stock[index];
            int cost = Price(item);
            if (GiveIfRoom(item))
            {
                Pay(item, cost);
            }
            else
            {
                Buying = index;
                Phase = VoyagePhase.Claim;
            }
            return Commit();
        }

        public static bool CanCarry(Product item) => !item.Sold && item.Locked && !item.Carried;

        public bool LeaveShop()
        {
            if (Phase != VoyagePhase.Shop || PendingAd != 0)
            {
                return false;
            }
            ShopDeal = 0;
            List<Product> locked = Stock.FindAll(CanCarry);
            if (locked.Count > 3)
            {
                Phase = VoyagePhase.Carry;
            }
            else
            {
                SaveCarry(locked);
            }
            return Commit();
        }

        public bool ConfirmCarry(int[] indices)
        {
            if (Phase != VoyagePhase.Carry || indices == null || indices.Length > 3)
            {
                return false;
            }
            List<Product> selected = new List<Product>();
            foreach (int index in indices)
            {
                if (index < 0 || index >= Stock.Count || !CanCarry(Stock[index]) || selected.Contains(Stock[index]))
                {
                    return false;
                }
                selected.Add(Stock[index]);
            }
            SaveCarry(selected);
            return Commit();
        }

        private void SaveCarry(List<Product> selected)
        {
            foreach (Product item in selected)
            {
                item.Carried = true;
                Carried.Add(item);
            }
            Stock.Clear();
            ToMap();
        }
    }
}
