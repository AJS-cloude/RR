using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    /// <summary>
    /// 룬 칸과 가방을 항해에 연결한다. 획득·항구 상점·합성·파편 교환은 Voyage.RuneSources.cs에 있다.
    /// 끼우고 빼는 화면은 Screens/TurnVoyage.Runes.cs다.
    /// </summary>
    public sealed partial class Voyage
    {
        private const int StartPistol = 2;
        private const int WeaponKinds = 12;
        private const int RuneSalt = 0x52554E45;
        private static readonly RuneGearBonus NoRunes = new RuneGearBonus();

        private RuneScene SceneNow => !Active ? RuneScene.Port :
            Phase == VoyagePhase.Fight ? RuneScene.Combat : RuneScene.Voyage;

        /// <summary>착용 장비의 룬 효과. 계산만 한다.</summary>
        public RuneGearBonus WornBonus => Pouch == null || Pouch.Runes.Count == 0 ? NoRunes :
            RuneGearBonus.Of(Pouch, WornSockets());

        private RuneSockets[] WornSockets()
        {
            var sockets = new RuneSockets[RuneRules.GearSlots];
            for (int slot = 0; slot < sockets.Length; slot++)
            {
                int index = Equipped[slot];
                if (index >= 0 && index < Inventory.Count)
                {
                    sockets[slot] = Inventory[index].Sockets;
                }
            }
            return sockets;
        }

        // 착용 장비나 그 룬이 바뀔 때마다 부른다. 최대 HP가 줄면 현재 HP를 맞추고 늘어도 회복하지 않는다.
        private void RunesChanged()
        {
            Pouch.KeepWorn(WornSockets());
            if (Active && Hp > 0)
            {
                Hp = Math.Min(Hp, MaxHp);
            }
        }

        /// <summary>칸 수가 없는 장비·무기·상품(이전 기록)을 기본 칸으로 채운다. 여러 번 불러도 같다.</summary>
        public void FillSockets()
        {
            Pouch ??= new RunePouch();
            foreach (Outfit gear in Inventory ?? new List<Outfit>())
            {
                FillGear(gear);
            }
            foreach (Outfit gear in PortGear ?? new List<Outfit>())
            {
                FillGear(gear);
            }
            FillProducts(Stock);
            FillProducts(Carried);
            foreach (RewardPack pack in Packs ?? new List<RewardPack>())
            {
                FillProducts(pack?.Items);
            }
            foreach (VoyageWeapon weapon in Weapons ?? new List<VoyageWeapon>())
            {
                if (weapon != null && (uint)weapon.Code < 36 && Unset(weapon.Sockets))
                {
                    // 이전 기록의 권총은 시작 무기였을 수 있어 시작 권총의 칸을 준다.
                    weapon.Sockets = new RuneSockets(StartSockets(weapon.Code));
                }
            }
        }

        private static bool Unset(RuneSockets sockets) => sockets?.Ids == null || sockets.Ids.Length == 0;

        /// <summary>출항할 때 이 무기가 갖는 룬 칸 수.</summary>
        public static int StartSockets(int code) =>
            code == StartPistol ? RuneRules.StartPistolSockets : RuneRules.BaseWeaponSockets(code / 12 + 1);

        private static void FillGear(Outfit gear)
        {
            if (gear != null && (uint)gear.Slot < RuneRules.GearSlots && (uint)gear.Grade < RuneRules.MaxTier &&
                Unset(gear.Sockets))
            {
                gear.Sockets = new RuneSockets(RuneRules.BaseGearSockets(gear.Slot, gear.Grade));
            }
        }

        private static void FillProducts(List<Product> items)
        {
            foreach (Product item in items ?? new List<Product>())
            {
                if (item?.Kind == ProductKind.Equipment)
                {
                    FillGear(item.Gear);
                }
            }
        }

        // 상품과 보유 장비가 같은 객체면 룬을 끼우거나 재설정할 때 상품도 바뀐다.
        private static Outfit CopyGear(Outfit gear)
        {
            var copy = new Outfit
            {
                Slot = gear.Slot, Grade = gear.Grade, Granted = gear.Granted,
                Options = (int[])gear.Options.Clone(), Locked = (bool[])gear.Locked.Clone(),
                Sockets = new RuneSockets(gear.Sockets?.Ids?.Length ?? 0)
            };
            FillGear(copy);
            return copy;
        }

        /// <summary>항구에서 무기 종류(0~11)의 시작 배치에 보관함 룬을 기억한다. id 0은 비우기다.</summary>
        public bool SetStartRune(int kind, int index, int id)
        {
            // 광고 대기 중에 거래 번호를 올리면 저장 검사에 걸리므로 룬 조작은 모두 거부한다.
            if (Active || PendingAd != 0 || kind < 0 || kind >= WeaponKinds || index < 0 ||
                index >= RuneRules.MaxWeaponSockets || id < 0 ||
                (id > 0 && Pouch.Find(id)?.Place != RunePlace.Storage))
            {
                return false;
            }
            int[] layout = new int[RuneRules.MaxWeaponSockets];
            int[] stored = Pouch.Layout(kind);
            Array.Copy(stored, layout, Math.Min(stored.Length, layout.Length));
            int other = Array.IndexOf(layout, id);
            if (id > 0 && other >= 0 && other != index)
            {
                return false;
            }
            layout[index] = id;
            Pouch.Remember(kind, layout);
            return Commit();
        }

        public RuneResult SocketWeapon(int weapon, int index, int id, bool confirmed = false)
        {
            if (PendingAd != 0 || weapon < 0 || weapon >= Weapons.Count)
            {
                return RuneResult.Refused;
            }
            FillSockets();
            RuneHost host = weapon == 0 ? RuneHost.MainWeapon : RuneHost.SubWeapon;
            RuneResult result = Pouch.Socket(Weapons[weapon].Sockets, host, index, id, SceneNow, confirmed);
            if (result == RuneResult.Done)
            {
                Commit();
            }
            return result;
        }

        public RuneResult SocketGear(int item, int index, int id)
        {
            if (PendingAd != 0 || item < 0 || item >= Inventory.Count)
            {
                return RuneResult.Refused;
            }
            FillSockets();
            RuneResult result = Pouch.Socket(Inventory[item].Sockets, RuneHost.Gear, index, id, SceneNow);
            if (result == RuneResult.Done)
            {
                RunesChanged();
                Commit();
            }
            return result;
        }

        /// <summary>
        /// 착용 장비의 칸을 id로 바꿨을 때의 착용 효과. id 0은 빼기다. 계산만 하며,
        /// 바꾼 뒤 빈 자리에 자동으로 켜지는 짝과 공명까지 넣는다. 끼울 수 있는 룬인지는 보지 않는다.
        /// </summary>
        public RuneGearBonus PreviewGear(int item, int index, int id)
        {
            RuneSockets[] worn = WornSockets();
            if (item < 0 || item >= Inventory.Count || Equipped[Inventory[item].Slot] != item ||
                Inventory[item].Sockets?.Has(index) != true)
            {
                return WornBonus;
            }
            var changed = new RuneSockets { Ids = (int[])Inventory[item].Sockets.Ids.Clone() };
            changed.Ids[index] = id;
            worn[Inventory[item].Slot] = changed;
            return RuneGearBonus.AfterChange(Pouch, worn);
        }

        public bool UnsocketWeapon(int weapon, int index) => PendingAd == 0 && weapon >= 0 && weapon < Weapons.Count &&
            Pouch.Unsocket(Weapons[weapon].Sockets, index, SceneNow) && Commit();

        public bool UnsocketGear(int item, int index)
        {
            if (PendingAd != 0 || item < 0 || item >= Inventory.Count ||
                !Pouch.Unsocket(Inventory[item].Sockets, index, SceneNow))
            {
                return false;
            }
            RunesChanged();
            return Commit();
        }

        /// <summary>순서를 바꾸면 메인 무기의 획득 룬이 파편 예정이 되어 확인이 필요한지다.</summary>
        public bool SwapNeedsConfirm(int a, int b) => (a == 0 || b == 0) && a != b && Weapons.Count > 0 &&
            Pouch.Demote(Weapons[0].Sockets ?? new RuneSockets(), RuneScene.Voyage) == RuneResult.NeedsConfirm;

        /// <summary>지금 항해의 무기를 전투용으로 만든다. 룬 효과는 전투를 시작할 때의 값이다.</summary>
        public TurnWeapon[] BattleWeapons()
        {
            RuneGearBonus worn = WornBonus;
            var weapons = new TurnWeapon[Weapons.Count];
            for (int i = 0; i < weapons.Length; i++)
            {
                VoyageWeapon w = Weapons[i];
                weapons[i] = new TurnWeapon(w.Code, w.Charge, w.Tuned);
                weapons[i].Attach(RuneWeaponBonus.Of(Pouch, w.Sockets, worn));
            }
            return weapons;
        }

        public TurnBonuses BattleBonuses()
        {
            RuneGearBonus worn = WornBonus;
            return new TurnBonuses
            {
                ExtraMoves = ExtraMoves, AttackPercent = AttackPercent, StartArmor = StartArmor,
                EarthCapBonus = EarthCapBonus, FeverKeep = FeverKeep, SkillKeep = SkillKeep,
                Shuffles = Shuffles, PermanentRevives = PermanentRevives,
                ConsumableRevives = ConsumableRevives, KeepArmor = KeepArmor,
                WaterBonus = WaterBonus, FireBonus = FireBonus, LightningBonus = LightningBonus,
                FeverExtra = FeverExtra, ChainDouble = ChainDouble,
                FirstMoveLoss = NextMoveLoss, EnemyHp = NextEnemyHp,
                Counter = worn.Counter, SkillPercent = worn.SkillPercent,
                WindBonus = worn.WindReload + worn.TileAdd[(int)Subcom.Realtime.Element.Wind],
                EarthBonus = worn.TileAdd[(int)Subcom.Realtime.Element.Earth]
            };
        }

        // 저장한 룬이 규칙에 맞는지 본다. 장비 검사를 통과한 뒤에 부른다.
        private bool ValidRunes()
        {
            if (Pouch?.Runes == null || Weapons == null || Pouch.NextId < 1 ||
                (uint)Pouch.Fragments > WealthLimit || !ValidLayouts() ||
                (uint)Pouch.Codex >= 1 << RuneRules.CodeCount || MilestoneRunes == null ||
                !MilestoneRunes.TrueForAll(code => (uint)code < RuneRules.CodeCount) ||
                (uint)RuneMilestones >= 1 << (DifficultyCount * MilestoneCount) ||
                Pouch.WornPairs?.Length != RuneGearBonus.WornPairLimit ||
                !Array.TrueForAll(Pouch.WornPairs, code => (uint)code <= (int)RunePairKind.Lava + 1) ||
                (uint)Pouch.WornResonance > 5)
            {
                return false;
            }
            var runes = new Dictionary<int, Rune>();
            foreach (Rune rune in Pouch.Runes)
            {
                if (rune == null || rune.Id < 1 || rune.Id >= Pouch.NextId || runes.ContainsKey(rune.Id) ||
                    rune.Tier < 1 || rune.Tier > RuneRules.MaxTier || (uint)rune.Element >= 5 ||
                    (uint)rune.Place > (uint)RunePlace.Weapon)
                {
                    return false;
                }
                runes.Add(rune.Id, rune);
            }

            var used = new HashSet<int>();
            bool Fits(RuneSockets sockets, RunePlace place)
            {
                foreach (int id in sockets?.Ids ?? Array.Empty<int>())
                {
                    if (id != 0 && (!runes.TryGetValue(id, out Rune rune) || rune.Place != place || !used.Add(id)))
                    {
                        return false;
                    }
                }
                return true;
            }

            if (!Inventory.TrueForAll(gear => Fits(gear.Sockets, RunePlace.Worn)) ||
                !Weapons.TrueForAll(w => w != null && ValidWeaponSockets(w) && Fits(w.Sockets, RunePlace.Weapon)))
            {
                return false;
            }
            return Pouch.Count(RunePlace.Bag) <= RunePouch.BagSpare && Pouch.Runes.TrueForAll(rune =>
                (rune.Place != RunePlace.Worn && rune.Place != RunePlace.Weapon) || used.Contains(rune.Id));
        }

        private bool ValidLayouts()
        {
            var kinds = new HashSet<int>();
            return Pouch.Layouts != null && Pouch.Layouts.TrueForAll(x => x != null && (uint)x.Kind < WeaponKinds &&
                kinds.Add(x.Kind) && x.Ids != null && x.Ids.Length <= RuneRules.MaxWeaponSockets &&
                !Array.Exists(x.Ids, id => id < 0));
        }

        private static bool ValidWeaponSockets(VoyageWeapon w) => Unset(w.Sockets) ||
            (w.Sockets.Ids.Length >= RuneRules.BaseWeaponSockets(w.Code / 12 + 1) &&
             w.Sockets.Ids.Length <= RuneRules.MaxWeaponSockets);

        // 상점·보상의 장비에는 룬이 끼워져 있지 않다.
        private static bool EmptySockets(Outfit gear) =>
            gear.Sockets?.Ids == null || Array.TrueForAll(gear.Sockets.Ids, id => id == 0);
    }
}
