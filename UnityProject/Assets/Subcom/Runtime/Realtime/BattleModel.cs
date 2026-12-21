using System;
using System.Collections.Generic;

namespace Subcom.Realtime
{
    /// <summary>고정 플레이어·공용 탄약·독립 무기·웨이브를 진행하는 Unity 비의존 시험 모델입니다.</summary>
    public sealed class BattleModel
    {
        private const double StepSeconds = 0.01;
        private const double CountdownSeconds = 3;
        private readonly List<EnemyState> enemies = new List<EnemyState>();
        private readonly IReadOnlyList<WaveDefinition> waves;
        private readonly float[] weaponCooldowns;
        private readonly int[] buffs = new int[5];
        private readonly HashSet<long> receivedRewards = new HashSet<long>();
        private readonly float waveDelay;
        private readonly float[] boosts = new float[5];
        private readonly float[] amplifiers = new float[5];
        private bool voyage;
        private long pierceMove;
        private long guardMove;
        private long strikeMove;
        private int strikeCycleTicks;
        private int warningTicks;
        private bool shapeAvailable = true;
        public float Defense { get; }
        private double accumulatedTime;
        private double countdownRemaining;
        private float waveElapsed;
        private float delayRemaining;
        private int nextSpawn;
        private int spawnSequence;

        public Guid BattleId { get; } = Guid.NewGuid();
        public BattlePhase Phase { get; private set; } = BattlePhase.Ready;
        public bool IsPaused { get; private set; }
        public bool IsFinished => Phase == BattlePhase.Won || Phase == BattlePhase.Lost || Phase == BattlePhase.Abandoned;
        public bool CanMatch => !IsPaused && (Phase == BattlePhase.Fighting || Phase == BattlePhase.WaveDelay);
        public float MaxHp { get; }
        public float Hp { get; private set; }
        public AmmoState Ammo { get; }
        public IReadOnlyList<WeaponDefinition> Weapons { get; }
        public IReadOnlyList<EnemyState> Enemies { get; }
        public int WaveNumber { get; private set; } = 1;
        public int WaveCount => waves.Count;
        public int Kills { get; private set; }
        public int Shots { get; private set; }
        public int EnemyAttacks { get; private set; }
        public float Cooldown(int slot) => weaponCooldowns[slot];
        public int AcceptedMatches => receivedRewards.Count;
        public float CountdownRemaining => (float)countdownRemaining;
        public bool PierceReady { get; private set; }
        public bool GuardReady { get; private set; }
        public int PierceUses { get; private set; }
        public int GuardUses { get; private set; }
        public int PierceCharges { get; private set; }
        public int GuardCharges { get; private set; }
        public bool FirstBoss { get; private set; }
        public bool StrikeWarning => warningTicks > 0;
        public float StrikeSeconds => (float)(warningTicks * StepSeconds);
        public bool StrikeFallback { get; private set; }
        public int StrikeProgress { get; private set; }
        public int StrikeCancels { get; private set; }
        public int StrikeBlocks { get; private set; }
        public int StrikeHits { get; private set; }
        public event Action<EnemyState, Element, float> ShotFired;
        // 같은 속성의 장비도 슬롯마다 모델과 티어가 다릅니다.
        public event Action<int, EnemyState> SlotFired;
        public event Action PlayerHit;
        public event Action<WeaponKind> TraitUsed;
        public event Action<bool, bool> StrikeResolved;
        public event Action<BattlePhase> Ended;

