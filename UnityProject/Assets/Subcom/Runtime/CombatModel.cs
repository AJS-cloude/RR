using System;
using System.Collections.Generic;

namespace Subcom
{
    /// <summary>퍼즐 준비 → 플레이어 발사 → 적 공격 순서와 전투 상태를 관리합니다.</summary>
    public sealed class CombatModel
    {
        public sealed class Enemy
        {
            public float X = 0.76f;
            public float Y = 0.65f;
            public float Hp = EnemyMaxHp;
        }

        public const int MaxHp = 20;
        public const int MaxEnemies = 1;
        public const int AttacksPerTurn = 3;
        public const int MovesPerRound = 5;
        public const int MaxWeaponCount = 6;
        public const float EnemyMaxHp = 18f;
        public const float BasicInterval = 0.65f;
        private const float FirstAttackDelay = 0.25f;
        private const float MaximumTickDelta = 0.1f;
        private const int EnemyAttackDamage = 2;
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<WeaponState> weapons = new List<WeaponState>();
        private readonly Random random;
        private float attackCooldown;
        private int baseAttacksLeft;
        public IReadOnlyList<Enemy> Enemies => enemies;
        public IReadOnlyList<WeaponState> Weapons => weapons.AsReadOnly();
        public WeaponElement EquippedElement => weapons[0].Element;
        public AmmoState Ammo => weapons[0].Ammo;
        public WeaponElement LastShotElement { get; private set; }
        public CombatPhase Phase { get; private set; } = CombatPhase.Puzzle;
        public int Hp { get; private set; } = MaxHp;
        public bool IsAlive => Hp > 0;
        public bool CanStartBattle => Phase == CombatPhase.Puzzle && IsAlive;
        public bool CanMatch => CanStartBattle && MovesLeft > 0;
        public int MovesLeft { get; private set; } = MovesPerRound;
        public int RoundNumber { get; private set; } = 1;
        public int DamageBonusPercent { get; private set; }
        public int PlayerAttacksLeft { get; private set; } = AttacksPerTurn;
        public int EnemyAttacksLeft { get; private set; } = AttacksPerTurn;
        public int EnemyShots { get; private set; }
        public int BasicShots { get; private set; }
        public int BonusShots { get; private set; }
        public int Kills { get; private set; }
        public float PlayerX => 0.20f;
        public float PlayerY => 0.65f;
        public int PlannedAttacks => AttacksPerTurn + TotalAmmo;

        public int TotalAmmo
        {
            get
            {
                int total = 0;
                foreach (WeaponState weapon in weapons)
                {
                    total += weapon.Ammo.Count;
                }

                return total;
            }
        }

        public event Action EnemyDefeated;
        public event Action<float, float, bool> ShotFired;
        public event Action PlayerHit;
        public CombatModel(int seed, params WeaponElement[] equipped)
        {
            random = new Random(seed);
            if (equipped == null || equipped.Length == 0)
            {
                equipped = new[]
                {
                    WeaponElement.Fire
                };
            }

            if (equipped.Length > MaxWeaponCount)
            {
                throw new ArgumentException("Maximum six weapons", nameof(equipped));
            }

            foreach (WeaponElement element in equipped)
            {
                if ((int)element < 0 || (int)element >= PuzzleBoard.ColorCount)
                {
                    throw new ArgumentException("Invalid element", nameof(equipped));
                }

                weapons.Add(new WeaponState(element));
            }

            enemies.Add(new Enemy());
        }

        public bool TryUsePuzzleMove()
        {
            if (!CanMatch)
            {
                return false;
            }

            MovesLeft--;
            return true;
        }

        /// <summary>연쇄 처리가 끝난 뒤 전투 시작 버튼에서 호출합니다.</summary>
        public bool BeginPlayerTurn()
        {
            if (!CanStartBattle)
            {
                return false;
            }

            PlayerAttacksLeft = PlannedAttacks;
            baseAttacksLeft = AttacksPerTurn;
            Phase = CombatPhase.PlayerAttack;
            attackCooldown = FirstAttackDelay;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsAlive || Phase == CombatPhase.Puzzle || deltaTime <= 0)
            {
                return;
            }

