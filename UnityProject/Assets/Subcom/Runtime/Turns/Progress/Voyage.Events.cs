using System;

namespace Subcom.Turns
{
    // 저장하지 않고 지도에서 다시 계산한다. 순서를 바꾸면 진행 중인 항해의 이벤트가 달라진다.
    public enum StopEvent { Cargo, Altar, Smith, Cloud, Sailor, Storm, WarmCloud }
    public enum TreasureKind { Mixed, Ship, Vault, Mine }

    /// <summary>이벤트 7종과 특수 전투 3종. 기획서 Ver0.1 §5.4~5.5와 2026-12-24 추가분이며 수치는 시험값이다.</summary>
    public sealed partial class Voyage
    {
        // 이 지도 규칙부터 종류를 나눈다. 그 전에 출항한 항해는 화물과 이전 특수 보상만 나온다.
        private const int VarietyRule = 3;
        private const int NoRepeatRule = 4;
        private const int EventKinds = 7;
        private const int MostEvents = MaxEvents * FinalFloor / SectionFloors;
        public const int EventCoins = 5;
        public const int EventGold = 50;
        public const int SmithCost = 40;
        public const int AltarFever = 50;
        public const int CloudHp = 20;
        public const int SailorDiscount = 20;
        public const int WarmFever = 75;
        public const int WarmHeal = 25;

        // 다음 전투에 걸린 손해. 그 전투에서 이기거나 정산할 때 사라지고, 지도로 돌아온 것으로는 남는다.
        public int NextMoveLoss;
        public int NextEnemyHp;
        // 다음 상점의 할인율. 그 상점을 나갈 때 사라진다.
        public int ShopDeal;

        // 화면에서 반복해 읽으므로 마지막 계산을 보관한다.
        [NonSerialized] private StopEvent drawn;
        [NonSerialized] private int drawnSeed;
        [NonSerialized] private int drawnFloor;

        // 지도와 같은 시드로 정해 미리 보여 줄 수 있고, 전투·보상의 난수 순서를 바꾸지 않는다.
        private int Variety(int floor, int node, int count)
        {
            uint state = unchecked((uint)Seed * 0x9E3779B9u ^ (uint)(floor * 8 + node + 1) * 0xC2B2AE35u);
            state = state == 0 ? 1u : state;
            Roll(ref state, count);
            Roll(ref state, count);
            return Roll(ref state, count);
        }

        public TreasureKind TreasureAt(int floor, int node) =>
            ChartRule < VarietyRule ? TreasureKind.Mixed : (TreasureKind)(1 + Variety(floor, node, 3));

        /// <summary>지금 들어와 있는 이벤트 칸의 종류.</summary>
        public StopEvent Happening =>
            ChartRule < VarietyRule ? StopEvent.Cargo :
            ChartRule < NoRepeatRule ? (StopEvent)Variety(Floor, Step(Floor), 6) : Draw();

        // 시드로 섞은 순서에서 이번 항해에 지나온 이벤트 수만큼 뒤의 것을 고른다.
        private StopEvent Draw()
        {
            if (drawnFloor == Floor && drawnSeed == Seed)
            {
                return drawn;
            }
            uint state = unchecked((uint)Seed * 0x9E3779B9u ^ 0x27D4EB2Fu);
            state = state == 0 ? 1u : state;
            var order = new StopEvent[EventKinds];
            for (int i = 0; i < EventKinds; i++)
            {
                int other = Roll(ref state, i + 1);
                order[i] = order[other];
                order[other] = (StopEvent)i;
            }
            drawn = order[PastEvents() % EventKinds];
            drawnFloor = Floor;
            drawnSeed = Seed;
            return drawn;
        }

        private int PastEvents()
        {
            int count = 0;
            for (int floor = 1; floor < Floor; floor++)
            {
                StopKind[] stops = MapStops(floor);
                int step = Step(floor);
                count += step >= 0 && step < stops.Length && stops[step] == StopKind.Event ? 1 : 0;
            }
            return count;
        }

        /// <summary>따뜻한 구름에서 실제로 회복하는 HP.</summary>
        public int EventHeal => Math.Min(MaxHp - Hp, MaxHp * WarmHeal / 100);