        public BattleModel(WeaponDefinition[] weapons, WaveDefinition[] waves, float maxHp, int capacity, int startingAmmo, float waveDelay, float defense = 0, float? startingHp = null)
        {
            if (weapons == null || weapons.Length < 1 || weapons.Length > 6 || Array.Exists(weapons, weapon => weapon == null))
            {
                throw new ArgumentException("Equip between one and six weapons", nameof(weapons));
            }

            if (waves == null || waves.Length == 0 || Array.Exists(waves, wave => wave == null))
            {
                throw new ArgumentException("At least one wave is required", nameof(waves));
            }

            if (!WeaponDefinition.IsPositiveFinite(maxHp) || capacity < 1 || startingAmmo < 0 || startingAmmo > capacity || waveDelay < 0 || float.IsNaN(waveDelay) || float.IsInfinity(waveDelay))
            {
                throw new ArgumentOutOfRangeException(nameof(maxHp));
            }

            Weapons = Array.AsReadOnly((WeaponDefinition[])weapons.Clone());
            this.waves = Array.AsReadOnly((WaveDefinition[])waves.Clone());
            weaponCooldowns = new float[weapons.Length];
            for (int slot = 0; slot < weapons.Length; slot++)
            {
                weaponCooldowns[slot] = weapons[slot].Interval;
            }

            if (!(defense >= 0 && defense <= 1) || (startingHp.HasValue && !(startingHp > 0 && startingHp <= maxHp)))
            {
                throw new ArgumentOutOfRangeException(nameof(defense));
            }

            MaxHp = maxHp;
            Hp = startingHp ?? maxHp;
            Defense = Math.Min(.6f, defense);
            Ammo = new AmmoState(capacity);
            Ammo.Add(startingAmmo);
            this.waveDelay = waveDelay;
            Enemies = enemies.AsReadOnly();
        }

        /// <summary>신규 회차의 두 무기 특성을 켜고, 첫 보스 전투에서만 강타를 활성화합니다.</summary>
        public void ConfigureVoyage(bool firstBoss)
        {
            if (Phase == BattlePhase.Ready)
            {
                voyage = true;
                FirstBoss = firstBoss;
            }
        }

        public void SetAmplifier(Element element, float amount)
        {
            if (Phase == BattlePhase.Ready && amount > 0 && ElementRules.IsValid(element))
            {
                amplifiers[(int)element] = amount;
            }
        }

        public bool UsePotion(int type, float potency)
        {
            if (!CanMatch || !WeaponDefinition.IsPositiveFinite(potency))
            {
                return false;
            }

            if (type == 0 && Hp < MaxHp)
            {
                Hp = Math.Min(MaxHp, Hp + MaxHp * (float)Math.Round(25 * potency, MidpointRounding.AwayFromZero) / 100f);
                return true;
            }

            if (type == 1 && Ammo.Count < Ammo.Capacity)
            {
                Ammo.Add((int)Math.Round(10 * potency, MidpointRounding.AwayFromZero));
                return true;
            }

            if (type >= 2 && type < 7)
            {
                boosts[type - 2] += (float)Math.Round(10 * potency, MidpointRounding.AwayFromZero);
                return true;
            }

            return false;
        }

        public bool Start() => BeginBattle(false);

        public bool StartWithCountdown() => BeginBattle(true);

        private bool BeginBattle(bool countdown)
        {
            if (Phase != BattlePhase.Ready || IsPaused)
            {
                return false;
            }

            if (countdown)
            {
                Phase = BattlePhase.Countdown;
                countdownRemaining = CountdownSeconds;
            }
            else
            {
                BeginWave();
            }

            return true;
        }

        private void BeginWave()
        {
            waveElapsed = 0;
            nextSpawn = 0;
            Phase = BattlePhase.Fighting;
            SpawnDueEnemies();
        }

        public void SetPaused(bool paused)
        {
            if (!IsFinished)
            {
                IsPaused = paused;
                accumulatedTime = 0;
            }
        }

        public bool Abandon()
        {
            if (IsFinished || !IsPaused)
            {
                return false;
            }

            Finish(BattlePhase.Abandoned);
            return true;
        }

        public int GetBuffPercent(Element element)
        {
            if (!ElementRules.IsValid(element))
            {
                throw new ArgumentOutOfRangeException(nameof(element));
            }

            return buffs[(int)element];
        }

