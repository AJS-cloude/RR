using System;
using System.Collections.Generic;

namespace Subcom
{
    // Coordinates are normalized to the combat rectangle, independent of rendering.
    public sealed class CombatModel
    {
        public sealed class Enemy
        {
            public float X, Y;
            public int Hp = 3;
            internal float ContactCooldown;
        }

        public const int MaxHp = 20;
        public const int MaxEnemies = 12;
        public const float AttackRange = 0.28f;
        private readonly Random random;
        private readonly List<Enemy> enemies = new List<Enemy>();
        public IReadOnlyList<Enemy> Enemies => enemies;
        public int Hp { get; private set; } = MaxHp;
        public int Shield { get; private set; }
        public int NextAttackBonus { get; private set; }
        public int Kills { get; private set; }
        public float PlayerX { get; private set; } = 0.5f;
        public float PlayerY { get; private set; } = 0.5f;
        public float SlowSeconds { get; private set; }
        public bool IsAlive => Hp > 0;
        private float attackCooldown;
        private float spawnCooldown;
        public event Action EnemyDefeated;

        public CombatModel(int seed) { random = new Random(seed); }

        public void Tick(float deltaTime, float moveX, float moveY)
        {
            if (!IsAlive || deltaTime <= 0) return;
            // Discard long frame gaps rather than simulating damage on app resume.
            float dt = Math.Min(deltaTime, 0.1f);
            float length = (float)Math.Sqrt(moveX * moveX + moveY * moveY);
            if (length > 1) { moveX /= length; moveY /= length; }
            PlayerX = Clamp(PlayerX + moveX * dt * 0.45f, 0.04f, 0.96f);
            PlayerY = Clamp(PlayerY + moveY * dt * 0.45f, 0.04f, 0.96f);
            spawnCooldown -= dt;
            if (spawnCooldown <= 0 && enemies.Count < MaxEnemies)
            {
                enemies.Add(new Enemy { X = random.Next(2), Y = (float)random.NextDouble() });
                spawnCooldown = 2f;
            }
            SlowSeconds = Math.Max(0, SlowSeconds - dt);
            float speed = SlowSeconds > 0 ? 0.04f : 0.10f;
            foreach (Enemy enemy in enemies)
            {
                float dx = PlayerX - enemy.X, dy = PlayerY - enemy.Y;
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);
                if (distance > 0.025f)
                {
                    float step = Math.Min(speed * dt, distance);
                    enemy.X += dx / distance * step;
                    enemy.Y += dy / distance * step;
                }
                enemy.ContactCooldown -= dt;
                if (distance < 0.065f && enemy.ContactCooldown <= 0)
                {
                    int absorbed = Math.Min(Shield, 1);
                    Shield -= absorbed;
                    Hp = Math.Max(0, Hp - (1 - absorbed));
                    enemy.ContactCooldown = 1f;
                    if (!IsAlive) return;
                }
            }
            attackCooldown -= dt;
            if (attackCooldown > 0) return;
            Enemy nearest = null;
            float best = AttackRange * AttackRange;
            foreach (Enemy enemy in enemies)
            {
                float dx = PlayerX - enemy.X, dy = PlayerY - enemy.Y;
                float squared = dx * dx + dy * dy;
                if (squared <= best) { best = squared; nearest = enemy; }
            }
            if (nearest == null) return;
            nearest.Hp -= 1 + NextAttackBonus;
            NextAttackBonus = 0;
            attackCooldown = 0.65f;
            RemoveDefeated();
        }

        public void ApplyClear(TileClear clear)
        {
            if (!IsAlive || clear.Count < 3) return;
            int power = Math.Min(clear.Count, 36);
            switch (clear.Color)
            {
                case 0:
                    foreach (Enemy enemy in enemies) enemy.Hp -= power;
                    RemoveDefeated();
                    break;
                case 1: Shield = Math.Min(20, Shield + power); break;
                case 2: Hp = Math.Min(MaxHp, Hp + power); break;
                case 3: NextAttackBonus = Math.Min(20, NextAttackBonus + power); break;
                case 4: SlowSeconds = Math.Min(10f, SlowSeconds + power); break;
            }
        }

        private void RemoveDefeated()
        {
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                if (enemies[i].Hp > 0) continue;
                enemies.RemoveAt(i);
                Kills++;
                EnemyDefeated?.Invoke();
            }
        }

        private static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));
    }
}
