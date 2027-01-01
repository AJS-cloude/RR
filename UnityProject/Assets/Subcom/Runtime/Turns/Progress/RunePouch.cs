using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>룬을 바꾸는 곳. Port는 항구, Voyage는 항해의 전투 밖(지도·휴식·상점·보상)이다.</summary>
    public enum RuneScene { Port, Voyage, Combat }

    /// <summary>MainWeapon은 첫 번째 무기 칸의 무기, SubWeapon은 나머지다.</summary>
    public enum RuneHost { MainWeapon, SubWeapon, Gear }

    public enum RuneResult { Done, NeedsConfirm, Refused }

    /// <summary>무기 종류 하나에 기억한 시작 무기의 룬 배치.</summary>
    [Serializable]
    public sealed class RuneLayout
    {
        public int Kind;
        public int[] Ids = new int[0];
    }

    /// <summary>
    /// 보유한 룬과 파편. 거부한 요청은 아무것도 바꾸지 않는다.
    /// 보석 지갑과 완주 기록은 항해 쪽에서 넘겨받는다.
    /// </summary>
    [Serializable]
    public sealed class RunePouch
    {
        public const int BagSpare = 6;
        public const int StorageLimit = 40;
        public const int MergeCount = 5;

        private static readonly int[] FragmentValues = { 1, 5, 25, 125, 625 };
        private static readonly int[] ExchangeCosts = { 5, 25, 125 };
        private static readonly int[] MergeCosts = { 5, 10, 20, 40 };

        public List<Rune> Runes = new List<Rune>();
        public int NextId = 1;
        public int Fragments;
        public List<RuneLayout> Layouts = new List<RuneLayout>();
        // 룬 도감. 얻어 본 원소×티어의 비트(RuneRules.Code)이며 룬이 없어져도 남는다.
        public int Codex;
        public int[] WornPairs = new int[2]; // 고른 착용 짝. RunePairKind + 1, 0은 빈 자리
        public int WornResonance;            // 고른 착용 공명. Element + 1, 0은 없음

        // 정산·무기 교체로 돌아온 룬은 사라지지 않으므로 한도를 넘을 수 있다. 넘친 동안은 새로 받지 않는다.
        public int StorageOver => Math.Max(0, Count(RunePlace.Storage) - StorageLimit);

        public static int FragmentValue(int tier) => FragmentValues[tier - 1];

        /// <summary>교환할 수 없는 티어는 0이다. 원소를 고르면 2배다.</summary>
        public static int ExchangeCost(int tier, bool chosen) =>
            tier < 1 || tier > ExchangeCosts.Length ? 0 : ExchangeCosts[tier - 1] * (chosen ? 2 : 1);

        /// <summary>해당 티어 5개를 올리는 보석 값. 올릴 수 없으면 0이다.</summary>
        public static int MergeCost(int tier) => tier < 1 || tier > MergeCosts.Length ? 0 : MergeCosts[tier - 1];

        public Rune Find(int id)
        {
            foreach (Rune rune in Runes)
            {
                if (rune.Id == id)
                {
                    return rune;
                }
            }
            return null;
        }

        public int Count(RunePlace place)
        {
            int count = 0;
            foreach (Rune rune in Runes)
            {
                if (rune.Place == place)
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>획득. 항해 중에는 가방, 항구에서는 보관함에 넣고 자리가 없으면 null이다.</summary>
        public Rune Gain(Element element, int tier, bool inVoyage)
        {
            RunePlace place = inVoyage ? RunePlace.Bag : RunePlace.Storage;
            if (tier < 1 || tier > RuneRules.MaxTier || Array.IndexOf(RuneRules.Order, element) < 0 || !Room(place))
            {
                return null;
            }
            Rune rune = Add(element, tier, place);
            rune.Gained = inVoyage;
            return rune;
        }

        public bool Carry(int id, RuneScene scene) => Move(id, scene, RunePlace.Storage, RunePlace.Bag);

        public bool Stow(int id, RuneScene scene) => Move(id, scene, RunePlace.Bag, RunePlace.Storage);

        /// <summary>
        /// 가방(항구에서는 보관함도)의 룬을 끼운다. 있던 룬은 새 룬이 있던 자리로 간다.
        /// 항해에서 얻은 룬은 무기에만 끼운다. 보조 무기에 끼울 때만 확인한 뒤 파편 예정이 된다.
        /// </summary>
        public RuneResult Socket(RuneSockets sockets, RuneHost host, int index, int id, RuneScene scene,
            bool confirmed = false)
        {
            Rune rune = Find(id);
            if (scene == RuneScene.Combat || rune == null || sockets == null || !sockets.Has(index))
            {
                return RuneResult.Refused;
            }
            bool reachable = rune.Place == RunePlace.Bag ||
                (scene == RuneScene.Port && rune.Place == RunePlace.Storage);
            if (!reachable || (rune.Gained && host == RuneHost.Gear))
            {
                return RuneResult.Refused;
            }
            bool marks = rune.Gained && host == RuneHost.SubWeapon;
            if (marks && !rune.Marked && !confirmed)
            {
                return RuneResult.NeedsConfirm;
            }
            Rune old = Find(sockets.Ids[index]);
            if (old != null)
            {
                old.Place = rune.Place;
            }
            sockets.Ids[index] = id;
            rune.Place = host == RuneHost.Gear ? RunePlace.Worn : RunePlace.Weapon;
            rune.Marked |= marks;
            return RuneResult.Done;
        }

        /// <summary>메인 무기를 내리면 새로 파편 예정이 되는 룬. 비었으면 확인이 필요 없다.</summary>
        public List<Rune> DemotedRunes(RuneSockets mainWeapon) =>
            RuneWeaponBonus.Socketed(this, mainWeapon).FindAll(r => r.Gained && !r.Marked);

        /// <summary>
        /// 메인 무기를 보조 자리로 내리기 전에 부른다. 그 무기의 획득 룬이 파편 예정이 된다.
        /// NeedsConfirm이면 아무것도 바뀌지 않았으므로 확인받은 뒤 confirmed로 다시 부른다.
        /// </summary>
        public RuneResult Demote(RuneSockets mainWeapon, RuneScene scene, bool confirmed = false)
        {
            if (scene == RuneScene.Combat || mainWeapon == null)
            {
                return RuneResult.Refused;
            }
            List<Rune> unmarked = DemotedRunes(mainWeapon);
            if (unmarked.Count > 0 && !confirmed)
            {
                return RuneResult.NeedsConfirm;
            }
            foreach (Rune rune in unmarked)
            {
                rune.Marked = true;
            }
            return RuneResult.Done;
        }

        public bool Unsocket(RuneSockets sockets, int index, RuneScene scene)
        {
            if (scene == RuneScene.Combat || sockets == null || !sockets.Has(index))
            {
                return false;
            }
            Rune rune = Find(sockets.Ids[index]);
            RunePlace target = scene == RuneScene.Port ? RunePlace.Storage : RunePlace.Bag;
            if (rune == null || !Room(target))
            {
                return false;
            }
            sockets.Ids[index] = 0;
            rune.Place = target;
            return true;
        }

        /// <summary>교체하거나 없애는 장비의 룬을 모두 뺀다. 항해 중에는 가방부터, 넘치면 보관함이다.</summary>
        public void Empty(RuneSockets sockets, bool inVoyage)
        {
            for (int i = 0; i < sockets.Ids.Length; i++)
            {
                Rune rune = Find(sockets.Ids[i]);
                sockets.Ids[i] = 0;
                if (rune != null)
                {
                    rune.Place = inVoyage && Room(RunePlace.Bag) ? RunePlace.Bag : RunePlace.Storage;
                }
            }
        }

        /// <summary>가방(항구에서는 보관함도)의 룬을 버린다. 파편은 주지 않는다.</summary>
        public bool Discard(int id, RuneScene scene)
        {
            Rune rune = Find(id);
            if (scene == RuneScene.Combat || rune == null ||
                (rune.Place != RunePlace.Bag && !(scene == RuneScene.Port && rune.Place == RunePlace.Storage)))
            {
                return false;
            }
            return Runes.Remove(rune);
        }

        public bool Dismantle(int id, RuneScene scene)
        {
            Rune rune = Find(id);
            if (scene != RuneScene.Port || rune == null || rune.Place != RunePlace.Storage)
            {
                return false;
            }
            Fragments += FragmentValue(rune.Tier);
            return Runes.Remove(rune);
        }

        /// <summary>
        /// 착용을 실제로 바꾼 뒤마다 부른다. 빈 자리를 켜진 짝과 공명으로 채워 선택으로 남긴다.
        /// 있는 선택은 조건이 깨져도 지우지 않으므로 조건이 돌아오면 다시 켜진다.
        /// </summary>
        public void KeepWorn(RuneSockets[] gear)
        {
            List<Rune> worn = RuneGearBonus.Worn(this, gear);
            WornPairs = RuneGearBonus.FillPairs(worn, WornPairs);
            if (WornResonance == 0)
            {
                WornResonance = RuneGearBonus.AutoResonance(worn);
            }
        }

        /// <summary>착용 짝 자리(0, 1)를 고른다. 켜지지 않은 짝과 다른 자리의 짝은 거부한다.</summary>
        public bool ChoosePair(int index, RunePairKind kind, RuneSockets[] gear, RuneScene scene)
        {
            if (scene == RuneScene.Combat || index < 0 || index >= RuneGearBonus.WornPairLimit)
            {
                return false;
            }
            // 사본에 쓰므로 거부하면 저장값은 그대로다.
            int[] next = RuneGearBonus.CopyPairs(WornPairs);
            int code = (int)kind + 1;
            int other = Array.IndexOf(next, code);
            if (!RunePairs.Active(RuneGearBonus.Worn(this, gear)).Exists(p => p.Kind == kind) ||
                (other >= 0 && other != index))
            {
                return false;
            }
            next[index] = code;
            WornPairs = next;
            return true;
        }

        /// <summary>착용 공명 원소를 고른다. 착용 칸에 3개 이상 있어야 한다.</summary>
        public bool ChooseResonance(Element element, RuneSockets[] gear, RuneScene scene)
        {
            if (scene == RuneScene.Combat ||
                RuneGearBonus.Worn(this, gear).FindAll(r => r.Element == element).Count < 3)
            {
                return false;
            }
            WornResonance = (int)element + 1;
            return true;
        }

        /// <summary>해당 무기 종류에 기억한 배치. 없으면 빈 배열이다. 돌려준 배열은 고치지 않는다.</summary>
        public int[] Layout(int kind) => Layouts.Find(x => x.Kind == kind)?.Ids ?? new int[0];

        public void Remember(int kind, int[] ids)
        {
            Layouts.RemoveAll(x => x.Kind == kind);
            Layouts.Add(new RuneLayout { Kind = kind, Ids = ids });
        }

        /// <summary>기억한 시작 무기 배치를 보관함에 남은 룬으로 다시 채운다.</summary>
        public void RestoreStart(int kind, RuneSockets startWeapon)
        {
            int[] layout = Layout(kind);
            for (int i = 0; i < startWeapon.Ids.Length && i < layout.Length; i++)
            {
                if (startWeapon.Ids[i] == 0 && Find(layout[i])?.Place == RunePlace.Storage)
                {
                    Socket(startWeapon, RuneHost.MainWeapon, i, layout[i], RuneScene.Port);
                }
            }
        }

        /// <summary>한 번뿐인 확정 지급. 보관함이 가득 차도 잃지 않게 한도를 넘겨 넣는다.</summary>
        public Rune Grant(Element element, int tier) => Add(element, tier, RunePlace.Storage);

        /// <summary>
        /// 정산(패배 포함). 메인 무기에 없는 파편 예정 룬과, 표시가 없어도 보조 무기에 있는 획득 룬을
        /// 없애며 파편을 준다. 가방과 항해 무기의 룬은 보관함으로 옮긴다. 다시 불러도 더 주지 않는다.
        /// voyageWeapons에는 항해 무기의 칸을 순서대로 모두 넘기며 [0]이 메인 무기다.
        /// 빠뜨린 무기에 낡은 Id가 남으면 한 룬이 두 칸에 생긴다.
        /// </summary>
        public int Settle(IReadOnlyList<RuneSockets> voyageWeapons)
        {
            var main = new List<int>();
            var sub = new List<int>();
            for (int i = 0; i < voyageWeapons.Count; i++)
            {
                (i == 0 ? main : sub).AddRange(voyageWeapons[i].Ids);
                Array.Clear(voyageWeapons[i].Ids, 0, voyageWeapons[i].Ids.Length);
            }
            int gained = 0;
            for (int i = Runes.Count - 1; i >= 0; i--)
            {
                Rune rune = Runes[i];
                // 무기 순서를 바꿔 표시를 피해도 정산 때 메인에 없으면 면제하지 않는다.
                bool forfeits = rune.Marked || (rune.Gained && sub.Contains(rune.Id));
                if (forfeits && !main.Contains(rune.Id))
                {
                    gained += FragmentValue(rune.Tier);
                    Runes.RemoveAt(i);
                    continue;
                }
                rune.Marked = false;
                rune.Gained = false;
                if (rune.Place == RunePlace.Bag || rune.Place == RunePlace.Weapon)
                {
                    rune.Place = RunePlace.Storage;
                }
            }
            Fragments += gained;
            return gained;
        }

        /// <summary>파편을 룬으로 바꾼다. chosen이 null이면 원소가 무작위다.</summary>
        public Rune Exchange(int tier, Element? chosen, RuneScene scene, ref int randomState)
        {
            int cost = ExchangeCost(tier, chosen.HasValue);
            if (scene != RuneScene.Port || cost == 0 || Fragments < cost || !Room(RunePlace.Storage) ||
                (chosen.HasValue && Array.IndexOf(RuneRules.Order, chosen.Value) < 0))
            {
                return null;
            }
            Fragments -= cost;
            Element element = chosen ?? RuneRules.Order[RuneRules.Draw(ref randomState, RuneRules.Order.Length)];
            return Add(element, tier, RunePlace.Storage);
        }

        /// <summary>
        /// 끼우지 않은 같은 원소·티어 5개를 한 티어 위 무작위 원소 1개로 바꾼다.
        /// 영웅은 쉬움, 전설은 어려움 30층 완주가 있어야 한다.
        /// </summary>
        public Rune Merge(int[] ids, RuneScene scene, bool easyCleared, bool hardCleared, ref int gems,
            ref int randomState)
        {
            if (scene != RuneScene.Port || ids == null || ids.Length != MergeCount)
            {
                return null;
            }
            var used = new List<Rune>();
            foreach (int id in ids)
            {
                Rune rune = Find(id);
                if (rune == null || used.Contains(rune) ||
                    (rune.Place != RunePlace.Storage && rune.Place != RunePlace.Bag) ||
                    (used.Count > 0 && (rune.Element != used[0].Element || rune.Tier != used[0].Tier)))
                {
                    return null;
                }
                used.Add(rune);
            }
            int tier = used[0].Tier;
            int cost = MergeCost(tier);
            if (cost == 0 || gems < cost || (tier == 3 && !easyCleared) || (tier == 4 && !hardCleared))
            {
                return null;
            }
            gems -= cost;
            bool fromStorage = false;
            foreach (Rune rune in used)
            {
                fromStorage |= rune.Place == RunePlace.Storage;
                Runes.Remove(rune);
            }
            Element element = RuneRules.Order[RuneRules.Draw(ref randomState, RuneRules.Order.Length)];
            // 보관함 재료가 있으면 그 자리에 넣는다. 가방만 쓴 경우 보관함이 가득이면 가방에 둔다.
            RunePlace place = fromStorage || Room(RunePlace.Storage) ? RunePlace.Storage : RunePlace.Bag;
            return Add(element, tier + 1, place);
        }

        private bool Room(RunePlace place)
        {
            if (place == RunePlace.Bag)
            {
                return Count(place) < BagSpare;
            }
            return place != RunePlace.Storage || Count(place) < StorageLimit;
        }

        private bool Move(int id, RuneScene scene, RunePlace from, RunePlace to)
        {
            Rune rune = Find(id);
            if (scene != RuneScene.Port || rune == null || rune.Place != from || !Room(to))
            {
                return false;
            }
            rune.Place = to;
            return true;
        }

        private Rune Add(Element element, int tier, RunePlace place)
        {
            var rune = new Rune { Id = NextId++, Element = element, Tier = tier, Place = place };
            Runes.Add(rune);
            Codex |= 1 << RuneRules.Code(element, tier);
            return rune;
        }
    }
}