        // 기존 호출에는 모양과 교환 정보가 없으므로 기본 보상만 줍니다.
        public bool ApplyMatch(Guid battleId, long rewardId, int color, int count, out int ammoAdded)
        {
            return ApplyMatch(battleId, new TileClear(color, count, MatchShape.Line, 0, 0, rewardId), out ammoAdded);
        }

        /// <summary>전투 ID와 제거 ID로 늦은 보상 및 동일 제거의 중복 반영을 차단합니다.</summary>
        public bool ApplyMatch(Guid battleId, TileClear clear, out int ammoAdded)
        {
            ammoAdded = 0;
            if (!CanMatch || battleId != BattleId || clear.RewardId < 0 || clear.MoveId < 0 || clear.Cascade < 0 ||
                clear.Color < 0 || clear.Color >= 5 ||
                (clear.Shape != MatchShape.Line && !(clear.Shape == MatchShape.Square && clear.Count == 4)) ||
                !MatchRewardPolicy.TryGet(clear.Count, out int ammo, out int bonus) || !receivedRewards.Add(clear.RewardId))
            {
                return false;
            }

            ammoAdded = Ammo.Add(ammo);
            Element element = ElementRules.FromTileColor(clear.Color);
            for (int slot = 0; slot < Weapons.Count; slot++)
            {
                if (Weapons[slot].Element == element)
                {
                    buffs[(int)element] = Math.Min(60, buffs[(int)element] + bonus);
                    break;
                }
            }

            if (voyage && clear.Direct)
            {
                ApplyShape(clear);
            }

            return true;
        }

        private void ApplyShape(TileClear clear)
        {
            bool line = clear.Shape == MatchShape.Line && clear.Count >= 4;
            bool square = clear.Shape == MatchShape.Square;
            if (line && clear.MoveId > pierceMove)
            {
                pierceMove = clear.MoveId;
                if (!PierceReady && HasWeapon(WeaponKind.Bow))
                {
                    PierceReady = true;
                    PierceCharges++;
                }
            }

            if (square && clear.MoveId > guardMove)
            {
                guardMove = clear.MoveId;
                if (!GuardReady && HasWeapon(WeaponKind.Shotgun))
                {
                    GuardReady = true;
                    GuardCharges++;
                }
            }

            if (!StrikeWarning)
            {
                return;
            }

            if (line || square)
            {
                ResolveStrike(enemies[0], line, square);
            }
            else if (StrikeFallback && clear.MoveId > strikeMove)
            {
                strikeMove = clear.MoveId;
                StrikeProgress++;
                if (StrikeProgress == 2)
                {
                    ResolveStrike(enemies[0], true, false);
                }
            }
        }

        private bool HasWeapon(WeaponKind kind)
        {
            for (int i = 0; i < Weapons.Count; i++)
            {
                if (Weapons[i].Kind == kind)
                {
                    return true;
                }
            }

            return false;
        }

        public void Tick(float deltaTime)
        {
            if (IsPaused || IsFinished || Phase == BattlePhase.Ready || !WeaponDefinition.IsPositiveFinite(deltaTime))
            {
                return;
            }

            if (Phase == BattlePhase.Countdown)
            {
                countdownRemaining -= deltaTime;
                if (countdownRemaining > 0.000001)
                {
                    return;
                }

                // 0초에 첫 적을 생성하고 경계 이후의 시간만 이동·사격에 씁니다.
                deltaTime = (float)Math.Max(0, -countdownRemaining);
                countdownRemaining = 0;
                BeginWave();
            }

            // 복귀·장시간 프레임에서 공격을 몰아서 실행하지 않도록 한 프레임의 추격을 제한합니다.
            accumulatedTime += Math.Min(deltaTime, 0.25f);
            while (accumulatedTime + 0.0000001 >= StepSeconds && !IsFinished && !IsPaused)
            {
                // 0.01f의 미세한 음수 오차가 누적되어 10초째 한 틱이 밀리지 않게 합니다.
                accumulatedTime = Math.Max(0, accumulatedTime - StepSeconds);
                Step((float)StepSeconds);
            }
        }