            attackCooldown -= Math.Min(deltaTime, MaximumTickDelta);
            if (attackCooldown > 0)
            {
                return;
            }

            attackCooldown = BasicInterval;
            if (Phase == CombatPhase.PlayerAttack)
            {
                ResolvePlayerAttack();
            }
            else if (Phase == CombatPhase.EnemyAttack)
            {
                ResolveEnemyAttack();
            }
        }

        private void ResolvePlayerAttack()
        {
            // 마지막 발사 표시를 한 간격 유지한 뒤 적 공격으로 넘깁니다.
            if (PlayerAttacksLeft == 0)
            {
                Phase = CombatPhase.EnemyAttack;
                return;
            }

            bool isExtraShot = baseAttacksLeft == 0;
            WeaponState firingWeapon = TakeFiringWeapon(isExtraShot);
            if (firingWeapon == null)
            {
                PlayerAttacksLeft = 0;
                DamageBonusPercent = 0;
                return;
            }

            Enemy enemy = enemies[0];
            LastShotElement = firingWeapon.Element;
            PlayerAttacksLeft--;
            enemy.Hp -= 1f + DamageBonusPercent / 100f;
            // 마지막 발사에도 보너스를 적용한 뒤 해제합니다. 턴 종료와는 별개입니다.
            if (PlayerAttacksLeft == 0)
            {
                DamageBonusPercent = 0;
            }

            if (isExtraShot)
            {
                BonusShots++;
            }
            else
            {
                BasicShots++;
            }

            ShotFired?.Invoke(enemy.X, enemy.Y, isExtraShot);
            if (enemy.Hp <= 0)
            {
                DefeatEnemy();
            }
        }

        private WeaponState TakeFiringWeapon(bool isExtraShot)
        {
            if (!isExtraShot)
            {
                int slot = (AttacksPerTurn - baseAttacksLeft) % weapons.Count;
                baseAttacksLeft--;
                return weapons[slot];
            }

            WeaponState weapon = weapons.Find(candidate => candidate.Ammo.Count > 0);
            weapon?.Ammo.TrySpend();
            return weapon;
        }

        private void ResolveEnemyAttack()
        {
            if (EnemyAttacksLeft == 0)
            {
                BeginNextRound();
                return;
            }

            EnemyAttacksLeft--;
            EnemyShots++;
            Hp = Math.Max(0, Hp - EnemyAttackDamage);
            PlayerHit?.Invoke();
            if (!IsAlive)
            {
                DamageBonusPercent = 0;
                Phase = CombatPhase.Defeated;
            }
            else if (EnemyAttacksLeft == 0)
            {
                BeginNextRound();
            }
        }

        private void DefeatEnemy()
        {
            enemies.Clear();
            Kills++;
            PlayerAttacksLeft = 0;
            EnemyAttacksLeft = 0;
            EnemyDefeated?.Invoke();
            DamageBonusPercent = 0;
            enemies.Add(new Enemy());
            BeginNextRound();
        }

        private void BeginNextRound()
        {
            RoundNumber++;
            PlayerAttacksLeft = AttacksPerTurn;
            EnemyAttacksLeft = AttacksPerTurn;
            MovesLeft = MovesPerRound;
            Phase = CombatPhase.Puzzle;
            attackCooldown = 0;
        }

        public int ApplyClear(TileClear clear)
        {
            // 이동수가 0이어도 마지막 이동에서 발생한 연쇄 보상은 지급합니다.
            if (!CanStartBattle)
            {
                return 0;
            }

            DamageBonusPercent += PuzzleRewardPolicy.DamagePercentFor(clear);
            if (!PuzzleRewardPolicy.IsValid(clear))
            {
                return 0;
            }

            List<WeaponState> matching = weapons.FindAll(weapon => (int)weapon.Element == clear.Color);
            // 같은 속성의 중복 장착 시 하나를 선택하는 것은 현재 임시 정책입니다.
            List<WeaponState> candidates = matching.Count > 0 ? matching : weapons;
            WeaponState recipient = candidates[random.Next(candidates.Count)];
            return recipient.Ammo.Add(PuzzleRewardPolicy.AmmoFor(clear, matching.Count > 0));
        }
    }
}
