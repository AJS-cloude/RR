using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        // 변조한 저장의 과대값이 덧셈과 곱셈에서 음수로 넘치지 않게 하는 한계. 정상 진행으로는 닿지 않는다.
        public const int WealthLimit = 1_000_000_000;
        private const int CounterLimit = 2_000_000_000;
        private const int PriceLimit = 100_000;
        private const int RewardLimit = 1_000_000;

        /// <summary>
        /// 읽은 기록을 검사하기 전에 고칠 수 있는 값만 맞춘다. 업데이트로 최대 HP가 낮아졌을 때
        /// 정상 사용자의 기록 전체가 거부되지 않게 한다. 0 이하와 음수는 고치지 않고 거부한다.
        /// </summary>
        public void FitLimits()
        {
            FillSockets();
            Coins = Math.Min(Coins, WealthLimit);
            Gold = Math.Min(Gold, WealthLimit);
            Materials = Math.Min(Materials, WealthLimit);
            for (int i = 0; Shards != null && i < Shards.Length; i++)
            {
                Shards[i] = Math.Min(Shards[i], WealthLimit);
            }
            FitPort();
            // 끝난 항해에는 정산 대기가 없다.
            UpdatePending &= Active;
            // 표시용 기록 때문에 저장 전체를 버리지 않는다. 음수는 고치지 않고 거부한다.
            if (DifficultyBest?.Length != DifficultyCount)
            {
                DifficultyBest = new int[DifficultyCount];
            }
            for (int i = 0; i < DifficultyCount; i++)
            {
                DifficultyBest[i] = Math.Min(DifficultyBest[i], FinalFloor);
            }
            // 30층 상한이 생기기 전의 기록이 끝난 항해의 층수 때문에 통째로 거부되지 않게 한다.
            if (!Active)
            {
                Reached = Math.Min(Reached, FinalFloor);
                Floor = Math.Min(Floor, FinalFloor);
                CompletedFloor = Math.Min(CompletedFloor, FinalFloor);
            }
            // 최대 HP는 장비와 유물을 참조하므로 그 값이 정상일 때만 계산한다.
            if (Active && Hp > 0 && Relics != null && ValidInventory() && ValidRunes())
            {
                Hp = Math.Min(Hp, MaxHp);
            }
        }

        /// <summary>저장 후보를 선택하기 전에 거래와 선택 대기의 참조까지 검사한다.</summary>
        public bool IsValid()
        {
            if ((uint)Phase > (uint)VoyagePhase.Result || (uint)Stop > (uint)StopKind.Event ||
                (uint)PreviousStop > (uint)StopKind.Event || (uint)Difficulty > 3 ||
                (uint)UnlockedDifficulty > 3 || Difficulty > UnlockedDifficulty ||
                TransactionId < 0 || RunId < 0 || SettlementId < 0 || SettlementId > RunId ||
                Active != (RunId > SettlementId) || Coins < 0 || Materials < 0 || Gold < 0 ||
                TransactionId > CounterLimit || RunId > CounterLimit || Reached > FinalFloor ||
                Floor < 0 || Reached < Floor || CompletedFloor < 0 || CompletedFloor > Floor ||
                Frontier < 0 || (Frontier > 0 && (!(Phase == VoyagePhase.Map ||
                (Phase == VoyagePhase.Rest && BeforeBoss)) || Floor != CompletedFloor ||
                Frontier < Floor || Frontier != Reached - 1)) ||
                GateFloor < 0 || GateFloor > FinalFloor || GateFloor % SectionFloors != 0 ||
                (uint)Fever > 150 || (uint)RestPower > PriceLimit || (uint)GoldRefreshes > PriceLimit ||
                Ads?.Length != 3 || !Array.TrueForAll(Ads, count => (uint)count <= 3) ||
                Weapons == null || Potions == null || Routes == null || Relics == null || RelicHistory == null ||
                Stock == null || Packs == null || Carried == null || !ValidInventory() || !ValidRunes() ||
                Steps == null || !Steps.TrueForAll(node => node >= -1 && node < MaxNodes))
            {
                return false;
            }
            if (SeenTips < 0 || (uint)ChartRule > NewChartRule || (uint)RosterRule > 2 || (uint)RosterSet > NewRosterSet ||
BestFloor < 0 ||
                (uint)LastLoadout > 180 || Milestones < 0 || MilestoneBonus < 0 || !ValidEffects() || !ValidPort() ||
                DifficultyBest?.Length != DifficultyCount ||
                !Array.TrueForAll(DifficultyBest, floor => (uint)floor <= FinalFloor) ||
                (uint)DifficultyClears >= 1 << DifficultyCount)
            {
                return false;
            }
            if (!ValidRelics(RelicHistory) || !ValidRelics(Relics) || !Relics.TrueForAll(RelicHistory.Contains) ||
                Potions.Length != 3 + Bonus(5, 1) + Bonus(9, 1) ||
                !Array.TrueForAll(Potions, id => id >= -1 && id < PotionNames.Length) ||
                !Weapons.TrueForAll(w => w != null && (uint)w.Charge <= PriceLimit && Owns(w.Code) &&
                    (!w.Tuned || w.Code >= 12)) ||
                !Array.TrueForAll(Routes, node => (uint)node <= (uint)StopKind.Event))
            {
                return false;
            }
            if (Active)
            {
                if (Weapons.Count < 1 || Weapons.Count > 6 || Hp <= 0 || Hp > MaxHp ||
                    Routes.Length < 1 || Routes.Length > 3 || (Phase != VoyagePhase.Map && Floor == 0))
                {
                    return false;
                }
                if (Phase == VoyagePhase.Fight &&
                    ((uint)Branch >= Routes.Length || Stop != Routes[Branch] || Stop > StopKind.Boss ||
                     CompletedFloor >= Floor))
                {
                    return false;
                }
            }
            else if (Weapons.Count != 0 || RelicHistory.Count != 0 || Carried.Count != 0 || Routes.Length != 0)
            {
                return false;
            }
            if (PendingAd != 0 && (PendingAd != TransactionId ||
                (Phase == VoyagePhase.Port ? !CanPortAd : Ads[AdGroup] <= 0 ||
                (Phase != VoyagePhase.Shop && Phase != VoyagePhase.Reward))))
            {
                return false;
            }
            return ValidSales() && ValidRewards() && ValidReplacement();
        }

        private bool ValidReplacement()
        {
            if (Phase != VoyagePhase.Claim)
            {
                return true;
            }
            // 빈 칸이 있으면 즉시 지급된다. 교체 화면은 모든 칸이 실제 물품임을 전제로 한다.
            switch (Pending.Kind)
            {
                case ProductKind.Equipment: return true;
                // 원소 선택이거나 가방 교체다. 교체 중에도 룬을 끼워 자리가 날 수 있어 가득인지 보지 않는다.
                case ProductKind.Rune: return true;
                case ProductKind.Weapon: return Weapons.Count == 6;
                case ProductKind.Potion: return Array.IndexOf(Potions, -1) == -1;
                default: return false;
            }
        }

        private bool ValidInventory()
        {
            if (Registered?.Length != 180 || Direct?.Length != 36 || !Owns(2) || !Direct[2] ||
                Shards?.Length != 12 || !Array.TrueForAll(Shards, value => value >= 0) ||
                Levels?.Length != RuneRules.GearSlots || !Array.TrueForAll(Levels, level => (uint)level <= 25) ||
                Inventory == null || !Inventory.TrueForAll(ValidGear) || Equipped?.Length != RuneRules.GearSlots)
            {
                return false;
            }
            for (int slot = 0; slot < RuneRules.GearSlots; slot++)
            {
                int index = Equipped[slot];
                if (index < -1 || index >= Inventory.Count || (index >= 0 && Inventory[index].Slot != slot))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool ValidGear(Outfit gear)
        {
            if (gear == null || (uint)gear.Slot >= RuneRules.GearSlots || (uint)gear.Grade >= 5)
            {
                return false;
            }
            // 칸 수가 없는 것은 이전 기록이며 기본 칸으로 채운다.
            int sockets = gear.Sockets?.Ids?.Length ?? 0;
            if (sockets != 0 && (sockets < RuneRules.BaseGearSockets(gear.Slot, gear.Grade) ||
                sockets > RuneRules.MaxGearSockets(gear.Slot)))
            {
                return false;
            }
            // 지급분은 옵션 없는 머리와 다리뿐이다.
            if (gear.Granted)
            {
                return gear.Slot >= RuneRules.HeadSlot && gear.Options?.Length == 0 && gear.Locked?.Length == 0;
            }
            return gear.Options?.Length == OptionCounts[gear.Grade] && gear.Locked?.Length == gear.Options.Length &&
                Array.TrueForAll(gear.Options, option => (uint)option < OptionNames.Length) &&
                (gear.Options.Length != 3 || gear.Options[0] != gear.Options[1] || gear.Options[1] != gear.Options[2]);
        }

        private static bool ValidRelics(List<int> ids)
        {
            return ids != null && ids.TrueForAll(id => (uint)id < RelicNames.Length) &&
                new HashSet<int>(ids).Count == ids.Count;
        }

        private static bool ValidProduct(Product item)
        {
            if (item == null || item.Code < 0 || (uint)item.BasePrice > PriceLimit || (uint)item.Discount > 70 ||
                (uint)item.WeaponSockets > RuneRules.MaxWeaponSockets)
            {
                return false;
            }
            switch (item.Kind)
            {
                case ProductKind.Weapon: return item.Code < 36;
                case ProductKind.Equipment: return ValidGear(item.Gear) && EmptySockets(item.Gear);
                case ProductKind.Relic: return item.Code < RelicNames.Length;
                case ProductKind.Potion: return item.Code < PotionNames.Length;
                case ProductKind.Rune:
                    return item.Code < RuneRules.CodeCount && (uint)item.RuneOther <= RuneRules.CodeCount &&
                        (item.RuneOther == 0 ||
                         RuneRules.ElementOf(item.RuneOther - 1) != RuneRules.ElementOf(item.Code));
                default: return false;
            }
        }

        private bool ValidListing(Product item)
        {
            // 항해 상점은 룬을 팔지 않는다.
            return ValidProduct(item) && item.Kind != ProductKind.Rune && (item.Sold || (item.BasePrice > 0 &&
                (item.Kind != ProductKind.Relic || !RelicHistory.Contains(item.Code))));
        }

        private bool ValidSales()
        {
            bool shopping = Phase == VoyagePhase.Shop || Phase == VoyagePhase.Carry || Buying >= 0;
            if (Stock.Count != (shopping ? 10 : 0) || !Stock.TrueForAll(ValidListing) ||
                Carried.Count > 3 || !Carried.TrueForAll(item => ValidListing(item) && item.Carried && item.Locked && !item.Sold) ||
                (shopping && (Stop != StopKind.Shop || Carried.Count != 0)))
            {
                return false;
            }
            return Buying == -1 || (Phase == VoyagePhase.Claim && (uint)Buying < Stock.Count &&
                !Stock[Buying].Sold && Stock[Buying].Kind != ProductKind.Relic && Gold >= Price(Stock[Buying]));
        }

        private bool ValidRewards()
        {
            bool chosen = Phase == VoyagePhase.Relic || (Phase == VoyagePhase.Claim && Buying < 0);
            bool rewarding = chosen || Phase == VoyagePhase.FirstChoice || Phase == VoyagePhase.Reward;
            if (!rewarding)
            {
                return Selected == -1 && Packs.Count == 0;
            }
            if (Packs.Count < 1 || Packs.Count > 4 || CompletedFloor != Floor ||
                (Phase == VoyagePhase.FirstChoice) == TutorialDone || Stop > StopKind.Boss ||
                (chosen ? (uint)Selected >= Packs.Count : Selected != -1))
            {
                return false;
            }
            foreach (RewardPack pack in Packs)
            {
                if (pack == null || (uint)pack.Gold > RewardLimit || (uint)pack.Coins > RewardLimit || !ValidRelics(pack.Relics) ||
                    pack.Relics.Count > 3 || pack.Items == null ||
                    !pack.Items.TrueForAll(item => ValidProduct(item) && item.Kind != ProductKind.Relic) ||
                    pack.Runes == null || pack.Runes.Count > 1 ||
                    !pack.Runes.TrueForAll(item => ValidProduct(item) && item.Kind == ProductKind.Rune))
                {
                    return false;
                }
            }
            return (Phase != VoyagePhase.Relic || (Chosen.Relics.Count > 0 && !Chosen.Relics.Exists(RelicHistory.Contains))) &&
                (Phase != VoyagePhase.Claim || Chosen.Items.Count > 0);
        }
    }
}