        private void Step(float seconds)
        {
            if (Phase == BattlePhase.WaveDelay)
            {
                delayRemaining -= seconds;
                if (delayRemaining <= 0.000001f)
                {
                    WaveNumber++;
                    BeginWave();
                }

                return;
            }

            waveElapsed += seconds;
            SpawnDueEnemies();
            MoveEnemies(seconds);
            FireWeapons(seconds);
            Kills += enemies.RemoveAll(enemy => enemy.Hp <= 0);
            if (enemies.Count == 0 && nextSpawn == waves[WaveNumber - 1].Spawns.Count)
            {
                if (WaveNumber == WaveCount)
                {
                    Finish(BattlePhase.Won);
                }
                else
                {
                    Phase = BattlePhase.WaveDelay;
                    delayRemaining = waveDelay;
                }

                return;
            }

            AttackPlayer();
        }

        private void SpawnDueEnemies()
        {
            IReadOnlyList<EnemySpawn> spawns = waves[WaveNumber - 1].Spawns;
            while (nextSpawn < spawns.Count && spawns[nextSpawn].Delay <= waveElapsed + 0.000001f)
            {
                enemies.Add(new EnemyState(++spawnSequence, spawns[nextSpawn++]));
            }
        }

        private void MoveEnemies(float seconds)
        {
            foreach (EnemyState enemy in enemies)
            {
                enemy.Distance = Math.Max(Math.Min(1f, enemy.Definition.Range), enemy.Distance - enemy.Definition.Speed * seconds);
                enemy.Cooldown = Math.Max(0, enemy.Cooldown - seconds);
            }
        }

        private void FireWeapons(float seconds)
        {
            // 같은 틱의 잔탄 경합은 슬롯 순서로 처리하는 시험 정책입니다.
            for (int slot = 0; slot < Weapons.Count; slot++)
            {
                WeaponDefinition weapon = Weapons[slot];
                weaponCooldowns[slot] = Math.Max(0, weaponCooldowns[slot] - seconds);
                if (weaponCooldowns[slot] > 0.000001f || Ammo.Count == 0)
                {
                    continue;
                }

                EnemyState target = FindNearestEnemy(weapon.Range);
                if (target == null || !Ammo.TrySpend())
                {
                    continue;
                }

                float bonus = DamageBonus(weapon.Element, weapon.Kind == WeaponKind.Staff);
                float damage = weapon.BaseDamage * weapon.GradeMultiplier * (1f + bonus / 100f) * ElementRules.DamageMultiplier(weapon.Element, target.Definition.Element);
                target.Hp = Math.Max(0, target.Hp - damage);
                if (weapon.Kind == WeaponKind.Bow && PierceReady)
                {
                    PierceReady = false;
                    PierceUses++;
                    EnemyState second = FindNearestEnemy(weapon.Range, target);
                    EnemyState pierced = second ?? target;
                    pierced.Hp = Math.Max(0, pierced.Hp - damage * (second == null ? .3f : .6f));
                    TraitUsed?.Invoke(WeaponKind.Bow);
                }

                weaponCooldowns[slot] = weapon.Interval;
                Shots++;
                ShotFired?.Invoke(target, weapon.Element, damage);
                SlotFired?.Invoke(slot, target);
            }
        }

        public float DamageBonus(Element element, bool staff = false)
        {
            int index = (int)element;
            float match = Math.Min(60f, buffs[index] * (1f + amplifiers[index] / 3f));
            return match * (staff ? 1.5f : 1f) + boosts[index];
        }

