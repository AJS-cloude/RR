using Subcom.Realtime;
using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    // 사건 하나의 연출 시작, 소리, 길이. 재생 순서는 FightPlayback이 정한다.
    public sealed partial class TurnVoyage
    {
        private void BeginFightEvent(TurnEvent step)
        {
            fightEvent = step;
            fightElapsed = 0;
            fightDuration = FightDuration(step);
            if (step.FeverSeconds > 0)
            {
                fightFeverBeforeEnd = step.FeverSeconds;
            }
            if (fightGate.TryGetValue(step, out int depth))
            {
                // 연쇄가 넘어가면 앞 연쇄에서 꺼낸 보조 무기를 거둔다. 판은 판 줄만 바꾼다.
                if (depth != fightFanDepth)
                {
                    System.Array.Clear(fightFan, 0, fightFan.Length);
                    fightFanDepth = depth;
                }
            }
            else
            {
                System.Array.Clear(fightFan, 0, fightFan.Length);
                SetFightBoard(step);
            }
            ChimeEvent(step);
            switch (step.Kind)
            {
                case Kind.Swap:
                    fightHits = 0;
                    fightDamage = 0;
                    fightNoticeUntil = 0;
                    break;
                case Kind.Shuffle:
                    if (fightManualShuffle)
                    {
                        TriggerFightJewelry(2, 3);
                    }
                    fightAutoShuffled |= !fightManualShuffle;
                    FightMessage(fightManualShuffle ? $"재배치  ·  {battle.Shuffles}회 남음" : "무료 재배치  ·  이동 소모 없음");
                    break;
                case Kind.Rune:
                    fightElement = step.Element;
                    string unit = step.Element == Element.Earth || step.Element == Element.Wind ? "%" : "";
                    FightMessage($"{VElements[(int)step.Element]}  ·  {step.Text}  {step.Value}{unit}");
                    break;
                case Kind.Basic:
                case Kind.Skill:
                    StartFightAttack(step);
                    break;
                case Kind.Hit:
                    fightHits = step.Hits;
                    fightDamage = step.TotalDamage;
                    fightImpact = step;
                    fightImpactTime = fightPoseClock;
                    ContinueFightVolley(step);
                    break;
                case Kind.Counter:
                case Kind.Thorns:
                case Kind.Fixed:
                case Kind.Blast:
                case Kind.Damage:
                case Kind.Absorb:
                    fightHurtTime = fightPoseClock;
                    FightMessage($"{step.Text}  {step.Value}");
                    // 방어도로 전부 막으면 값이 0이고, 흡수 이벤트는 HP가 줄지 않는다.
                    if (step.Kind != Kind.Absorb && step.Value > 0)
                    {
                        haptics.Buzz(vClock);
                    }
                    break;
                case Kind.EnemyAction:
                    fightEnemyTurn = true;
                    FightMessage(step.Text);
                    break;
                case Kind.EnemyEnd:
                    fightEnemyTurn = false;
                    TriggerFightJewelry(2, 4);
                    break;
                case Kind.FeverStart:
                    FightMessage("각성  ·  해로운 효과 해제 및 면역");
                    break;
                case Kind.FeverEnd:
                    TriggerFightJewelry(1, 4);
                    string summary = $"FEVER 종료  ·  남은 이동 {step.Moves}회";
                    if (step.Value > 0)
                    {
                        summary = $"FEVER 잔여 {fightFeverBeforeEnd:0.0}초  ·  {step.Value} / 150 반환";
                    }
                    FightMessage(summary, 1.9f);
                    break;
                case Kind.Release:
                    BeginFeverRelease(step);
                    break;
                case Kind.Wave:
                    FightMessage($"웨이브 {step.Wave} / {battle.Waves}  ·  이동 {step.Moves}회");
                    break;
                case Kind.Win:
                    TriggerFightJewelry(1, 3);
                    break;
                case Kind.Revive:
                    FightMessage("부활  ·  현재 행동 종료까지 보호", 2);
                    break;
                case Kind.Potion:
                case Kind.Phase:
                case Kind.Cancel:
                case Kind.Weaken:
                case Kind.Status:
                case Kind.FeverFull:
                    FightMessage(step.Text);
                    break;
                case Kind.Heal:
                    FightMessage($"{step.Text}  +{step.Value}");
                    break;
            }
        }

        // 승패 사건은 FinishBattle에서 한 번만 울린다. 공격 발사음은 발사 시점에 따로 낸다.
        private static Sfx? EventSound(TurnEvent step) => step.Kind switch
        {
            Kind.Swap => Sfx.Swap,
            Kind.Invalid => Sfx.Invalid,
            Kind.Match => step.Value > 0 ? Sfx.Chain : Sfx.Match,
            Kind.Shuffle => Sfx.Shuffle,
            Kind.Hit or Kind.Counter or Kind.Thorns or Kind.Fixed or Kind.Blast or Kind.Damage or Kind.Absorb or
                Kind.Release => Sfx.Hit,
            Kind.FeverStart => Sfx.FeverStart,
            Kind.FeverEnd => Sfx.FeverEnd,
            Kind.FeverFull => Sfx.FeverFull,
            Kind.Phase => Sfx.Phase,
            Kind.Wave => Sfx.Wave,
            Kind.Cancel => Sfx.Cancel,
            Kind.Revive => Sfx.Revive,
            Kind.Potion => Sfx.Potion,
            Kind.Heal => Sfx.Heal,
            _ => null
        };

        private void ChimeEvent(TurnEvent step)
        {
            Sfx? sound = EventSound(step);
            if (sound.HasValue)
            {
                Chime(sound.Value);
            }
        }

        private void StartFightAttack(TurnEvent step)
        {
            bool cascading = fightGate.TryGetValue(step, out int depth);
            foreach (TurnEvent next in fightSequence)
            {
                if (!cascading || !fightGate.TryGetValue(next, out int other) || other != depth)
                {
                    break;
                }
                if ((next.Kind == Kind.Basic || next.Kind == Kind.Skill) && next.Slot > 0)
                {
                    fightFan[next.Slot] = true;
                }
            }
            if (step.Slot >= 0)
            {
                fightFan[step.Slot] = true;
                fightElement = battle.Weapons[step.Slot].Element;
                fightAttack = step;
                fightActionTime = fightPoseClock;
            }
            if (step.Kind == Kind.Skill)
            {
                FightMessage($"{step.Slot + 1}번  ·  {step.Text}");
            }
            if (step.Enemy < 0)
            {
                StartFightShield(step);
            }
            else if (step.Slot >= 0)
            {
                StartFightVolley(step);
            }
        }

        private float FightDuration(TurnEvent step)
        {
            // FEVER 중에는 시간이 멈춘 틈에 판을 읽지 못하게 판 연출을 짧게 한다. 배속과는 무관하다.
            bool burst = step.FeverSeconds > 0;
            switch (step.Kind)
            {
                case Kind.Swap:
                    return burst ? 0.06f : 0.14f;
                case Kind.Invalid:
                    return 0.22f;
                case Kind.Match:
                    return burst ? 0.07f : 0.22f;
                case Kind.Fall:
                    return burst ? 0.09f : 0.26f;
                case Kind.Shuffle:
                    return burst ? 0.2f : 0.42f;
                case Kind.Release:
                    return ReleaseSeconds;
                case Kind.Basic:
                case Kind.Skill:
                    if (step.Enemy < 0)
                    {
                        return 0.26f;
                    }
                    if (step.Slot == 0 && fightAction != null && fightAction.events.Length > 0)
                    {
                        return (fightAction.events[0] + fightAction.hitDelay) / (float)fightAction.fps;
                    }
                    return AttackMotion.AssistHit;
                case Kind.Hit:
                    return AttackMotion.BurstSeconds;
                case Kind.Death:
                    return 0.19f;
                case Kind.FeverStart:
                    return 0.7f;
                case Kind.FeverEnd:
                case Kind.Wave:
                case Kind.Revive:
                    return 0.8f;
                case Kind.Intent:
                    return 0.09f;
                case Kind.Cancel:
                case Kind.Weaken:
                    return burst ? 0.1f : 0.43f;
                case Kind.EnemyAction:
                case Kind.Phase:
                    return 0.43f;
                case Kind.Win:
                case Kind.Lose:
                    return 0.55f;
                default:
                    return 0.26f;
            }
        }

        private void FightMessage(string message, float seconds = 1.25f)
        {
            fightNotice = message;
            fightNoticeUntil = fightClock + seconds;
        }
    }
}
