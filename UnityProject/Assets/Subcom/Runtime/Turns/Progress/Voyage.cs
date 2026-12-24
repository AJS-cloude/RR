using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public enum VoyagePhase { Port, Map, Fight, FirstChoice, Reward, Relic, Claim, Shop, Carry, Rest, Event, Result }
    public enum StopKind { Normal, Elite, Special, Boss, Shop, Rest, Event }
    public enum ProductKind { Weapon, Equipment, Relic, Potion }

    [Serializable]
    public sealed class VoyageWeapon
    {
        public int Code;
        public Element Element;
        public int Charge;
        // 대장장이가 스킬 요구량을 1 줄인 무기. 이번 항해 동안 한 번만 받는다.
        public bool Tuned;
    }

    [Serializable]
    public sealed class Outfit
    {
        public int Slot;
        public int Grade;
        public int[] Options = Array.Empty<int>();
        public bool[] Locked = Array.Empty<bool>();
    }

    [Serializable]
    public sealed class Product
    {
        public ProductKind Kind;
        public int Code;
        public Element Element;
        public Outfit Gear = new Outfit();
        public int BasePrice;
        public int Discount;
        public bool Locked;
        public bool Sold;
        public bool Carried;
    }

    [Serializable]
    public sealed class RewardPack
    {
        public int Gold;
        public int Coins;
        public List<Product> Items = new List<Product>();
        public List<int> Relics = new List<int>();
    }

    /// <summary>항구와 항해 진행 기록. 전투 중의 판과 적 상태는 Runner가 별도로 복구한다.</summary>
    [Serializable]
    public sealed partial class Voyage
    {
        public VoyagePhase Phase;
        public bool TutorialDone;
        public int UnlockedDifficulty;
        public int Coins;
        public int Materials;
        public bool[] Registered = new bool[180];
        public bool[] Direct = new bool[36];
        public int[] Shards = new int[12];
        public List<Outfit> Inventory = new List<Outfit>();
        public int[] Equipped = { -1, -1, -1 };
        public int[] Levels = new int[3];

        public int Seed;
        public int RandomState;
        public int Difficulty;
        public int Floor;
        public int CompletedFloor;
        public int NextFloor => Math.Max(Floor, Frontier) + 1;
        public StopKind Stop;
        public StopKind[] Routes = Array.Empty<StopKind>();
        public int Hp;
        public int Gold;
        public int Fever;
        public int[] Potions = { -1, -1, -1 };
        public List<VoyageWeapon> Weapons = new List<VoyageWeapon>();
        public List<int> Relics = new List<int>();
        public List<int> RelicHistory = new List<int>();
        public int RestBefore;
        public int RestAfter;
        public int RestPower;

        public List<RewardPack> Packs = new List<RewardPack>();
        public int Selected = -1;
        public List<Product> Stock = new List<Product>();
        public List<Product> Carried = new List<Product>();
        public int GoldRefreshes;
        public int Buying = -1;
        public int[] Ads = { 3, 3, 3 };
        public int PendingAd;
        public int TransactionId;
        public int RunId;
        public int SettlementId;
        public bool Defeated;
        public int SettledGold;
        public int Converted;
        public int Earned;

        // 아래 항목은 이전 저장에 없어 0으로 읽는다.
        // 지도 생성 규칙. 0은 이전 방식이라 진행 중인 지도를 바꾸지 않는다. 출항할 때 올린다.
        public int ChartRule;
        public int BestFloor;
        // 마지막 출항 조합. 0은 없음, 그 밖에는 무기 번호×5+속성+1이다.
        public int LastLoadout;
        // 난이도별 10·20·30층 첫 도달 보석을 받은 표시(비트 난이도×3+순서)와 마지막 정산에서 준 양.
        public int Milestones;
        public int MilestoneBonus;
        // 난이도별 최고 도달 층과 완주 표시(비트 난이도). 이전 저장에서 증거가 없는 기록은 만들지 않는다.
        public int[] DifficultyBest = new int[DifficultyCount];
        public int DifficultyClears;

        public Voyage()
        {
            Registered[2 * 5 + (int)Element.Fire] = true;
            Direct[2] = true;
        }
    }
}