        /// <summary>이벤트에 응할 때 잃는 HP.</summary>
        public int EventCost => Happening switch
        {
            StopEvent.Cargo => MaxHp / 10,
            StopEvent.Storm => MaxHp * 15 / 100,
            _ => 0
        };

        public bool CanTune(int weapon) => weapon >= 0 && weapon < Weapons.Count &&
            Weapons[weapon].Code >= 12 && !Weapons[weapon].Tuned;

        /// <summary>이벤트에 응할 수 없는 이유. 응할 수 있으면 null이다.</summary>
        public string EventBlock(int weapon = -1)
        {
            switch (Happening)
            {
                case StopEvent.Altar:
                    return Fever >= 150 ? "FEVER가 이미 가득 찼습니다" : null;
                case StopEvent.Smith:
                    if (!Weapons.Exists(w => w.Code >= 12 && !w.Tuned))
                    {
                        return "정비할 T2 이상 무기가 없습니다";
                    }
                    if (Gold < SmithCost)
                    {
                        return $"골드가 부족합니다  ·  {SmithCost} G 필요";
                    }
                    return CanTune(weapon) ? null : "정비할 무기를 고르세요";
                case StopEvent.Cloud:
                    return HasRelic(0, 2) ? null : "더 얻을 수 있는 유물이 없습니다";
                case StopEvent.Sailor:
                    return Array.IndexOf(Potions, 0) >= 0 ? null : "건넬 체력 포션이 없습니다";
                case StopEvent.WarmCloud:
                    if (Hp >= MaxHp)
                    {
                        return "HP가 이미 가득 찼습니다";
                    }
                    return Fever >= WarmFever ? null : $"FEVER가 부족합니다  ·  {WarmFever} 필요";
                default:
                    return Hp > EventCost ? null : "HP가 부족합니다";
            }
        }

        /// <summary>trade가 false면 지나친다. weapon은 대장장이에게 맡길 무기 칸이다.</summary>
        public bool EventChoice(bool trade, int weapon = -1)
        {
            if (Phase != VoyagePhase.Event || (trade && EventBlock(weapon) != null))
            {
                return false;
            }
            if (trade)
            {
                Trade(weapon);
            }
            ToMap();
            return Commit();
        }

        private void Trade(int weapon)
        {
            // 유물로 최대 HP가 바뀌기 전의 비용을 낸다.
            Hp -= EventCost;
            switch (Happening)
            {
                case StopEvent.Cargo:
                    Gold += EventGold;
                    break;
                case StopEvent.Altar:
                    Fever = Math.Min(150, Fever + AltarFever);
                    NextMoveLoss++;
                    break;
                case StopEvent.Smith:
                    Gold -= SmithCost;
                    VoyageWeapon tuned = Weapons[weapon];
                    tuned.Tuned = true;
                    // 요구량이 줄어 이미 다 찬 충전은 전투를 시작할 수 있는 범위로 맞춘다.
                    int required = new TurnWeapon(tuned.Code, tuned.Element, 0, true).Required;
                    tuned.Charge = Math.Min(tuned.Charge, required - 1);
                    break;
                case StopEvent.Cloud:
                    AcquireRelic(DrawRelic(0, 2, null, null));
                    NextEnemyHp += CloudHp;
                    break;
                case StopEvent.Sailor:
                    Potions[Array.IndexOf(Potions, 0)] = -1;
                    ShopDeal += SailorDiscount;
                    break;
                case StopEvent.Storm:
                    Coins += EventCoins;
                    break;
                case StopEvent.WarmCloud:
                    Hp += EventHeal;
                    Fever -= WarmFever;
                    break;
            }
        }

        private void ClearFightEffects()
        {
            NextMoveLoss = 0;
            NextEnemyHp = 0;
        }

        private bool ValidEffects() => (uint)NextMoveLoss <= MostEvents && (uint)NextEnemyHp <= MostEvents * CloudHp &&
            (uint)ShopDeal <= MostEvents * SailorDiscount && (Active || NextMoveLoss + NextEnemyHp + ShopDeal == 0);
    }
}