        private EnemyState FindNearestEnemy(float range, EnemyState exclude = null)
        {
            EnemyState target = null;
            foreach (EnemyState enemy in enemies)
            {
                // 같은 거리에서는 먼저 생성된 적을 유지합니다.
                if (enemy != exclude && enemy.Hp > 0 && enemy.Distance <= range && (target == null || enemy.Distance < target.Distance))
                {
                    target = enemy;
                }
            }

            return target;
        }

        private void AttackPlayer()
        {
            // 같은 틱에는 플레이어 사격을 먼저 판정해 처치한 적의 반격을 차단합니다.
            foreach (EnemyState enemy in enemies)
            {
                if (enemy.Distance > enemy.Definition.Range)
                {
                    continue;
                }

                if (FirstBoss && enemy.SpawnId == 1 && UpdateStrike(enemy))
                {
                    return;
                }

                if (enemy.Cooldown > 0.000001f)
                {
                    continue;
                }

                enemy.Cooldown = enemy.Definition.Interval;
                EnemyAttacks++;
                if (!ConsumeGuard())
                {
                    ReceiveDamage(enemy.Definition.Damage);
                    if (IsFinished)
                    {
                        return;
                    }
                }
            }
        }

        private bool ConsumeGuard()
        {
            if (!GuardReady)
            {
                return false;
            }

            GuardReady = false;
            GuardUses++;
            TraitUsed?.Invoke(WeaponKind.Shotgun);
            return true;
        }

        private void ReceiveDamage(float amount)
        {
            Hp = Math.Max(0, Hp - amount * (1 - Defense));
            PlayerHit?.Invoke();
            if (Hp == 0)
            {
                Finish(BattlePhase.Lost);
            }
        }

        private const int StrikeInterval = (int)(10 / StepSeconds);
        private const int WarningDuration = (int)(5 / StepSeconds);

        /// <summary>보드가 안정될 때만 갱신합니다. 대체 과제로 전환한 뒤에는 시간을 반복 연장하지 않습니다.</summary>
        public void SetStrikeShapeAvailable(bool available)
        {
            shapeAvailable = available;
            if (StrikeWarning && !StrikeFallback && !available)
            {
                StrikeFallback = true;
                warningTicks = WarningDuration;
            }
        }

        private bool UpdateStrike(EnemyState boss)
        {
            strikeCycleTicks++;
            if (StrikeWarning)
            {
                warningTicks--;
                if (warningTicks == 0)
                {
                    ResolveStrike(boss, false, false);
                }

                return true;
            }

            if (strikeCycleTicks < StrikeInterval)
            {
                return false;
            }

            strikeCycleTicks = 0;
            warningTicks = WarningDuration;
            StrikeFallback = !shapeAvailable;
            StrikeProgress = 0;
            return true;
        }

        private void ResolveStrike(EnemyState boss, bool cancelled, bool blocked)
        {
            warningTicks = 0;
            StrikeFallback = false;
            boss.Cooldown = boss.Definition.Interval;
            if (cancelled)
            {
                StrikeCancels++;
            }
            else
            {
                EnemyAttacks++;
                blocked = ConsumeGuard() || blocked;
                if (blocked)
                {
                    StrikeBlocks++;
                }
                else
                {
                    StrikeHits++;
                }
            }

            StrikeResolved?.Invoke(cancelled, blocked);
            if (!cancelled && !blocked)
            {
                ReceiveDamage(2 * boss.Definition.Damage);
            }
        }

        private void Finish(BattlePhase result)
        {
            if (IsFinished)
            {
                return;
            }

            Phase = result;
            IsPaused = false;
            countdownRemaining = 0;
            PierceReady = false;
            GuardReady = false;
            warningTicks = 0;
            StrikeFallback = false;
            Array.Clear(buffs, 0, buffs.Length);
            Array.Clear(boosts, 0, boosts.Length);
            accumulatedTime = 0;
            Ended?.Invoke(result);
        }
    }
}
