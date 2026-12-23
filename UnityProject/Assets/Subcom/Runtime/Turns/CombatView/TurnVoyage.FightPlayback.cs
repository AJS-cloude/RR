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
        // 매치 뒤의 낙하와 연쇄는 별도 줄에서 재생한다. 나머지 사건은 모델이 만든 순서를 그대로 따른다.
        private readonly Queue<TurnEvent> fightBoardQueue = new();
        // 연쇄 구간의 공격 사건과 그 사건이 속한 연쇄 깊이. 해당 매치가 보이기 전에는 재생하지 않는다.
        private readonly Dictionary<TurnEvent, int> fightGate = new();
        private TurnEvent fightBoardEvent;
        private TurnEvent fightTail;
        private bool[] fightBoardSeals;
        private float fightBoardElapsed;
        private float fightBoardDuration;
        private int fightBoardMatches;
        private int fightLead;
        private int fightFanDepth;
        private bool FightAnimating => fightEvent != null;
        private bool FightBoardRunning => fightBoardEvent != null || fightBoardQueue.Count > 0;
        private float FightBoardFraction =>
            fightBoardEvent != null ? Mathf.Clamp01(fightBoardElapsed / fightBoardDuration) : 0;
        private TurnEnemy[] FightEnemies => fightEvent?.Enemies ?? battle.Enemies;
        private bool[] FightSeals => fightBoardSeals ?? fightEvent?.Sealed ?? battle.Sealed;
        private float FightSeconds => fightEvent?.FeverSeconds ?? battle.FeverSeconds;
        private bool FightBurst => FightSeconds > 0;
        private float FightFraction => FightAnimating ? Mathf.Clamp01(fightElapsed / fightDuration) : 0;
        private float ImpactAge => fightPoseClock - fightImpactTime;
        private float AttackAge => fightPoseClock - fightActionTime;

        private void ResetFightMotion()
        {
            fightSequence.Clear();
            ClearFightBoardTrack();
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
                Chime(Sfx.Invalid);
                FightMessage(StoryBook.Line("fight.needTarget"));
                return;
            }
            if (battle.Events.Count > 0 && battle.Events[0].Kind == Kind.Invalid)
            {
                BeginFightEvent(battle.Events[0]);
            }
            string text = "교환 불가  ·  이동과 탄약 유지";
            if (battle.TutorialStep == 1 || battle.TutorialStep == 2)
            {
                text = StoryBook.Line("fight.hintOnly");
            }
            else if (battle.TutorialStep == 3)
            {
                text = StoryBook.Line("fight.noMatch");
            }
            FightMessage(text);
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
            QueueFightEvents(battle.Events);
            if (fightSequence.Count > 0)
            {
                BeginFightEvent(fightSequence.Dequeue());
            }
        }

        // 첫 매치부터 마지막 낙하까지를 판 줄(매치·낙하)과 공격 줄(그 밖의 사건)로 나눈다.
        private void QueueFightEvents(List<TurnEvent> events)
        {
            fightSequence.Clear();
            ClearFightBoardTrack();
            int first = events.FindIndex(step => step.Kind == Kind.Match);
            int last = events.FindLastIndex(step => step.Kind == Kind.Fall);
            bool split = first > 0 && last > first;
            fightLead = split ? first : 0;
            int depth = -1;
            for (int i = 0; i < events.Count; i++)
            {
                TurnEvent step = events[i];
                if (!split || i < first || i > last)
                {
                    fightSequence.Enqueue(step);
                    if (split && i == last + 1)
                    {
                        fightTail = step;
                    }
                    continue;
                }
                if (step.Kind == Kind.Match)
                {
                    depth++;
                    fightBoardQueue.Enqueue(step);
                }
                else if (step.Kind == Kind.Fall)
                {
                    fightBoardQueue.Enqueue(step);
                }
                else
                {
                    fightGate.Add(step, depth);
                    fightSequence.Enqueue(step);
                }
            }
        }

        private void ClearFightBoardTrack()
        {
            fightBoardQueue.Clear();
            fightGate.Clear();
            fightBoardEvent = null;
            fightTail = null;
            fightBoardSeals = null;
            fightBoardMatches = 0;
            fightLead = 0;
            fightFanDepth = 0;
        }

        private void AdvanceFightMotion(float dt)
        {
            while (FightAnimating && dt > 0)
            {
                float rate = FightBurst || fightEvent.Kind == Kind.FeverEnd ? 1 : speed;
                // 공격 줄은 낙하나 다음 매치를 기다리는 동안 끝난 사건의 모습으로 멈춰 있다.
                bool acting = fightElapsed < fightDuration;
                float left = acting ? fightDuration - fightElapsed : float.PositiveInfinity;
                if (fightBoardEvent != null)
                {
                    left = Mathf.Min(left, fightBoardDuration - fightBoardElapsed);
                }
                float delta = Mathf.Min(dt * rate, left);
                if (acting)
                {
                    if (fightEnemyTurn)
                    {
                        fightEnemySeconds += delta / rate;
                    }
                    else if (fightEvent.Kind == Kind.Basic || fightEvent.Kind == Kind.Skill ||
                        (fightEvent.Kind == Kind.Hit && fightEvent.Slot >= 0))
                    {
                        fightWeaponSeconds += delta / rate;
                    }
                    // 남은 시간을 그대로 더해 부동소수 오차로 끝나지 않는 일이 없게 한다.
                    fightElapsed = delta >= fightDuration - fightElapsed ? fightDuration : fightElapsed + delta;
                }
                if (fightBoardEvent != null)
                {
                    fightBoardElapsed = delta >= fightBoardDuration - fightBoardElapsed ?
                        fightBoardDuration : fightBoardElapsed + delta;
                }
                fightPoseClock += delta;
                if (fightPoseClock >= fightLaunchTime)
                {
                    Chime(Sfx.Shot);
                    fightLaunchTime = float.PositiveInfinity;
                }
                dt -= delta / rate;
                StepFightTracks();
            }
        }

        private void StepFightTracks()
        {
            if (fightBoardEvent != null && fightBoardElapsed >= fightBoardDuration)
            {
                BeginFightBoardEvent();
            }
            if (fightElapsed < fightDuration)
            {
                return;
            }
            // 교환 연출이 끝나면 판 줄이 시작된다. 첫 공격은 같은 순간에 함께 시작한다.
            if (fightLead > 0 && --fightLead == 0)
            {
                BeginFightBoardEvent();
            }
            if (fightSequence.Count == 0)
            {
                if (!FightBoardRunning)
                {
                    FinishFightMotion();
                }
                return;
            }
            TurnEvent next = fightSequence.Peek();
            bool early = fightGate.TryGetValue(next, out int depth) && fightBoardMatches <= depth;
            if (early || (next == fightTail && FightBoardRunning))
            {
                return;
            }
            if (next == fightTail)
            {
                fightBoardSeals = null;
            }
            BeginFightEvent(fightSequence.Dequeue());
        }

        private void BeginFightBoardEvent()
        {
            if (fightBoardQueue.Count == 0)
            {
                fightBoardEvent = null;
                return;
            }
            TurnEvent step = fightBoardQueue.Dequeue();
            fightBoardEvent = step;
            fightBoardElapsed = 0;
            fightBoardDuration = FightDuration(step);
            fightBoardSeals = step.Sealed;
            SetFightBoard(step);
            ChimeEvent(step);
            if (step.Kind != Kind.Match)
            {
                return;
            }
            fightBoardMatches++;
            fightChain = step.Value;
            // 스킬이 직접 없애는 칸까지 매치와 함께 사라지게 낙하 사건의 제거 목록을 쓴다.
            if (fightBoardQueue.Count > 0 && fightBoardQueue.Peek().Kind == Kind.Fall)
            {
                fightRemoved = fightBoardQueue.Peek().Cells;
            }
            if (fightChain > 0)
            {
                FightMessage($"자연 연쇄  {fightChain}  ·  {step.Cells.Length}개");
            }
        }

        private void FinishFightMotion()
        {
            fightEvent = null;
            ClearFightBoardTrack();
            System.Array.Clear(fightFan, 0, fightFan.Length);
            fightEnemyTurn = false;
            fightTiles = battle.Board;
            fightRemoved = null;
            fightIdle = 0;
            if (battle.Finished)
            {
                ReportFightTime();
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
                        Buzz();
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
            Kind.Hit or Kind.Counter or Kind.Thorns or Kind.Fixed or Kind.Blast or Kind.Damage or Kind.Absorb => Sfx.Hit,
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
