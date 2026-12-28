using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 배속은 재생에만 쓰여야 한다. 아래는 배속이 전투 결과나 FEVER 조작 시간에 새지 않는지 확인한다.
        // Update를 끄고 TickFight에 정한 시간만 넣는다. TickFight는 실제 입력도 읽으므로 실행 중에는 창을 누르지 않는다.
        private const float SpeedFrame = 1f / 60f;
        private const int SpeedHugeHp = 100000;

        private int SpeedValue => (int)Read("speed");
        private float SpeedElapsed => (float)Read("fightElapsed");

        // 같은 시드의 일반 전투를 정한 배속으로 시작한다. 배속을 먼저 써야 전투의 시작 배속이 된다.
        private void SpeedFight(int speed)
        {
            Write("speed", speed);
            EnterFight();
            runner.enabled = false;
            Battle.MaxHp = SpeedHugeHp;
            Battle.Hp = SpeedHugeHp;
            Assert.That(Battle.IsValid(), Is.True);
        }

        private void SpeedSturdyEnemies()
        {
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.MaxHp = SpeedHugeHp;
                enemy.Hp = SpeedHugeHp;
            }
            Assert.That(Battle.IsValid(), Is.True);
        }

        private void SpeedTick(float dt)
        {
            Write("paused", false);
            Send("TickFight", dt);
        }

        // 재생을 끝까지 돌리고 걸린 프레임 수를 돌려준다. 끝난 전투는 Update 대신 여기서 정산한다.
        private int SpeedPlay()
        {
            int frames = 0;
            while (Animating)
            {
                SpeedTick(SpeedFrame);
                Assert.That(++frames, Is.LessThan(10000), "전투 재생이 끝나지 않음");
            }
            if (Battle != null && Battle.Finished)
            {
                Invoke("FinishBattle");
            }
            return frames;
        }

        private static TurnBattle SpeedCopy(TurnBattle source) =>
            JsonUtility.FromJson<TurnBattle>(JsonUtility.ToJson(source));

        // FEVER 확인창이 뜨면 교환이 무시되므로 턴을 넘긴다.
        private void SpeedAdvance()
        {
            string before = JsonUtility.ToJson(Battle);
            if (Battle.FeverPrompt)
            {
                Call("FightEndTurn");
            }
            else
            {
                Call("FightSwap", Battle.HintA, Battle.HintB);
            }
            Assert.That(JsonUtility.ToJson(Battle), Is.Not.EqualTo(before), "입력이 처리되지 않음");
        }

        private int SpeedRecord(List<string> states)
        {
            string committed = JsonUtility.ToJson(Battle);
            states.Add(committed);
            int frames = SpeedPlay();
            Assert.That(Battle, Is.Not.Null, "입력열 중에 전투가 끝남");
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(committed), "재생은 모델을 바꾸지 않는다");
            return frames;
        }

        private void SpeedInvalidPair(out int first, out int second)
        {
            int size = Battle.Size;
            for (int i = 0; i < size * size; i++)
            {
                foreach (int j in new[] { i % size < size - 1 ? i + 1 : -1, i + size < size * size ? i + size : -1 })
                {
                    if (j < 0 || Battle.Sealed[i] || Battle.Sealed[j] || SpeedCopy(Battle).Swap(i, j))
                    {
                        continue;
                    }
                    first = i;
                    second = j;
                    return;
                }
            }
            first = -1;
            second = -1;
            Assert.Fail("무효 교환 쌍이 없음");
        }

        // 적 하나만 HP 1로 남기고, 다음 힌트 교환이 승리가 되는 직전까지 진행한다.
        private void SpeedReadyLastSwap()
        {
            int last = Array.FindIndex(Battle.Enemies, e => e.Alive);
            for (int i = 0; i < Battle.Enemies.Length; i++)
            {
                Battle.Enemies[i].Hp = i == last ? 1 : 0;
            }
            Battle.Target = -1;
            Assert.That(Battle.IsValid(), Is.True);
            for (int attempt = 0; attempt < 40; attempt++)
            {
                TurnBattle trial = SpeedCopy(Battle);
                if (!trial.FeverPrompt && trial.Swap(trial.HintA, trial.HintB) && trial.Won)
                {
                    return;
                }
                SpeedAdvance();
                SpeedPlay();
                Assert.That(Battle, Is.Not.Null, "준비 중에 전투가 끝남");
            }
            Assert.Fail("승리하는 교환을 찾지 못함");
        }

        private static void SpeedExpectLog(string rate, int restored) =>
            LogAssert.Expect(LogType.Log, new Regex($@"^\[TurnFight\] .* speed={rate} .*restored={restored}$"));

        private Vector2 SpeedRateButton(int value)
        {
            MethodInfo rect = typeof(TurnVoyage).GetMethod("FightRateRect", Hidden);
            return ((Rect)rect.Invoke(runner, new object[] { value })).center;
        }

        private int SpeedCountEvents(TurnEventKind kind) => Battle.Events.FindAll(e => e.Kind == kind).Count;

        [UnityTest]
        public IEnumerator SpeedKeepsFightResult()
        {
            List<string> expected = null;
            int previousFrames = int.MaxValue;
            FieldInfo focus = typeof(TurnBattle).GetField("focus", Hidden);
            for (int speed = 1; speed <= 3; speed++)
            {
                SpeedFight(speed);
                SpeedSturdyEnemies();
                Battle.Potions[0] = 3;
                Assert.That(Battle.IsValid(), Is.True);
                var states = new List<string> { JsonUtility.ToJson(Battle) };
                int frames = 0;

                // 지정은 풀 수 없으므로 지정 없는 교환을 먼저 한다. 표적을 뽑는 교환이 나올 때까지 진행한다.
                bool picked = false;
                for (int attempt = 0; attempt < 12 && !picked; attempt++)
                {
                    Assert.That(Battle.Target, Is.EqualTo(-1));
                    bool swapping = !Battle.FeverPrompt;
                    SpeedAdvance();
                    picked = swapping && (int)focus.GetValue(Battle) >= 0;
                    frames += SpeedRecord(states);
                }
                Assert.That(picked, Is.True, "지정 없는 표적 선택을 지나지 않음");

                int target = Array.FindIndex(Battle.Enemies, e => e.Alive);
                Call("FightSelect", target);
                Assert.That(Battle.Target, Is.EqualTo(target));
                frames += SpeedRecord(states);

                if (Battle.FeverPrompt)
                {
                    SpeedAdvance();
                    frames += SpeedRecord(states);
                }
                SpeedInvalidPair(out int first, out int second);
                int moves = Battle.Moves;
                int random = Battle.RandomState;
                int sequence = Battle.Sequence;
                Call("FightSwap", first, second);
                Assert.That(Animating, Is.True, "무효 교환 연출");
                Assert.That(Battle.Moves, Is.EqualTo(moves));
                Assert.That(Battle.RandomState, Is.EqualTo(random));
                Assert.That(Battle.Sequence, Is.EqualTo(sequence));
                frames += SpeedRecord(states);

                SpeedAdvance();
                frames += SpeedRecord(states);

                if (Battle.FeverPrompt)
                {
                    SpeedAdvance();
                    frames += SpeedRecord(states);
                }
                string beforePotion = JsonUtility.ToJson(Battle);
                Call("FightUsePotion", 0);
                Assert.That(JsonUtility.ToJson(Battle), Is.Not.EqualTo(beforePotion), "공격 포션 사용");
                frames += SpeedRecord(states);

                int enemyTurns = Battle.EnemyTurns;
                for (int attempt = 0; attempt < 8 && Battle.EnemyTurns == enemyTurns; attempt++)
                {
                    SpeedAdvance();
                    frames += SpeedRecord(states);
                }
                Assert.That(Battle.EnemyTurns, Is.GreaterThan(enemyTurns), "이동 소진 적 턴");

                enemyTurns = Battle.EnemyTurns;
                Call("FightEndTurn");
                Assert.That(Battle.EnemyTurns, Is.GreaterThan(enemyTurns), "턴 종료");
                frames += SpeedRecord(states);

                if (expected == null)
                {
                    expected = states;
                }
                else
                {
                    Assert.That(states, Is.EqualTo(expected), $"×{speed} 전투 상태");
                }
                Assert.That(frames, Is.LessThan(previousFrames), $"×{speed} 배속이 재생에 적용되지 않음");
                previousFrames = frames;
            }

            string result = null;
            for (int speed = 1; speed <= 3; speed++)
            {
                SpeedFight(speed);
                SpeedReadyLastSwap();
                Call("FightSwap", Battle.HintA, Battle.HintB);
                Assert.That(Battle.Won, Is.True);
                SpeedPlay();
                Assert.That(Battle, Is.Null);
                if (result == null)
                {
                    result = JsonUtility.ToJson(Run);
                }
                else
                {
                    Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(result), $"×{speed} 전투 뒤 항해");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpeedKeepsWaveChange()
        {
            List<string> expected = null;
            for (int speed = 1; speed <= 3; speed++)
            {
                SpeedFight(speed);
                TurnBattle special = TurnBattle.Create(1219, 0, 5, TurnFight.Special, Battle.Hp, Battle.MaxHp,
                    Battle.Weapons, Battle.Potions, 0);
                foreach (TurnEnemy enemy in special.Enemies)
                {
                    enemy.Hp = 1;
                }
                Assert.That(special.IsValid(), Is.True);
                Write("battle", special);
                Invoke("ResetFightView");
                var states = new List<string> { JsonUtility.ToJson(Battle) };
                for (int attempt = 0; attempt < 40 && Battle.Wave == 1; attempt++)
                {
                    SpeedAdvance();
                    SpeedRecord(states);
                }
                Assert.That(Battle.Wave, Is.EqualTo(2), "웨이브 전환");

                if (expected == null)
                {
                    expected = states;
                }
                else
                {
                    Assert.That(states, Is.EqualTo(expected), $"×{speed} 웨이브 전투 상태");
                }
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpeedLeavesFeverTime([Values(0, 3)] int extra, [Values(false, true)] bool movesSpent)
        {
            List<string> expected = null;
            for (int speed = 1; speed <= 3; speed++)
            {
                SpeedFight(speed);
                SpeedSturdyEnemies();
                Battle.Bonuses.FeverExtra = extra;
                Battle.Fever = 150;
                if (movesSpent)
                {
                    Battle.Moves = 0;
                    Battle.FeverPrompt = true;
                }
                Assert.That(Battle.IsValid(), Is.True);

                Call("FightStartFever");
                float length = 5 + extra;
                Assert.That(Animating, Is.True);
                Assert.That(Battle.FeverSeconds, Is.EqualTo(length));
                var states = new List<string> { "시작 재생 " + SpeedPlay() };
                Assert.That(Battle.FeverSeconds, Is.EqualTo(length), "재생 중에는 줄지 않는다");

                Call("FightSwap", Battle.HintA, Battle.HintB);
                Assert.That(Animating, Is.True);
                states.Add(JsonUtility.ToJson(Battle));
                states.Add("교환 재생 " + SpeedPlay());
                Assert.That(Battle.FeverSeconds, Is.EqualTo(length), "재생 중에는 줄지 않는다");

                int ticks = 0;
                while (Battle.InFever)
                {
                    Assert.That(Animating, Is.False);
                    SpeedTick(.125f);
                    Assert.That(++ticks, Is.LessThanOrEqualTo(200));
                }
                Assert.That(ticks, Is.EqualTo((5 + extra) * 8), $"×{speed} FEVER 조작 시간");
                Assert.That(SpeedCountEvents(TurnEventKind.FeverEnd), Is.EqualTo(1));
                Assert.That(SpeedCountEvents(TurnEventKind.EnemyEnd), Is.EqualTo(movesSpent ? 1 : 0));
                string expired = JsonUtility.ToJson(Battle);
                states.Add(expired);
                SpeedPlay();
                SpeedTick(.125f);
                Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(expired), "만료는 한 번만 처리한다");

                if (expected == null)
                {
                    expected = states;
                }
                else
                {
                    Assert.That(states, Is.EqualTo(expected), $"×{speed} FEVER 상태");
                }

                // 남은 시간보다 긴 프레임도 0에서 한 번만 끝난다.
                SpeedFight(speed);
                SpeedSturdyEnemies();
                Battle.Fever = 150;
                Call("FightStartFever");
                SpeedPlay();
                Battle.FeverSeconds = .05f;
                SpeedTick(30f);
                Assert.That(Battle.FeverSeconds, Is.EqualTo(0f));
                Assert.That(SpeedCountEvents(TurnEventKind.FeverEnd), Is.EqualTo(1));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FeverHoldsAttacksUntilTheEnd()
        {
            SpeedFight(2);
            SpeedSturdyEnemies();
            Battle.Fever = 150;
            Call("FightStartFever");
            SpeedPlay();
            int[] hp = Array.ConvertAll(Battle.Enemies, e => e.Hp);

            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(SpeedCountEvents(TurnEventKind.Basic) + SpeedCountEvents(TurnEventKind.Hit), Is.Zero);
            SpeedPlay();
            yield return null;
            Assert.That(Battle.HeldAttacks, Is.EqualTo(1));
            Assert.That(Array.ConvertAll(Battle.Enemies, e => e.Hp), Is.EqualTo(hp));
            Assert.That(JsonUtility.FromJson<TurnBattle>(JsonUtility.ToJson(Battle)).Pending.Count,
                Is.EqualTo(Battle.Pending.Count), "저장에 남는다");

            SpeedTick(30f);
            Assert.That(Battle.Pending, Is.Empty);
            Assert.That(SpeedCountEvents(TurnEventKind.Release), Is.EqualTo(1));
            Assert.That(SpeedCountEvents(TurnEventKind.Hit), Is.GreaterThan(0));
            // FEVER 종료와 일제 공격만 재생하고 타격은 따로 재생하지 않는다.
            float seconds = 0;
            while (Animating && seconds < 10)
            {
                Send("AdvanceFightMotion", .1f);
                seconds += .1f;
                yield return null;
            }
            Assert.That(seconds, Is.LessThan(2.5f), "일제 공격 연출 길이");
        }

        [UnityTest]
        public IEnumerator SpeedButtonKeepsModel()
        {
            SpeedFight(1);
            SpeedSturdyEnemies();
            Battle.Fever = 150;
            Call("FightStartFever");
            Assert.That(Animating, Is.True);
            Write("paused", false);
            string model = JsonUtility.ToJson(Battle);
            Vector2 button = StaticRect("FightSpeedHit").center;

            Tap(button);
            Assert.That(SpeedValue, Is.EqualTo(2), "재생 중 배속 버튼");
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));

            SpeedPlay();
            Assert.That(Battle.InFever, Is.True);
            Tap(button);
            Assert.That(SpeedValue, Is.EqualTo(3), "FEVER 조작 중 배속 버튼");
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
            Tap(button);
            Assert.That(SpeedValue, Is.EqualTo(1));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));

            Write("paused", true);
            foreach (int value in new[] { 2, 3, 1 })
            {
                Tap(SpeedRateButton(value));
                Assert.That(SpeedValue, Is.EqualTo(value), "일시정지 창 배속");
                Assert.That(Read("paused"), Is.True);
                Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpeedStopsOnLeave([Values(false, true)] bool focusLost)
        {
            string leave = focusLost ? "OnApplicationFocus" : "OnApplicationPause";
            object argument = !focusLost;
            SpeedFight(3);
            SpeedSturdyEnemies();
            Battle.Fever = 150;
            Call("FightStartFever");
            SpeedPlay();

            // 조작 중 이탈.
            Write("paused", false);
            Send(leave, argument);
            Assert.That(Read("paused"), Is.True);
            float seconds = Battle.FeverSeconds;
            Send("TickFight", 30f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(seconds));
            Tap(DialogButton(false).center);
            Assert.That(Read("paused"), Is.False);
            Send("TickFight", .1f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(seconds - .1f).Within(.0001f));

            // 재생 중 이탈. 사건이 바뀌면 경과가 0으로 돌아가므로 첫 사건 안에서 작은 시간만 넣는다.
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Animating, Is.True);
            SpeedTick(.01f);
            Send(leave, argument);
            Assert.That(Read("paused"), Is.True);
            object playing = Read("fightEvent");
            float elapsed = SpeedElapsed;
            seconds = Battle.FeverSeconds;
            Send("TickFight", 30f);
            Assert.That(Read("fightEvent"), Is.SameAs(playing));
            Assert.That(SpeedElapsed, Is.EqualTo(elapsed));
            Assert.That(Battle.FeverSeconds, Is.EqualTo(seconds));
            Tap(DialogButton(false).center);
            Assert.That(Read("paused"), Is.False);
            Send("TickFight", .01f);
            Assert.That(Read("fightEvent"), Is.SameAs(playing));
            Assert.That(SpeedElapsed, Is.GreaterThan(elapsed));
            Assert.That(Battle.FeverSeconds, Is.EqualTo(seconds));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpeedSurvivesReload()
        {
            SpeedFight(3);
            SpeedSturdyEnemies();
            Call("FightSwap", Battle.HintA, Battle.HintB);
            string committed = JsonUtility.ToJson(Battle);
            SpeedTick(.01f);
            Assert.That(Animating, Is.True);
            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(committed));
            Assert.That(SpeedValue, Is.EqualTo(3));

            SpeedFight(1);
            SpeedReadyLastSwap();
            SpeedExpectLog("1", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Won, Is.True);
            SpeedPlay();
            string watched = JsonUtility.ToJson(Run);

            yield return LoadScene();
            SpeedFight(3);
            SpeedReadyLastSwap();
            // 앞 결과가 저장에 남아 있으므로 확정 전 전투를 먼저 써야 승리 저장이 빠진 것을 잡는다.
            Invoke("SaveGame");
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Won, Is.True);
            SpeedTick(.01f);
            Assert.That(Animating, Is.True);
            yield return LoadScene();
            Assert.That(Battle, Is.Null);
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(watched), "끝까지 본 결과와 같다");
            yield return LoadScene();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(watched), "보상은 한 번만 받는다");
        }

        [UnityTest]
        public IEnumerator SpeedSavesFever()
        {
            EnterFight();
            Battle.MaxHp = SpeedHugeHp;
            Battle.Hp = SpeedHugeHp;
            // 씬을 연 직후의 긴 프레임은 측정에 넣지 않는다.
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Battle.Fever = 150;
            Call("FightStartFever");
            Assert.That(Battle.InFever, Is.True);

            bool paused = false;
            float longest = 0;
            float limit = Time.realtimeSinceStartup + 20;
            while (Animating || Battle.FeverSeconds > Battle.FeverLength - 1)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "FEVER 시간이 흐르지 않음");
                yield return null;
                longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                if ((bool)Read("paused"))
                {
                    paused = true;
                    Write("paused", false);
                }
            }
            float memory = Battle.FeverSeconds;
            runner.enabled = false;
            yield return LoadScene();
            if (paused || longest > .25f)
            {
                Assert.Inconclusive($"측정 조건 불충족: 일시정지={paused}, 최대 프레임={longest:F3}");
            }
            Assert.That(Battle, Is.Not.Null);
            Assert.That(Battle.FeverSeconds - memory, Is.InRange(0f, .25f + longest + .001f));
        }

        [UnityTest]
        public IEnumerator SpeedTimeLog()
        {
            for (int speed = 1; speed <= 3; speed++)
            {
                SpeedFight(speed);
                SpeedTick(.1f);
                SpeedExpectLog(speed.ToString(), 0);
                Call("ReportFightTime");
            }

            SpeedFight(1);
            Tap(StaticRect("FightSpeedHit").center);
            Assert.That(SpeedValue, Is.EqualTo(2));
            SpeedTick(.1f);
            SpeedExpectLog("mixed", 0);
            Call("ReportFightTime");

            // 일시정지 안에서 바꿨다가 되돌리면 섞인 전투가 아니다.
            SpeedFight(1);
            Write("paused", true);
            Tap(SpeedRateButton(3));
            Assert.That(SpeedValue, Is.EqualTo(3));
            Send("TickFight", .1f);
            Tap(SpeedRateButton(1));
            Assert.That(SpeedValue, Is.EqualTo(1));
            Tap(DialogButton(false).center);
            Assert.That(Read("paused"), Is.False);
            SpeedTick(.1f);
            SpeedExpectLog("1", 0);
            Call("ReportFightTime");

            SpeedFight(1);
            Write("paused", true);
            Tap(SpeedRateButton(3));
            Send("TickFight", .1f);
            Tap(DialogButton(false).center);
            SpeedTick(.1f);
            SpeedExpectLog("mixed", 0);
            Call("ReportFightTime");

            SpeedFight(3);
            Invoke("SaveGame");
            yield return LoadScene();
            runner.enabled = false;
            Assert.That(Battle, Is.Not.Null);
            Assert.That(SpeedValue, Is.EqualTo(3));
            SpeedTick(.1f);
            SpeedExpectLog("3", 1);
            Call("ReportFightTime");
        }
    }
}
