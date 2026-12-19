using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private readonly Queue<TurnEvent> fightSequence = new();
        private readonly bool[] fightFan = new bool[6];
        private TurnEvent fightEvent;
        private TurnEvent fightImpact;
        private TurnEvent fightAttack;
        private float fightElapsed;
        private float fightDuration;
        private float fightImpactTime;
        private float fightActionTime;
        private float fightHurtTime;
        private float fightPoseClock;
        private float fightLaunchTime;
        private float fightFeverBeforeEnd;
        private int fightHits;
        private int fightDamage;
        private int fightChain;
        private bool fightEnemyTurn;
        private bool fightManualShuffle;
        private string fightNotice;
        private float fightNoticeUntil;
        private Element fightElement;
        private bool FightAnimating => fightEvent != null;
        private TurnEnemy[] FightEnemies => fightEvent?.Enemies ?? battle.Enemies;
        private bool[] FightSeals => fightEvent?.Sealed ?? battle.Sealed;
        private float FightSeconds => fightEvent?.FeverSeconds ?? battle.FeverSeconds;
        private bool FightBurst => FightSeconds > 0;
        private float FightFraction => FightAnimating ? Mathf.Clamp01(fightElapsed / fightDuration) : 0;
        private float ImpactAge => fightPoseClock - fightImpactTime;
        private float AttackAge => fightPoseClock - fightActionTime;

        private void ResetFightMotion()
        {
            fightSequence.Clear();
            fightEvent = null;
            fightImpact = null;
            fightAttack = null;
            fightTiles = battle.Board;
            fightRemoved = null;
            fightNotice = "";
            fightNoticeUntil = 0;
            fightHurtTime = -100;
            fightActionTime = -100;
            fightImpactTime = -100;
            fightPoseClock = 0;
            fightLaunchTime = float.PositiveInfinity;
            fightFeverBeforeEnd = 0;
            fightHits = 0;
            fightDamage = 0;
            fightEnemyTurn = false;
            fightChain = 0;
            System.Array.Clear(fightFan, 0, fightFan.Length);
            TriggerFightJewelry(2, 4);
        }

        private void ShowInvalidSwap()
        {
            if (battle.TutorialStep == 0)
            {
                FightMessage("먼저 공격할 적을 누르세요.");
                return;
            }
            if (battle.Events.Count > 0 && battle.Events[0].Kind == Kind.Invalid)
            {
                BeginFightEvent(battle.Events[0]);
            }
            FightMessage("교환 불가  ·  이동과 탄약 유지");
        }

        // 확정된 결과만 복사해 재생한다. 타격·재생 종료·재접속 때 모델 입력을 다시 호출하지 않는다.
        private void PlayFightEvents()
        {
            fightManualShuffle = battle.Events.Count > 0 && battle.Events[0].Kind == Kind.Shuffle;
            if (battle.Events.Count > 0 && battle.Events[0].Kind == Kind.FeverEnd)
            {
                fightFeverBeforeEnd = 0;
            }
            fightChain = 0;
            foreach (TurnEvent step in battle.Events)
            {
                fightSequence.Enqueue(step);
            }
            if (fightSequence.Count > 0)
            {
                BeginFightEvent(fightSequence.Dequeue());
            }
        }

        private void AdvanceFightMotion(float dt)
        {
            while (FightAnimating && dt > 0)
            {
                float rate = FightBurst || fightEvent.Kind == Kind.FeverEnd ? 1 : speed;
                float delta = Mathf.Min(dt * rate, fightDuration - fightElapsed);
                if (fightEnemyTurn)
                {
                    fightEnemySeconds += delta / rate;
                }
                else if (fightEvent.Kind == Kind.Basic || fightEvent.Kind == Kind.Skill ||
                    (fightEvent.Kind == Kind.Hit && fightEvent.Slot >= 0))
                {
                    fightWeaponSeconds += delta / rate;
                }
                fightElapsed += delta;
                fightPoseClock += delta;
                if (fightPoseClock >= fightLaunchTime)
                {
                    Chime(1);
                    fightLaunchTime = float.PositiveInfinity;
                }
                dt -= delta / rate;
                if (fightElapsed < fightDuration)
                {
                    return;
                }
                if (fightEvent.Kind == Kind.Fall)
                {
                    System.Array.Clear(fightFan, 0, fightFan.Length);
                }
                if (fightSequence.Count == 0)
                {
                    fightEvent = null;
                    fightEnemyTurn = false;
                    fightTiles = battle.Board;
                    fightRemoved = null;
                    fightIdle = 0;
                    if (battle.Finished)
                    {
                        ReportFightTime();
                    }
                    return;
                }
                BeginFightEvent(fightSequence.Dequeue());
            }
        }

        private void BeginFightEvent(TurnEvent step)
        {
            fightEvent = step;
            fightElapsed = 0;
            fightDuration = FightDuration(step);
            if (step.FeverSeconds > 0)
            {
                fightFeverBeforeEnd = step.FeverSeconds;
            }
            SetFightBoard(step);
            switch (step.Kind)
            {
                case Kind.Swap:
                    fightHits = 0;
                    fightDamage = 0;
                    fightNoticeUntil = 0;
                    Chime(0);
                    break;
                case Kind.Match:
                    fightChain = step.Value;
                    if (fightChain > 0)
                    {
                        FightMessage($"자연 연쇄  {fightChain}  ·  {step.Cells.Length}개");
                    }
                    break;
                case Kind.Shuffle:
                    if (fightManualShuffle)
                    {
                        TriggerFightJewelry(2, 3);
                    }
                    FightMessage(fightManualShuffle ? $"재배치  ·  {battle.Shuffles}회 남음" : "무료 재배치  ·  이동 소모 없음");
                    break;
                case Kind.Rune:
                    fightElement = step.Element;
                    string unit = step.Element == Element.Earth || step.Element == Element.Wind ? "%" : "";
                    FightMessage($"{FightElementNames[(int)step.Element]}  ·  {step.Text}  {step.Value}{unit}");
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
                    Chime(2);
                    break;
                case Kind.Counter:
                case Kind.Thorns:
                case Kind.Fixed:
                case Kind.Blast:
                case Kind.Damage:
                case Kind.Absorb:
                    fightHurtTime = fightPoseClock;
                    FightMessage($"{step.Text}  {step.Value}");
                    Chime(2);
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
                    Chime(4);
                    break;
                case Kind.FeverEnd:
                    TriggerFightJewelry(1, 4);
                    string summary = $"FEVER 종료  ·  남은 이동 {step.Moves}회";
                    if (step.Value > 0)
                    {
                        summary = $"FEVER 잔여 {fightFeverBeforeEnd:0.0}초  ·  {step.Value} / 150 반환";
                    }
                    FightMessage(summary, 1.9f);
                    Chime(5);
                    break;
                case Kind.Wave:
                    FightMessage($"웨이브 {step.Wave} / {battle.Waves}  ·  이동 {step.Moves}회");
                    break;
                case Kind.Win:
                    TriggerFightJewelry(1, 3);
                    break;
                case Kind.Revive:
                    FightMessage("부활  ·  현재 행동 종료까지 보호", 2);
                    Chime(4);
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

        private void StartFightAttack(TurnEvent step)
        {
            foreach (TurnEvent next in fightSequence)
            {
                if (next.Kind == Kind.Fall)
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
            float lead = step.Slot == 0 && fightAction != null ? fightAction.hitDelay / (float)fightAction.fps : 0.1f;
            fightLaunchTime = fightPoseClock + Mathf.Max(0, fightDuration - lead);
        }

        private float FightDuration(TurnEvent step)
        {
            float puzzle = step.FeverSeconds > 0 ? 0.52f : 1;
            switch (step.Kind)
            {
                case Kind.Swap:
                    return 0.14f;
                case Kind.Invalid:
                    return 0.22f;
                case Kind.Match:
                    return 0.22f * puzzle;
                case Kind.Fall:
                    return 0.26f * puzzle;
                case Kind.Shuffle:
                    return 0.42f;
                case Kind.Basic:
                case Kind.Skill:
                    if (step.Slot == 0 && fightAction != null && fightAction.events.Length > 0)
                    {
                        return (fightAction.events[0] + fightAction.hitDelay) / (float)fightAction.fps;
                    }
                    return 0.14f;
                case Kind.Hit:
                    return 0.16f;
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
                case Kind.EnemyAction:
                case Kind.Cancel:
                case Kind.Weaken:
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
