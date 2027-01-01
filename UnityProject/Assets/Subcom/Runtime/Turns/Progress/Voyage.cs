using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public enum VoyagePhase { Port, Map, Fight, FirstChoice, Reward, Relic, Claim, Shop, Carry, Rest, Event, Result }
    public enum StopKind { Normal, Elite, Special, Boss, Shop, Rest, Event }
    public enum ProductKind { Weapon, Equipment, Relic, Potion, Rune }

    [Serializable]
    public sealed class VoyageWeapon
    {
        public int Code;
        public int Charge;
        // 대장장이가 스킬 요구량을 1 줄인 무기. 이번 항해 동안 한 번만 받는다.
        public bool Tuned;
        // 룬 칸. 비어 있으면(이전 기록) 읽을 때 기본 칸으로 채운다.
        public RuneSockets Sockets = new RuneSockets();
    }

    [Serializable]
    public sealed class Outfit
    {
        public int Slot;
        public int Grade;
        public int[] Options = Array.Empty<int>();
        public bool[] Locked = Array.Empty<bool>();
        // 저장 변환 때 지급한 머리·다리. 옵션이 없고 재설정·분해할 수 없다.
        public bool Granted;
        public RuneSockets Sockets = new RuneSockets();
    }

    [Serializable]
    public sealed class Product
    {
        public ProductKind Kind;
        public int Code;
        public Outfit Gear = new Outfit();
        public int BasePrice;
        public int Discount;
        public bool Locked;
        public bool Sold;
        public bool Carried;
        // 무기 상품의 룬 칸. 상품을 만들 때 정한다. 0은 기본 칸이다.
        public int WeaponSockets;
        // 룬 상품의 Code는 RuneRules.Code다. 보스의 둘 중 하나는 다른 후보를 번호+1로 두며 고르면 0이 된다.
        public int RuneOther;
    }

    [Serializable]
    public sealed class RewardPack
    {
        public int Gold;
        public int Coins;
        public List<Product> Items = new List<Product>();
        public List<int> Relics = new List<int>();
        // 묶음의 룬(0~1개). 묶음을 고를 때 Items 뒤로 옮긴다.
        public List<Product> Runes = new List<Product>();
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
        // 속성이 있던 시절의 조각. 이전 기록을 읽어 보석으로 바꿀 때만 쓴다.
        public int[] Shards = new int[12];
        public List<Outfit> Inventory = new List<Outfit>();
        // 부위 번호는 RuneRules의 흉갑 0, 목걸이 1, 반지 2, 머리 3, 다리 4다.
        public int[] Equipped = { -1, -1, -1, -1, -1 };
        public int[] Levels = new int[RuneRules.GearSlots];
        // 보유한 룬과 파편. 이전 기록은 빈 상태로 읽는다.
        public RunePouch Pouch = new RunePouch();
        // 상품의 룬 칸 추첨에만 쓰는 난수. 기존 추첨 결과를 바꾸지 않게 따로 둔다.
        public int RuneState;
        // 항구 상점의 오늘 룬. RuneRules.Code+1이며 0은 없음이다.
        public int PortRune;
        public bool PortRuneSold;
        // 오늘 산 룬의 수. 하루 한 개이던 기록은 0으로 읽고, 그날 이미 샀으면 PortRuneSold가 남아 다음 날부터 늘어난다.
        public int PortRunesBought;
        // 난이도별 10·20·30층 첫 통과 룬을 받은 표시(Milestones와 같은 비트)와 마지막 정산에서 받은 룬 번호.
        public int RuneMilestones;
        public List<int> MilestoneRunes = new List<int>();
        // 첫 항해에서 받는 세 번째 시작 룬을 아직 고르지 않았다. 고르는 화면은 S6이다.
        public bool StarterRunePending;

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
        // 마지막 출항 무기. 0은 없음, 그 밖에는 무기 번호×5+1이다. 이전 기록은 +1~5(속성)였다.
        public int LastLoadout;
        // 난이도별 10·20·30층 첫 도달 보석을 받은 표시(비트 난이도×3+순서)와 마지막 정산에서 준 양.
        public int Milestones;
        public int MilestoneBonus;
        // 난이도별 최고 도달 층과 완주 표시(비트 난이도). 이전 저장에서 증거가 없는 기록은 만들지 않는다.
        public int[] DifficultyBest = new int[DifficultyCount];
        public int DifficultyClears;

        public Voyage()
        {
            Register(2);
        }
    }
}
