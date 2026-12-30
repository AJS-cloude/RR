using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public enum TurnFight { Normal, Elite, Boss, Special }

    [Serializable]
    public sealed class TurnBonuses
    {
        public int ExtraMoves;
        public int AttackPercent;
        public int StartArmor;
        public int EarthCapBonus;
        public int FeverKeep;
        public int SkillKeep;
        public int Shuffles;
        public int ConsumableRevives;
        public int PermanentRevives;
        public bool KeepArmor;
        public int WaterBonus;
        public int FireBonus;
        public int LightningBonus;
        public int FeverExtra;
        public bool ChainDouble;
        // 이벤트로 이번 전투에만 걸린 손해.
        public int FirstMoveLoss;
        public int EnemyHp;
        // 착용 룬. 반격 1타당 피해, 스킬 피해 %, 바람·대지 타일 1개당 더하는 %p다.
        public int Counter;
        public int SkillPercent;
        public int WindBonus;
        public int EarthBonus;

        internal TurnBonuses Copy() => (TurnBonuses)MemberwiseClone();
    }

    /// <summary>확정된 입력 하나를 끝까지 처리한다. 연출 중 입력과 시간 전달은 Runner가 막는다.</summary>
    [Serializable]
    public sealed partial class TurnBattle
    {
        public TurnFight Kind;
        public int Difficulty;
        public int Floor;
        public int Size;
        public int Turn;
        // 적이 차례를 받은 횟수. Turn은 1에서 시작하고 웨이브 이동에도 올라 기록에 쓰기 어렵다.
        public int EnemyTurns;
        public int Moves;
        public int Wave;
        public int Waves;
        public int Hp;
        public int MaxHp;
        public int Armor;
        public int Earth;
        public int Target = -1;
        public int Fever;
        public float FeverSeconds;
        public int Shuffles;
        public int TutorialStep;
        public int HintA;
        public int HintB;
        public int Sequence;
        public int DamageId;
        public int PotionId;
        public int RandomState;
        public int TotalDamage;
        public int Hits;
        public bool Won;
        public bool Lost;
        public bool FeverPrompt;
        public bool AttackBoost;
        public Element[] Board;
        public bool[] Sealed;
        public int[] Potions;
        public TurnWeapon[] Weapons;
        public TurnEnemy[] Enemies;
        public TurnBonuses Bonuses;
        // 전투를 시작할 때의 적 규칙. 이어 하는 전투는 새 웨이브에도 그때의 값을 지킨다.
        // 0은 구간 특성 없음, 1은 구간 특성, 2는 새 역할 4종과 20·30층 보스 차이까지,
        // 3은 바위주먹·준정예·새 정예·폭풍방패까지이며 20층 수문장의 방어 차이는 폭풍방패로 옮겼다.
        // 4는 폭풍방패의 번개 면역·화염 감소·탄 감소까지다.
        public int Traits;
        public const int NewTraits = 4;

        // 1개당 룬 효과. 층이 오르면 커지는 시험값이며 화면의 설명도 이 값을 읽는다.
        public int WaterArmor => 2 + Floor / 10 + Bonuses.WaterBonus;
        public int FireDamage => 4 + Floor / 3 + Bonuses.FireBonus;
        public int LightningDamage => 2 + Floor / 6 + Bonuses.LightningBonus;
        // 2026-12-29 사용자 결정: 5초. 시간 유물은 1초를 더한다.
        public int FeverLength => 5 + Bonuses.FeverExtra;

        [NonSerialized] private List<TurnEvent> events;
        [NonSerialized] private bool protectedNow;
        public List<TurnEvent> Events => events ??= new List<TurnEvent>();
        private static readonly int[] HintDelays = { 3, 5, 10, 0 };
        public int HintSeconds => HintDelays[Difficulty];
        public bool Finished => Won || Lost;
        public bool InFever => FeverSeconds > 0;
        private bool Guided => TutorialStep >= 0 && TutorialStep < 3;
        public bool CanEnd => !Finished && !InFever && !Guided;
        public bool CanFever => CanEnd && Fever == 150;

        public static TurnBattle Create(int seed, int difficulty, int floor, TurnFight kind,
            int hp, int maxHp, TurnWeapon[] weapons, int[] potions, int fever,
            bool tutorial = false, TurnBonuses bonuses = null, int traits = NewTraits, TurnRole foe = TurnRole.None)
        {
            if (difficulty < 0 || difficulty > 3 || weapons.Length < 1 || weapons.Length > 6 ||
                potions.Length < 3 || potions.Length > 5 || hp < 1 || hp > maxHp)
            {
                throw new ArgumentException("전투 시작 데이터 범위 오류");
            }
            int size = 8 - difficulty;
            TurnBattle b = new TurnBattle
            {
                Kind = kind,
                Floor = floor,
                Difficulty = difficulty,
                Size = size,
                Hp = hp,
                MaxHp = maxHp,
                RandomState = seed == 0 ? 1 : seed,
                Board = new Element[size * size],
                Sealed = new bool[size * size],
                Weapons = Array.ConvertAll(weapons, w => w.Copy()),
                Potions = (int[])potions.Clone(),
                Fever = Math.Min(150, Math.Max(0, fever)),
                TutorialStep = tutorial ? 0 : -1,
                Bonuses = bonuses?.Copy() ?? new TurnBonuses(),
                Wave = 1,
                Turn = 1,
                Traits = traits
            };
            // 첫 항해의 물 → 바람 예시에서 연쇄로 적 차례를 건너뛰지 않는 판이다.
            if (tutorial)
            {
                b.RandomState = 9;
            }
            b.Shuffles = b.Bonuses.Shuffles;
            b.Armor = b.Bonuses.StartArmor;
            // 적의 이동 감소와 같은 상태로 다뤄 화면에 보이고 정화 포션으로 풀 수 있다.
            b.MovePenalty = b.Bonuses.FirstMoveLoss;
            b.Moves = Math.Max(1, 3 + b.Bonuses.ExtraMoves - b.MovePenalty);
            b.Waves = kind != TurnFight.Special ? 1 : GentleStart(difficulty, floor) ? 2 : 2 + b.Next(2);
            b.FillBoard(new TurnBoard(b.Board, b.Sealed, size));
            b.SpawnWave(foe);
            b.RefreshBoard();
            b.Events.Clear();
            return b;
        }

        public bool IsValid()
        {
            if (!ValidProgress() || !ValidLoadout() ||
                Board == null || Board.Length != Size * Size || Sealed == null || Sealed.Length != Board.Length ||
                Enemies == null || Enemies.Length < 1 || Enemies.Length > 3 ||
                Target < -1 || Target >= Enemies.Length || Array.Exists(Board, x => (uint)x >= 5) ||
                Array.Exists(Enemies, e => e == null || !e.IsValid()) || (Target >= 0 && !Enemies[Target].Alive))
            {
                return false;
            }
            bool alive = Array.Exists(Enemies, e => e.Alive);
            if (Finished)
            {
                return Lost || (!alive && Wave == Waves);
            }
            TurnBoard puzzle = new TurnBoard(Board, Sealed, Size);
            if (!alive || puzzle.Scan() || !puzzle.Adjacent(HintA, HintB) || Sealed[HintA] || Sealed[HintB])
            {
                return false;
            }
            puzzle.Exchange(HintA, HintB);
            bool valid = puzzle.Scan();
            puzzle.Exchange(HintA, HintB);
            return valid;
        }

        private bool ValidProgress()
        {
            return Bonuses != null && Bonuses.FeverExtra >= 0 && Bonuses.FeverExtra <= 5 && Difficulty >= 0 && Difficulty <= 3 && Size == 8 - Difficulty && RandomState != 0 &&
                (uint)Kind <= (uint)TurnFight.Special && Floor >= 1 && Turn >= 1 && EnemyTurns >= 0 && Wave >= 1 && Wave <= Waves &&
                (Kind == TurnFight.Special ? Waves == 2 || Waves == 3 : Waves == 1) &&
                Sequence >= 0 && DamageId >= 0 && PotionId >= 0 && TutorialStep >= -1 && TutorialStep <= 3 &&
                !(Won && Lost) && MaxHp > 0 && Hp >= 0 && Hp <= MaxHp && (Hp == 0) == Lost &&
                Armor >= 0 && Earth >= 0 && Earth <= 100 && Shuffles >= 0 && MovePenalty >= 0 && SealTurns >= 0 &&
                Fever >= 0 && Fever <= 150 && FeverSeconds >= 0 && FeverSeconds <= 15 &&
                (!InFever || (Fever == 0 && !Finished)) && (!FeverPrompt || (Moves == 0 && CanFever)) &&
                Moves >= 0 && (Moves > 0 || InFever || FeverPrompt || Finished) && ValidPending();
        }

        private bool ValidLoadout()
        {
            if (Weapons == null || Weapons.Length < 1 || Weapons.Length > 6 ||
                Potions == null || Potions.Length < 3 || Potions.Length > 5 ||
                Array.Exists(Potions, x => x < -1 || x > 4) || Bonuses == null || Bonuses.ExtraMoves < 0 ||
                Bonuses.ConsumableRevives < 0 || Bonuses.PermanentRevives < 0 ||
                Bonuses.FirstMoveLoss < 0 || (uint)Bonuses.EnemyHp > 1000 || (uint)Bonuses.Counter > 100 ||
                (uint)Bonuses.SkillPercent > 100 || (uint)Bonuses.WindBonus > 100 || (uint)Bonuses.EarthBonus > 100)
            {
                return false;
            }
            foreach (TurnWeapon w in Weapons)
            {
                if (w == null || w.Code < 0 || w.Code >= 36 ||
                    w.Ammo < 0 || w.Ammo > w.Capacity || (uint)w.Spare >= 100 || !ValidCharge(w) || !ValidRune(w))
                {
                    return false;
                }
            }
            return true;
        }

        // 룬이 생기기 전의 전투는 Extra가 없거나 0이다.
        private static bool ValidRune(TurnWeapon w) => (uint)w.MainRune <= 5 &&
            (uint)w.Pair <= RuneWeaponBonus.PercentLimit && (w.Extra == null || w.Extra.Length == 0 ||
            (w.Extra.Length == 5 && !Array.Exists(w.Extra, x => (uint)x > 100)));

        // 이전 빌드는 처리 도중 사망한 기록에 요구량과 같은 충전을 남겼다. 확정 패배에서만 받아 정산한다.
        private bool ValidCharge(TurnWeapon w) => w.Charge >= 0 && (w.Charge < Math.Max(1, w.Required) ||
            (Lost && w.Required > 0 && w.Charge == w.Required && w.Charge <= Bonuses.SkillKeep));

        private int Next(int max)
        {
            uint x = unchecked((uint)RandomState);
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            RandomState = unchecked((int)x);
            return (int)(x % max);
        }

        private TurnEvent Emit(TurnEventKind kind, string text, int value = 0, int enemy = -1, int slot = -1)
        {
            TurnEvent item = new TurnEvent
            {
                Kind = kind,
                Enemy = enemy,
                Slot = slot,
                Text = text,
                Value = value,
                Hits = Hits,
                TotalDamage = TotalDamage,
                Hp = enemy < 0 ? Hp : Enemies[enemy].Hp,
                Armor = Armor,
                Turn = Turn,
                Moves = Moves,
                Wave = Wave,
                Target = Target,
                Fever = Fever,
                FeverSeconds = FeverSeconds,
                Enemies = Array.ConvertAll(Enemies, e => e.Snapshot()),
                Sealed = (bool[])Sealed.Clone(),
                PlayerHp = Hp,
                Earth = Earth,
                Ammo = Array.ConvertAll(Weapons, w => w.Ammo),
                Charge = Array.ConvertAll(Weapons, w => w.Charge)
            };
            Events.Add(item);
            return item;
        }

        private void Begin()
        {
            Events.Clear();
            Sequence++;
        }

        /// <summary>첫 전투의 조작 안내를 그만둔다. 남은 전투는 보통 전투처럼 진행한다.</summary>
        public bool SkipTutorial()
        {
            if (Finished || TutorialStep < 0)
            {
                return false;
            }
            Begin();
            TutorialStep = -1;
            return true;
        }

        public bool Select(int i)
        {
            if (Finished || FeverPrompt || i < 0 || i >= Enemies.Length || !Enemies[i].Alive)
            {
                return false;
            }
            Begin();
            Target = i;
            if (TutorialStep == 0)
            {
                TutorialStep = 1;
            }
            return true;
        }

        public bool StartFever()
        {
            if (!CanFever)
            {
                return false;
            }
            Begin();
            FeverPrompt = false;
            Fever = 0;
            FeverSeconds = FeverLength;
            Cleanse();
            Emit(TurnEventKind.FeverStart, "FEVER!");
            RefreshBoard();
            return true;
        }

        /// <summary>입력 가능한 실제 초만 전달한다. 만료되어 정산이 발생했을 때 true.</summary>
        public bool Tick(float deltaSeconds)
        {
            if (!InFever || Finished || !(deltaSeconds > 0))
            {
                return false;
            }
            FeverSeconds = Math.Max(0, FeverSeconds - deltaSeconds);
            if (InFever)
            {
                return false;
            }
            Begin();
            Hits = 0;
            TotalDamage = 0;
            FinishFever();
            // 쌓은 공격을 끝낸 뒤에야 처치, 승리, 웨이브 전환이 일어난다.
            Release();
            if (!ResolveOutcome())
            {
                // 훈련에서 한 번도 맞추지 않았으면 게이지를 다시 채운다.
                ArmTrainingFever();
                if (Moves == 0)
                {
                    EnemyTurn();
                }
            }
            return true;
        }

        private void FinishFever()
        {
            // 남은 시간의 환산은 150을 넘지 않는다(5초는 초당 30, 6초는 초당 25).
            Fever = Math.Min(150, Math.Max(Bonuses.FeverKeep, (int)(150f / FeverLength * FeverSeconds)));
            FeverSeconds = 0;
            Emit(TurnEventKind.FeverEnd, "FEVER 종료", Fever);
        }

        public bool EndTurn()
        {
            if (!CanEnd)
            {
                return false;
            }
            Begin();
            FeverPrompt = false;
            EnemyTurn();
            return true;
        }

        public bool CanUsePotion(int i)
        {
            return CanEnd && !FeverPrompt && i >= 0 && i < Potions.Length &&
                Potions[i] >= 0 && Potions[i] <= 4 && PotionBlock(i) == null;
        }

        /// <summary>지금 써도 효과가 없는 이유. 효과가 있거나 빈 칸이면 null.</summary>
        public string PotionBlock(int i)
        {
            if (i < 0 || i >= Potions.Length)
            {
                return null;
            }
            switch (Potions[i])
            {
                case 0: return Hp >= MaxHp ? "HP가 이미 가득 찼습니다." : null;
                case 1: return Array.Exists(Weapons, w => w.Ammo < w.Capacity) ? null : "장전할 무기가 없습니다.";
                case 2: return MovePenalty > 0 || HasSeal ? null : "풀어야 할 해로운 효과가 없습니다.";
                case 3: return AttackBoost ? "이번 턴에 이미 사용했습니다." : null;
                default: return null;
            }
        }

        public bool UsePotion(int i)
        {
            if (!CanUsePotion(i))
            {
                return false;
            }
            Begin();
            int type = Potions[i];
            Potions[i] = -1;
            PotionId++;
            Emit(TurnEventKind.Potion, new[] { "체력", "탄약", "정화", "공격", "방어" }[type] + " 포션", type);
            switch (type)
            {
                case 0:
                    int heal = Math.Min(MaxHp - Hp, (MaxHp * 3 + 9) / 10);
                    Hp += heal;
                    Emit(TurnEventKind.Heal, "회복", heal);
                    break;
                case 1:
                    Reload(50);
                    break;
                case 2:
                    Cleanse();
                    RefreshBoard();
                    break;
                case 3:
                    AttackBoost = true;
                    break;
                case 4:
                    Armor += (MaxHp + 4) / 5;
                    break;
            }
            return true;
        }

        private void Reload(int percent)
        {
            foreach (TurnWeapon w in Weapons)
            {
                w.Ammo = Math.Min(w.Capacity, w.Ammo + (w.Capacity * percent + 99) / 100);
            }
        }

        // 장전과 같이 용량을 기준으로 올림하며 탄이 있는 무기는 적어도 1발 줄어든다. 탄약이 없는 무기는 그대로다.
        private void DrainAmmo(int percent)
        {
            int total = 0;
            foreach (TurnWeapon w in Weapons)
            {
                int loss = Math.Min(w.Ammo, Math.Max(1, (w.Capacity * percent + 99) / 100));
                w.Ammo -= loss;
                total += loss;
            }
            if (total > 0)
            {
                Emit(TurnEventKind.Status, "탄 " + total + "발 감소", total);
            }
        }
    }
}
