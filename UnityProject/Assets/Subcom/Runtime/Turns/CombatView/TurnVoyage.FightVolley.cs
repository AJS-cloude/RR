using System.Collections.Generic;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    // 공격 한 번의 발사 목록과 그에 맞춘 몸 동작, 근접 궤적, 보호막. 피해와 발수는 모델의 타격 사건을 따른다.
    public sealed partial class TurnVoyage
    {
        /// <summary>타격 사건 하나에 대응하는 한 발. 시각은 fightPoseClock 기준이다.</summary>
        private readonly struct FightShot
        {
            public readonly float Launch;
            public readonly float Due;
            public readonly int Enemy;

            public FightShot(float launch, float due, int enemy)
            {
                Launch = launch;
                Due = due;
                Enemy = enemy;
            }
        }

        private const float ShieldSeconds = 0.5f;
        private const float KickSeconds = 0.12f;
        private readonly List<FightShot> fightShots = new();
        // 칸마다의 근접 궤적. 근접 무기가 아니면 null이다.
        private readonly RuneMotionSheet[] fightTrails = new RuneMotionSheet[6];
        private Vector2 fightTrailCenter;
        private int fightVolley;
        private float fightShieldTime = -100;
        private int fightShieldValue;

        private void ResetFightVolley()
        {
            fightShots.Clear();
            fightVolley = 0;
            fightShieldTime = -100;
        }

        private void LoadFightTrails(RuneMotionLibrary library)
        {
            System.Array.Clear(fightTrails, 0, fightTrails.Length);
            for (int i = 0; i < battle.Weapons.Length; i++)
            {
                TurnWeapon weapon = battle.Weapons[i];
                if (AttackMotion.Of(weapon.Kind).Lunge)
                {
                    fightTrails[i] = library.Find($"FX/{VRunes[WeaponEffect]}/{(WeaponKind)weapon.Kind}");
                }
            }
        }

        // 공격 사건이 시작될 때 첫 발을 넣는다. 나머지는 앞선 타격이 재생될 때 하나씩 더한다.
        private void StartFightVolley(TurnEvent step)
        {
            fightShots.Clear();
            fightVolley = 0;
            foreach (TurnEvent next in fightSequence)
            {
                if (next.Kind == Kind.Basic || next.Kind == Kind.Skill)
                {
                    break;
                }
                if (next.Kind == Kind.Hit && next.Slot == step.Slot)
                {
                    fightVolley++;
                }
            }
            AddFightShot(step.Enemy, fightPoseClock + fightDuration);
        }

        // 다음 타격까지 반격이나 상태 이상이 끼면 그만큼 늦게 쏜다. 표적이 바뀌면 새 표적으로 쏜다.
        private void ContinueFightVolley(TurnEvent hit)
        {
            if (fightAttack == null || hit.Slot != fightAttack.Slot ||
                !AttackMotion.Of(battle.Weapons[hit.Slot].Kind).Burst)
            {
                return;
            }
            float wait = fightDuration;
            foreach (TurnEvent next in fightSequence)
            {
                if (next.Kind == Kind.Basic || next.Kind == Kind.Skill)
                {
                    return;
                }
                if (next.Kind == Kind.Hit && next.Slot == hit.Slot)
                {
                    AddFightShot(next.Enemy, fightPoseClock + wait);
                    return;
                }
                wait += FightDuration(next);
            }
        }

        private void AddFightShot(int enemy, float due)
        {
            bool hero = fightAttack.Slot == 0 && fightAction != null;
            float flight = hero ? AttackMotion.HeroFlight : AttackMotion.AssistFlight;
            float sound = hero ? fightAction.hitDelay / (float)fightAction.fps : AttackMotion.AssistFlight;
            fightShots.Add(new FightShot(due - flight, due, enemy));
            fightLaunchTime = Mathf.Max(fightPoseClock, due - sound);
        }

        // 연발은 한 발씩 끊어 재생한다. 다음 발까지 시간이 남으면 조준 자세로 기다리고, 마지막 발 뒤에는 복귀 동작으로 넘어간다.
        private int HeroActionFrame()
        {
            int[] marks = fightAction.events;
            if (fightShots.Count == 0 || marks.Length == 0)
            {
                return Mathf.FloorToInt(AttackAge * fightAction.fps);
            }
            int shot = Mathf.Min(fightShots.Count, marks.Length) - 1;
            float left = fightShots[fightShots.Count - 1].Due - fightPoseClock;
            if (left <= 0)
            {
                return marks[marks.Length - 1] + fightAction.hitDelay + Mathf.FloorToInt(-left * fightAction.fps);
            }
            int target = marks[shot] + fightAction.hitDelay;
            if (fightShots.Count == 1)
            {
                return Mathf.Max(0, target + Mathf.FloorToInt(-left * fightAction.fps));
            }
            int start = shot > 0 ? marks[shot - 1] + fightAction.hitDelay : 0;
            float rate = (target - start) / AttackMotion.BurstSeconds;
            return Mathf.Max(start, target + Mathf.FloorToInt(-left * rate));
        }

        // 가장 최근에 나간 발의 반동. 연발의 마지막 발은 따로 정한 크기를 쓴다.
        private float FightKick(AttackMotion motion)
        {
            for (int i = fightShots.Count - 1; i >= 0; i--)
            {
                float age = fightPoseClock - fightShots[i].Launch;
                if (age < 0)
                {
                    continue;
                }
                float size = i == fightVolley - 1 ? motion.LastKick : motion.Kick;
                return size * Mathf.Clamp01(1 - age / KickSeconds) * (fightCalm ? 0.3f : 1);
            }
            return 0;
        }

        // 적과 피격 효과에 가리지 않게 맨 앞에 그린다. 위치는 이번 프레임에 그린 몸이나 무기를 따른다.
        private void DrawFightTrail()
        {
            RuneMotionSheet trail = fightAttack != null ? fightTrails[fightAttack.Slot] : null;
            if (trail == null || fightShots.Count == 0)
            {
                return;
            }
            int slot = fightAttack.Slot;
            float age = (fightPoseClock - fightShots[0].Due + AttackMotion.TrailLead) * AttackMotion.TrailRate;
            if (age < 0)
            {
                return;
            }
            float size = slot == 0 ? HeroSize : 110;
            Vector2 offset = Pixel84.FlashOffset((WeaponKind)battle.Weapons[slot].Kind, Mathf.FloorToInt(age * trail.fps));
            FightSprite(trail, age, fightTrailCenter + offset * (size / 128), size, fightWhiteTrails[slot]);
        }

        private void StartFightShield(TurnEvent step)
        {
            // 방어 스킬이므로 쏘는 동작과 총성을 내지 않는다.
            fightAttack = null;
            fightShots.Clear();
            fightLaunchTime = float.PositiveInfinity;
            fightShieldTime = fightPoseClock;
            fightShieldValue = step.Value;
            Chime(Sfx.Potion);
        }

        private void DrawFightShield(Vector2 center)
        {
            float age = fightPoseClock - fightShieldTime;
            if (age < 0 || age >= ShieldSeconds)
            {
                return;
            }
            float grow = fightCalm ? 1 : Mathf.Clamp01(0.6f + age * 4);
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((ShieldSeconds - age) * 5));
            FightPicture(FightImage("GuardAura"), FightCenter(center, HeroSize * grow));
            FightPicture(FightImage("Shield"), FightCenter(center + new Vector2(HeroSize * 0.3f, 0), 74 * grow));
            GUI.color = old;
            FightText(new Rect(center.x - 85, center.y - HeroSize * 0.5f - 6, 170, 34), $"방어 +{fightShieldValue}", 24, FightAqua);
        }
    }
}
