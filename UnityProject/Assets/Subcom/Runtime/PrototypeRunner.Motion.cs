using System.Collections.Generic;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private sealed class SlotMotion
        {
            public WeaponKind Kind;
            public RuneMotionSheet Idle;
            public RuneMotionSheet Action;
            public RuneMotionSheet Flash;
            public RuneMotionSheet Impact;
        }

        private sealed class EnemyPose
        {
            public int Sprite;
            public float X;
            public float Y;
            public float Scale;
            public float LastImpactEnd;
        }

        private struct AttackMotion
        {
            public SlotMotion Model;
            public EnemyState Target;
            public float Start;
            public float FlashAt;
            public float HitAt;
            public float End;
        }

        private readonly RuneMotionSheet[] enemyIdle = new RuneMotionSheet[4];
        private readonly RuneMotionSheet[] enemyHurt = new RuneMotionSheet[4];
        private readonly List<AttackMotion> attacks = new List<AttackMotion>(12);
        private readonly Dictionary<EnemyState, EnemyPose> enemyPoses = new Dictionary<EnemyState, EnemyPose>();
        private SlotMotion[] motionSlots;
        private AttackMotion lastAttack;
        private float motionTime;
        private float finishingEnd;
        private bool HasFinishingImpacts => motionTime < finishingEnd;
        private bool ShowingFinalImpact => HasFinishingImpacts && battleModel.Phase == BattlePhase.Won;

        private void ResetMotion()
        {
            pixel84Heroes.Clear();
            motionTime = 0;
            finishingEnd = 0;
            attacks.Clear();
            enemyPoses.Clear();
            RuneMotionLibrary library = battleArt?.Library;
            for (int i = 0; i < enemyIdle.Length; i++)
            {
                enemyIdle[i] = library?.Find($"Enemy/e{i}/Idle");
                enemyHurt[i] = library?.Find($"Enemy/e{i}/Hurt");
            }

            motionSlots = new SlotMotion[battleModel.Weapons.Count];
            for (int slot = 0; slot < motionSlots.Length; slot++)
            {
                WeaponDefinition weapon = battleModel.Weapons[slot];
                int code = run == null ? (int)weapon.Kind : run.Weapons[slot].Code;
                Texture2D icon = equipmentArt?.WeaponIcon(code);
                if (library == null || icon == null)
                {
                    continue;
                }

                WeaponKind kind = weapon.Kind;
                bool swing = kind == WeaponKind.Sword || kind == WeaponKind.Mace ||
                    kind == WeaponKind.Spear || kind == WeaponKind.Staff;
                string hero = $"Hero/{icon.name}/";
                string fx = $"FX/{weapon.Element}/";
                motionSlots[slot] = new SlotMotion
                {
                    Kind = kind,
                    Idle = library.Find(hero + "Idle"),
                    Action = library.Find(hero + (swing ? "Swing" : "Shot1")),
                    Flash = library.Find(fx + (swing ? kind.ToString() : "Flash")),
                    Impact = library.Find(fx + "Impact")
                };
                CacheHeroSheet(motionSlots[slot].Idle);
                CacheHeroSheet(motionSlots[slot].Action);
            }
            lastAttack = default;
        }

        // 시간은 Update에서만 전진합니다. IMGUI의 Layout과 Repaint는 같은 시각을 읽습니다.
        private void AdvanceMotion(float elapsed)
        {
            motionTime += elapsed;
            for (int i = attacks.Count - 1; i >= 0; i--)
            {
                if (motionTime >= attacks[i].End)
                {
                    attacks.RemoveAt(i);
                }
            }
        }

        private void HandleSlotFired(int slot, EnemyState target)
        {
            SlotMotion model = motionSlots[slot];
            RuneMotionSheet action = model?.Action;
            if (action == null || action.events == null || action.events.Length == 0)
            {
                return;
            }

            if (!enemyPoses.TryGetValue(target, out EnemyPose pose))
            {
                // 생성과 처치가 같은 프레임이면 직전에 그린 좌표가 없습니다.
                int sprite = EnemySprite(target);
                pose = new EnemyPose
                {
                    Sprite = sprite,
                    X = EnemyFootX(target.Distance),
                    Y = BattleFootY,
                    Scale = EnemyScale(sprite)
                };
                enemyPoses.Add(target, pose);
            }

            // Swing과 Shot1은 발동 이벤트가 하나이며, 피격 지연도 동작 프레임 단위입니다.
            float flashAt = motionTime + action.events[0] / (float)action.fps;
            float hitAt = flashAt + action.hitDelay / (float)action.fps;
            float lastHit = hitAt + Duration(model.Impact);
            pose.LastImpactEnd = Mathf.Max(pose.LastImpactEnd, lastHit);
            if (target.Hp <= 0)
            {
                finishingEnd = Mathf.Max(finishingEnd, pose.LastImpactEnd);
            }
            lastAttack = new AttackMotion
            {
                Model = model,
                Target = target,
                Start = motionTime,
                FlashAt = flashAt,
                HitAt = hitAt,
                End = Mathf.Max(motionTime + Duration(action), hitAt + Duration(enemyHurt[pose.Sprite]))
            };
            attacks.Add(lastAttack);
        }

        private static float Duration(RuneMotionSheet sheet)
        {
            return sheet != null ? sheet.Count / (float)sheet.fps : 0;
        }

        private void DrawMotionHero(float footX, float footY, float scale)
        {
            if (motionSlots == null || motionSlots.Length == 0)
            {
                return;
            }
            SlotMotion held = lastAttack.Model ?? motionSlots[0];
            if (held == null)
            {
                return;
            }
            AttackMotion pose = lastAttack;
            // 한 몸에는 가장 최근 동작을 쓰되 발동 중인 장비를 우선합니다.
            foreach (AttackMotion shot in attacks)
            {
                if (motionTime >= shot.FlashAt && motionTime < shot.FlashAt + Duration(shot.Model.Flash) &&
                    (pose.FlashAt > motionTime || shot.FlashAt >= pose.FlashAt))
                {
                    pose = shot;
                }
            }
            float actionAge = motionTime - pose.Start;
            float duration = Duration(pose.Model?.Action);
            if (actionAge < duration)
            {
                DrawMotionFrame(pose.Model.Action, actionAge, footX, footY, scale);
            }
            else
            {
                DrawMotionFrame(held.Idle, actionAge - duration, footX, footY, scale);
            }
            foreach (AttackMotion shot in attacks)
            {
                float age = motionTime - shot.FlashAt;
                RuneMotionSheet flash = shot.Model.Flash;
                if (age < 0 || flash == null || age >= Duration(flash))
                {
                    continue;
                }
                Vector2 offset = Vector2.zero;
                if (pixel84Heroes.TryGetValue(shot.Model.Action, out Texture2D skin) && skin != null)
                {
                    // 검의 궤적은 새 시트 안에 그려져 있어 속성 섬광과 겹치지 않도록 한다.
                    if (shot.Model.Kind == WeaponKind.Sword)
                    {
                        continue;
                    }
                    offset = Pixel84.FlashOffset(shot.Model.Kind, Mathf.FloorToInt(age * flash.fps)) * scale;
                }
                DrawMotionFrame(flash, age, footX + offset.x, footY + offset.y, scale);
            }
        }

        private void DrawMotionEnemy(EnemyState enemy, int sprite, float footX, float footY, float scale)
        {
            if (!enemyPoses.TryGetValue(enemy, out EnemyPose pose))
            {
                pose = new EnemyPose();
                enemyPoses.Add(enemy, pose);
            }
            pose.Sprite = sprite;
            pose.X = footX;
            pose.Y = footY;
            pose.Scale = scale;
            DrawEnemyPose(enemy, pose);
        }

        private void DrawEnemyPose(EnemyState enemy, EnemyPose pose)
        {
            float hitAge = float.PositiveInfinity;
            foreach (AttackMotion shot in attacks)
            {
                if (shot.Target == enemy && motionTime >= shot.HitAt)
                {
                    hitAge = Mathf.Min(hitAge, motionTime - shot.HitAt);
                }
            }
            RuneMotionSheet hurt = enemyHurt[pose.Sprite];
            bool reacting = hitAge < Duration(hurt);
            DrawMotionFrame(reacting ? hurt : enemyIdle[pose.Sprite], reacting ? hitAge : motionTime,
                pose.X, pose.Y, pose.Scale);
            foreach (AttackMotion shot in attacks)
            {
                if (shot.Target == enemy)
                {
                    DrawMotionFrame(shot.Model.Impact, motionTime - shot.HitAt, pose.X, pose.Y, pose.Scale);
                }
            }
        }

        private void DrawFinishingImpacts()
        {
            // 판정 직후 모델에서 사라진 적만 마지막 화면 좌표에 잠시 남깁니다.
            foreach (KeyValuePair<EnemyState, EnemyPose> entry in enemyPoses)
            {
                if (entry.Key.Hp <= 0 && motionTime < entry.Value.LastImpactEnd)
                {
                    DrawEnemyPose(entry.Key, entry.Value);
                }
            }
        }

        private void DrawMotionFrame(RuneMotionSheet sheet, float age, float x, float y, float scale)
        {
            if (Event.current.type != EventType.Repaint || sheet == null || age < 0)
            {
                return;
            }
            int index = Mathf.FloorToInt(age * sheet.fps);
            if (!sheet.loop && index >= sheet.Count)
            {
                return;
            }
            Sprite frame = sheet.Frame(index);
            if (frame == null)
            {
                return;
            }

            // 프레임과 재생 시각은 원본 라이브러리가 계속 결정합니다.
            if (!pixel84Heroes.TryGetValue(sheet, out Texture2D texture) || texture == null)
            {
                texture = frame.texture;
            }
            Rect rect = frame.rect;
            Rect uv = new Rect(rect.x / texture.width, rect.y / texture.height,
                rect.width / texture.width, rect.height / texture.height);
            // 시트의 좌상단 기준 발 피벗은 모든 합본과 효과에서 (64, 100)입니다.
            Rect cell = new Rect(x - 64 * scale, y - 100 * scale, 128 * scale, 128 * scale);
            GUI.DrawTextureWithTexCoords(cell, texture, uv, true);
        }
    }
}
