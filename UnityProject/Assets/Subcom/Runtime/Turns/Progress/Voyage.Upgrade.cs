using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        private const int OldGearSlots = 3;

        /// <summary>
        /// 장비가 3부위였던 기록을 5부위로 바꾼다. 검사 전에 호출한다.
        /// 이미 5부위면 아무것도 하지 않아 두 번 불러도 지급은 한 번이다.
        /// </summary>
        public void UpgradeGear()
        {
            if (Equipped?.Length != OldGearSlots || Levels?.Length != OldGearSlots || Inventory == null)
            {
                return;
            }
            int chestLevel = Levels[RuneRules.ChestSlot];
            Array.Resize(ref Levels, RuneRules.GearSlots);
            Levels[RuneRules.HeadSlot] = chestLevel;
            Levels[RuneRules.LegsSlot] = chestLevel;

            int chest = Equipped[RuneRules.ChestSlot];
            Array.Resize(ref Equipped, RuneRules.GearSlots);
            Equipped[RuneRules.HeadSlot] = -1;
            Equipped[RuneRules.LegsSlot] = -1;
            int grade = GrantGrade(chest);
            if (grade >= 0)
            {
                Grant(RuneRules.HeadSlot, grade);
                Grant(RuneRules.LegsSlot, grade);
            }

            // 장비 상품 번호는 부위 수를 곱해 만들므로 진열과 보상의 번호를 다시 매긴다.
            Renumber(Stock);
            Renumber(Carried);
            foreach (RewardPack pack in Packs ?? new List<RewardPack>())
            {
                Renumber(pack?.Items);
            }
        }

        // 옛 조각 교환은 3개에 보석 10개였다. 같은 비율로 바꾸고 소수는 버린다. 시험값이다.
        public const int ShardsPerTrade = 3;
        public const int GemsPerTrade = 10;

        /// <summary>업데이트 때문에 이번 전투와 보상까지 마치면 정산할 항해다. 저장한다.</summary>
        public bool UpdatePending;

        /// <summary>업데이트 정산을 아직 알리지 않았다. 확인을 누를 때까지 저장해 다시 켜도 보인다.</summary>
        public bool UpdateNotice;

        /// <summary>그 정산에서 돌려준 출항비 보석. 안내에 쓴다.</summary>
        public int UpdateRefund;

        // 전투 중이거나 승리 보상을 다 받기 전이다. 상점 구매의 교체 칸(Buying)은 전투가 아니다.
        private bool FightOpen => Phase == VoyagePhase.Fight || Phase == VoyagePhase.FirstChoice ||
            Phase == VoyagePhase.Reward || Phase == VoyagePhase.Relic ||
            (Phase == VoyagePhase.Claim && Buying < 0);

        /// <summary>
        /// 진행 중인 항해를 끝내야 하는 저장 변환에서 호출한다. 전투 중이면 그 전투와 보상을 마친 뒤,
        /// 아니면 바로 도달 층으로 정산하고 출항비를 돌려준다. 여러 번 불러도 정산은 한 번이다.
        /// </summary>
        public void SettleForUpdate()
        {
            if (!Active)
            {
                return;
            }
            UpdatePending = true;
            if (!FightOpen)
            {
                Settle(false);
            }
        }

        // Settle만 부른다. 마지막 보스까지 마친 항해는 업데이트가 끊은 것이 아니라 반환하지 않는다.
        private void FinishUpdate()
        {
            if (!UpdatePending)
            {
                return;
            }
            // 할인 여부는 저장에 없어 정가를 돌려준다(2026-12-30 사용자 결정).
            int refund = Cleared || LastLoadout <= 0 ? 0 : BaseStartCost((LastLoadout - 1) / RegistryCells);
            Coins = (int)Math.Min(WealthLimit, (long)Coins + refund);
            UpdatePending = false;
            UpdateNotice = true;
            UpdateRefund = refund;
        }

        /// <summary>
        /// 무기 속성이 있던 기록을 바꾼다. 검사를 통과한 기록에만 호출한다.
        /// 속성 조각은 바로 보석이 된다.
        /// </summary>
        public void RetireElements()
        {
            SettleForUpdate();

            long shards = 0;
            for (int i = 0; i < Shards.Length; i++)
            {
                shards += Shards[i];
                Shards[i] = 0;
            }
            Coins = (int)Math.Min(WealthLimit, Coins + shards * GemsPerTrade / ShardsPerTrade);
        }

        // 지급 등급. 착용한 방어구를 따르고, 착용이 없으면 보유한 방어구 중 가장 높은 등급이다. 없으면 -1.
        // 잘못된 착용 번호는 고치지 않고 이어지는 검사에서 거부한다.
        private int GrantGrade(int worn)
        {
            if (worn >= 0)
            {
                return worn < Inventory.Count && Inventory[worn]?.Slot == RuneRules.ChestSlot ? Inventory[worn].Grade : -1;
            }
            int best = -1;
            foreach (Outfit gear in Inventory)
            {
                if (gear?.Slot == RuneRules.ChestSlot)
                {
                    best = Math.Max(best, gear.Grade);
                }
            }
            return best;
        }

        private void Grant(int slot, int grade)
        {
            Inventory.Add(new Outfit { Slot = slot, Grade = grade, Granted = true });
            Equipped[slot] = Inventory.Count - 1;
        }

        private static void Renumber(List<Product> items)
        {
            foreach (Product item in items ?? new List<Product>())
            {
                if (item?.Kind == ProductKind.Equipment && item.Gear != null)
                {
                    item.Code = item.Gear.Slot + RuneRules.GearSlots * item.Gear.Grade;
                }
            }
        }
    }
}
