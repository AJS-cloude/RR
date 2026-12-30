using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        public static readonly string[] PotionNames = { "체력", "탄약", "정화", "공격", "방어" };
        public RewardPack Chosen => Selected >= 0 ? Packs[Selected] : null;
        public Product Pending
        {
            get
            {
                if (Phase != VoyagePhase.Claim)
                {
                    return null;
                }
                return Buying >= 0 ? Stock[Buying] : Chosen.Items[0];
            }
        }

        private void DrawPack()
        {
            RewardPack pack = new RewardPack();
            int gold = 25 + Draw(16) + Floor;
            int tier = -1;
            switch (Stop)
            {
                case StopKind.Normal:
                    // 준정예를 이긴 일반전은 골드가 절반 늘어난다.
                    if (SemiAt(Floor) != TurnRole.None)
                    {
                        gold = gold * 3 / 2;
                    }
                    if (Draw(100) < 10)
                    {
                        tier = 0;
                    }
                    break;
                case StopKind.Elite:
                    gold *= 2;
                    DrawChoices(pack, 0, 3);
                    if (Draw(100) < 45)
                    {
                        tier = Draw(100) < 25 + Difficulty * 5 ? 1 : 0;
                    }
                    break;
                case StopKind.Boss:
                    gold *= 4;
                    DrawChoices(pack, 2, 4);
                    if (Draw(100) < 70)
                    {
                        tier = Draw(1000) < 5 + Difficulty * 2 ? 2 : 1;
                    }
                    break;
                case StopKind.Special:
                    TreasureKind treasure = TreasureAt(Floor, Step(Floor));
                    DrawChoices(pack, treasure == TreasureKind.Vault ? 2 : 1, 4);
                    pack.Items.Add(EquipmentProduct(Draw(RuneRules.GearSlots), DrawGrade()));
                    if (treasure == TreasureKind.Ship)
                    {
                        pack.Items.Add(EquipmentProduct(Draw(RuneRules.GearSlots), DrawGrade()));
                    }
                    pack.Coins = (treasure == TreasureKind.Mine ? 10 + Draw(11) : 5 + Draw(6)) * (Difficulty + 1);
                    break;
            }

            pack.Gold = gold * (100 + Difficulty * 20) / 100;
            if (tier >= 0)
            {
                pack.Items.Add(new Product
                {
                    Kind = ProductKind.Weapon, Code = Draw(12) + tier * 12,
                    WeaponSockets = RuneRules.RollWeaponSockets(tier + 1, ref RuneState)
                });
            }
            if (Draw(100) < 30)
            {
                pack.Items.Add(new Product { Kind = ProductKind.Potion, Code = Draw(5) });
            }
            DrawRuneReward(pack);
            Packs.Add(pack);
        }

        private void DrawChoices(RewardPack pack, int min, int max)
        {
            List<int> excluded = Packs.Count == 0 ? null : Packs[Packs.Count - 1].Relics;
            while (pack.Relics.Count < 3)
            {
                int id = DrawRelic(min, max, excluded, pack.Relics);
                if (id < 0)
                {
                    break;
                }
                pack.Relics.Add(id);
            }
        }

        private Product EquipmentProduct(int slot, int grade)
        {
            Outfit gear = DrawOutfit(slot, grade);
            gear.Sockets = new RuneSockets(RuneRules.RollGearSockets(slot, grade, ref RuneState));
            return new Product
            {
                Kind = ProductKind.Equipment,
                Code = slot + RuneRules.GearSlots * grade,
                Gear = gear
            };
        }

        public bool SelectPack(int index)
        {
            if (Phase != VoyagePhase.Reward || PendingAd != 0 || index < 0 || index >= Packs.Count)
            {
                return false;
            }

            Selected = index;
            Gold += Chosen.Gold;
            Coins += Chosen.Coins;
            Chosen.Items.AddRange(Chosen.Runes);
            Chosen.Runes.Clear();
            if (Chosen.Relics.Count > 0)
            {
                Phase = VoyagePhase.Relic;
            }
            else
            {
                GiveItems();
            }
            return Commit();
        }

        public bool ChooseRelic(int index)
        {
            if (Phase != VoyagePhase.Relic || index < -1 || index >= Chosen.Relics.Count)
            {
                return false;
            }
            if (index >= 0)
            {
                AcquireRelic(Chosen.Relics[index]);
            }
            GiveItems();
            return Commit();
        }

        private void GiveItems()
        {
            while (Chosen.Items.Count > 0)
            {
                if (!GiveIfRoom(Chosen.Items[0]))
                {
                    Phase = VoyagePhase.Claim;
                    return;
                }
                Chosen.Items.RemoveAt(0);
            }
            Selected = -1;
            Packs.Clear();
            if (CompletedFloor >= FinalFloor || UpdatePending)
            {
                // 마지막 보스나 업데이트 대기 전투의 보상까지 잔액에 넣은 뒤 자발 종료와 같은 전액 환산으로 끝낸다.
                Settle(false);
                return;
            }
            ToMap();
        }

        private bool GiveIfRoom(Product product)
        {
            switch (product.Kind)
            {
                case ProductKind.Weapon:
                    if (Weapons.Count >= 6)
                    {
                        return false;
                    }
                    AcquireWeapon(product.Code, Weapons.Count, product.WeaponSockets);
                    return true;
                case ProductKind.Potion:
                    int slot = Array.IndexOf(Potions, -1);
                    if (slot < 0)
                    {
                        return false;
                    }
                    Potions[slot] = product.Code;
                    return true;
                case ProductKind.Relic:
                    AcquireRelic(product.Code);
                    return true;
                case ProductKind.Rune:
                    return GiveRune(product);
                default:
                    return false;
            }
        }

        /// <summary>무기·포션은 교체 칸, 장비는 0 즉시 착용 / 1 보관, 룬은 원소 후보나 버릴 가방 룬이다.</summary>
        public bool Accept(int index = 0)
        {
            if (Phase != VoyagePhase.Claim || index < 0 || (Buying >= 0 && Gold < Price(Pending)))
            {
                return false;
            }
            Product product = Pending;
            switch (product.Kind)
            {
                case ProductKind.Weapon:
                    if (index >= Weapons.Count)
                    {
                        return false;
                    }
                    AcquireWeapon(product.Code, index, product.WeaponSockets);
                    break;
                case ProductKind.Potion:
                    if (index >= Potions.Length)
                    {
                        return false;
                    }
                    Potions[index] = product.Code;
                    break;
                case ProductKind.Equipment:
                    if (index > 1)
                    {
                        return false;
                    }
                    Inventory.Add(CopyGear(product.Gear));
                    if (index == 0)
                    {
                        Equipped[product.Gear.Slot] = Inventory.Count - 1;
                        RunesChanged();
                    }
                    break;
                case ProductKind.Rune:
                    return AcceptRune(product, index);
                default:
                    return false;
            }
            return FinishClaim(true);
        }

        public bool Decline()
        {
            if (Phase != VoyagePhase.Claim || (Buying < 0 && Pending.Kind == ProductKind.Equipment))
            {
                return false;
            }
            return FinishClaim(false);
        }

        private bool FinishClaim(bool accepted)
        {
            if (Buying >= 0)
            {
                if (accepted)
                {
                    Pay(Stock[Buying], Price(Stock[Buying]));
                }
                Buying = -1;
                Phase = VoyagePhase.Shop;
            }
            else
            {
                Chosen.Items.RemoveAt(0);
                GiveItems();
            }
            return Commit();
        }
    }
}
