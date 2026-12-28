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
        // 이 전투를 연 뒤 자동 재배치를 보았는지. 안내용이라 저장하지 않는다.
        private bool fightAutoShuffled;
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
            ResetFightVolley();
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
            QueueFightEvents(MergeFeverRelease(battle.Events));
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
                float rate = FightBurst || fightEvent.Kind == Kind.FeverEnd || fightEvent.Kind == Kind.Release ? 1 : speed;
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
            if (battle.Finished && !battle.Training)
            {
                ReportFightTime();
            }
        }
    }
}
