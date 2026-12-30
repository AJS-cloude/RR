using System.Collections;
using System.Reflection;
using System;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래 상태 띠 검사도 설정과 단언 사이에 프레임을 넘기지 않는다. VLayout이 FightExtraHeight를 다시 쓴다.
        private static readonly float[] ExtraHeights = { 0f, 133f };
        private static readonly float[] MarginColumns = { -37.5f, -0.1f, 600f, 637.5f };

        private void SetExtraHeight(float value) =>
            typeof(TurnVoyage).GetProperty("FightExtraHeight", Hidden).SetValue(runner, value);

        // 판 위쪽 표시가 내려간 양. 긴 화면에서는 판이 커진 만큼 덜 내려간다.
        private float UpperShift => (float)Value("FightUpperShift");

        private string Popup => Read("fightPopup").ToString();

        private void ResetStripTap()
        {
            Write("paused", false);
            FieldInfo popup = typeof(TurnVoyage).GetField("fightPopup", Hidden);
            popup.SetValue(runner, Enum.Parse(popup.FieldType, "None"));
            Assert.That(typeof(TurnVoyage).GetProperty("FightReady", Hidden).GetValue(runner), Is.True);
        }

        private void TapStrip(float x, float y)
        {
            ResetStripTap();
            Send("HandleFightTap", new Vector2(x, y));
        }

        [UnityTest]
        public IEnumerator StatusStripIgnoresSideMargins()
        {
            yield return SailAndSettle();
            string model = JsonUtility.ToJson(Battle);
            string first = PlayerPrefs.GetString(testKey + "0");
            string second = PlayerPrefs.GetString(testKey + "1");
            foreach (float extra in ExtraHeights)
            {
                SetExtraHeight(extra);
                foreach (float x in MarginColumns)
                {
                    Write("fightChosen", 0);
                    TapStrip(x, 370 + UpperShift);
                    Assert.That(Popup, Is.EqualTo("None"), $"여백 x={x}, E={extra}");
                    Assert.That(Read("fightChosen"), Is.EqualTo(0), "고른 룬을 유지한다");
                }
            }
            for (int i = 0; i < 5; i++)
            {
                TapStrip(-37.5f, 370 + UpperShift);
                Assert.That(Popup, Is.EqualTo("None"), "여백 연속 탭");
            }
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
            Assert.That(PlayerPrefs.GetString(testKey + "0"), Is.EqualTo(first));
            Assert.That(PlayerPrefs.GetString(testKey + "1"), Is.EqualTo(second));

            TapStrip(124, 370 + UpperShift);
            Assert.That(Popup, Is.EqualTo("Status"), "띠 안은 한 번에 열린다");
            var close = (Rect)typeof(TurnVoyage).GetProperty("FightDialogClose", Hidden).GetValue(runner);
            Send("HandleFightTap", close.center);
            Assert.That(Popup, Is.EqualTo("None"), "한 번에 닫힌다");
        }

        [UnityTest]
        public IEnumerator WeaponDialogAndFeverTipFit()
        {
            yield return SailAndSettle();
            Battle.TutorialStep = -1;
            Battle.Weapons[0].Code = 13;
            Battle.Weapons[0].Charge = 2;
            FieldInfo popup = typeof(TurnVoyage).GetField("fightPopup", Hidden);
            popup.SetValue(runner, Enum.Parse(popup.FieldType, "Weapon"));
            yield return Shoot("fight-weapon2");
            Assert.That(Popup, Is.EqualTo("Weapon"));
            popup.SetValue(runner, Enum.Parse(popup.FieldType, "None"));
            Battle.Fever = 150;
            yield return Shoot("fight-fevertip");
            Assert.That(Battle.CanFever, Is.True);
            Assert.That(Battle.AmmoCost(Battle.Weapons[0]), Is.EqualTo(3));
            Battle.FeverSeconds = 10;
            Assert.That(Battle.AmmoCost(Battle.Weapons[0]), Is.EqualTo(2), "FEVER의 탄약 소모");
            Battle.FeverSeconds = 0;
            // 가장 긴 값(두 자리)을 채운 실제 안내 띠의 폭을 잰다.
            Battle.Bonuses.FeverExtra = 5;
            yield return RedrawFightTip();
            AssertFightTipRows(10);
        }

        // 이전 프레임의 값을 읽지 않게 비운 뒤 실제 그리기가 채우기를 기다린다.
        private IEnumerator RedrawFightTip()
        {
            Write("fightTipRows", null);
            for (int i = 0; i < 2; i++)
            {
                Write("paused", false);
                yield return null;
            }
        }

        private void AssertFightTipRows(int seconds)
        {
            var rows = (string[])Read("fightTipRows");
            Assert.That(rows, Is.Not.Null, "안내 띠가 그려지지 않음");
            string strip = string.Join(" ", rows);
            Assert.That(strip, Does.Contain($"{seconds}초 동안"));
            Assert.That(strip, Does.Not.Contain("{0}"));
            var room = (Rect)Call("FightStoryRect", rows.Length, false);
            for (int i = 1; i < rows.Length; i++)
            {
                Assert.That((float)Call("FightTextWidth", rows[i], 20), Is.LessThanOrEqualTo(room.width), rows[i]);
            }
        }

        // 1회 안내의 초는 항해가 아니라 진행 중인 전투의 FEVER 길이를 따른다.
        [UnityTest]
        public IEnumerator FeverTipShowsBattleLength()
        {
            EnterFight();
            Assert.That(Run.FeverExtra, Is.EqualTo(0));
            Battle.Fever = 150;
            string source = StoryBook.Line("tip.fever", 1);

            // 같은 실행에서 유물 전투 뒤에 무유물 전투를 그려도 앞의 값이 남지 않아야 한다.
            foreach (int extra in new[] { 1, 0, 1, 5 })
            {
                Battle.Bonuses.FeverExtra = extra;
                Assert.That(Battle.FeverLength, Is.EqualTo(5 + extra));
                Assert.That(Run.Seen(StoryTip.Fever), Is.False);
                Assert.That(Call("FightTip"), Is.EqualTo(StoryTip.Fever));
                yield return RedrawFightTip();
                AssertFightTipRows(5 + extra);
                var prompt = (string)Call("FeverPromptText", true);
                Assert.That(prompt, Does.Contain($"{5 + extra}초 동안"));
                Assert.That(prompt, Does.Not.Contain("{0}"));
                Assert.That(StoryBook.Line("tip.fever", 1), Is.EqualTo(source), "문구 캐시는 바꾸지 않는다");
            }

            // 확인창의 배선과 글자 크기는 RR_SHOT_DIR를 준 촬영으로 눈으로 확인한다.
            Battle.Moves = 0;
            Battle.FeverPrompt = true;
            Assert.That(Battle.IsValid(), Is.True);
            foreach (int extra in new[] { 1, 5 })
            {
                Battle.Bonuses.FeverExtra = extra;
                Assert.That(Call("FightTip"), Is.EqualTo(StoryTip.Fever), "확인창의 안내");
                yield return Shoot($"fever-prompt-{5 + extra}s");
            }
            Battle.FeverPrompt = false;
            Battle.Moves = 1;
            foreach (int extra in new[] { 1, 5 })
            {
                Battle.Bonuses.FeverExtra = extra;
                Write("paused", false);
                yield return Shoot($"fever-strip-{5 + extra}s");
            }
        }

        [UnityTest]
        public IEnumerator StatusStripKeepsItsEdges()
        {
            yield return SailAndSettle();
            foreach (float extra in ExtraHeights)
            {
                SetExtraHeight(extra);
                foreach (float x in new[] { 0f, 124f, 247.9f })
                {
                    TapStrip(x, 370 + UpperShift);
                    Assert.That(Popup, Is.EqualTo("Status"), $"띠 안 x={x}, E={extra}");
                }
                TapStrip(248, 370 + UpperShift);
                Assert.That(Popup, Is.Not.EqualTo("Status"), $"오른쪽 경계 제외, E={extra}");
                TapStrip(124, 316 + UpperShift);
                Assert.That(Popup, Is.EqualTo("Status"), $"위 경계 포함, E={extra}");
                TapStrip(124, 315.9f + UpperShift);
                Assert.That(Popup, Is.Not.EqualTo("Status"), $"위 경계 밖, E={extra}");
                TapStrip(124, 408 + UpperShift);
                Assert.That(Popup, Is.Not.EqualTo("Status"), $"아래 경계 제외, E={extra}");

                ResetStripTap();
                Assert.That(Call("FightHoverArea", new Vector2(124, 370 + UpperShift)),
                    Is.EqualTo(new Rect(0, 316 + UpperShift, 248, 92)));
                Assert.That(Call("FightHoverArea", new Vector2(-0.1f, 370 + UpperShift)), Is.Null);
                Assert.That(Call("FightHoverArea", new Vector2(600, 370 + UpperShift)), Is.Null);

                TapStrip(60, 464 + UpperShift);
                Assert.That(Popup, Is.EqualTo("Weapon"), $"첫 무기 칸, E={extra}");
            }
        }

        [UnityTest]
        public IEnumerator MarginTapKeepsFeverRunning()
        {
            yield return SailAndSettle();
            Battle.Fever = 0;
            Battle.FeverSeconds = 10;
            SetExtraHeight(0);
            TapStrip(-37.5f, 370);
            Assert.That(Popup, Is.EqualTo("None"));
            // 실제 프레임 대신 0.1초를 직접 넣는다.
            Send("TickFight", 0.1f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(9.9f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator RestoredFightIgnoresSideMargins()
        {
            yield return SailAndSettle();
            yield return LoadScene();
            Assert.That(Leaf, Is.EqualTo("Continue"));
            // 이어하기 버튼과 같이 전투 화면으로 돌아간 뒤 누른다.
            Type leafType = typeof(TurnVoyage).GetField("leaf", Hidden).FieldType;
            Call("Go", Enum.Parse(leafType, "Main"));
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Battle, Is.Not.Null);
            SetExtraHeight(0);
            foreach (float x in MarginColumns)
            {
                TapStrip(x, 370);
                Assert.That(Popup, Is.EqualTo("None"), $"복원 뒤 여백 x={x}");
            }
            TapStrip(124, 370);
            Assert.That(Popup, Is.EqualTo("Status"));
        }

        [UnityTest]
        public IEnumerator SealedCellCannotBeChosenOrSwapped()
        {
            EnterFight();
            SetExtraHeight(0);
            Vector2 At(int cell) => FightArea("FightBoardRect").position + RectOf("FightCellRect", cell).center;
            void Drag(int from, int to)
            {
                Pointer(true, false, At(from));
                Pointer(false, true, At(to));
            }
            int a = Battle.HintA;
            int b = Battle.HintB;
            Battle.Sealed[a] = true;
            Battle.SealTurns = 1;
            string model = JsonUtility.ToJson(Battle);
            void AssertStill(string label)
            {
                Assert.That(Animating, Is.False, label + ": 교환 연출이 없다");
                Assert.That(Read("fightChosen"), Is.EqualTo(-1), label);
                Assert.That(Read("fightNotice").ToString(), Does.Contain("봉인"), label);
                Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model), label);
                Write("fightNotice", "");
            }
            Tap(At(a));
            AssertStill("봉인 칸 누르기");
            Drag(a, b);
            AssertStill("봉인 칸 끌기");
            Drag(b, a);
            AssertStill("봉인 칸으로 끌기");
            Tap(At(b));
            Tap(At(a));
            AssertStill("고른 뒤 봉인 칸 누르기");
            yield return Shoot("seal");

            Battle.Sealed[a] = false;
            SetExtraHeight(0);
            Write("paused", false);
            Drag(b, a);
            Assert.That(Animating, Is.True, "풀리면 바뀐다");
            yield return WaitForPlayback();
        }

        [UnityTest]
        public IEnumerator UselessPotionShowsReasonAndStays()
        {
            EnterFight();
            SetExtraHeight(0);
            Battle.Potions[0] = 0;
            Tap(StaticCall("FightPotionRect", 0).center);
            Assert.That(Popup, Is.EqualTo("Potion"), "이유를 볼 수 있게 창은 열린다");
            Tap(DialogButton(true).center);
            Assert.That(Popup, Is.EqualTo("Potion"));
            Assert.That(Battle.Potions[0], Is.EqualTo(0));
            yield return Shoot("potion");

            Battle.Hp -= 10;
            SetExtraHeight(0);
            Write("paused", false);
            Tap(DialogButton(true).center);
            Assert.That(Battle.Potions[0], Is.EqualTo(-1));
            Assert.That(Battle.Hp, Is.EqualTo(Battle.MaxHp));
            yield return WaitForPlayback();
        }

        private static readonly string[] InfoWindows = { "Weapon", "Enemy" };

        private void SetPopup(string name)
        {
            FieldInfo popup = typeof(TurnVoyage).GetField("fightPopup", Hidden);
            popup.SetValue(runner, Enum.Parse(popup.FieldType, name));
        }

        // 실제 탭 판정으로 정보 창을 연다. 적은 이미 고른 표적을 다시 눌러야 열린다.
        private void OpenInfoWindow(string name)
        {
            SetExtraHeight(0);
            ResetStripTap();
            if (name == "Weapon")
            {
                TapStrip(60, 464);
            }
            else
            {
                Call("FightSelect", 0);
                var enemy = (Rect)Call("EnemyTouchRect", 0);
                TapStrip(enemy.center.x, enemy.center.y);
            }
            Assert.That(Popup, Is.EqualTo(name));
        }

        private void StartTimedFever(float seconds)
        {
            Battle.Fever = 0;
            Battle.FeverSeconds = seconds;
        }

        [UnityTest]
        public IEnumerator InfoWindowsKeepFeverTimeRunning()
        {
            yield return SailAndSettle();
            // 창을 바꿔 열어도 남은 시간은 처음부터 다시 세지 않는다.
            StartTimedFever(10);
            float left = 10;
            foreach (string name in InfoWindows)
            {
                OpenInfoWindow(name);
                float clock = (float)Read("fightClock");
                float input = (float)Read("fightInputSeconds");
                float feverInput = (float)Read("fightFeverInputSeconds");
                Write("fightIdle", 0f);
                Send("TickFight", 0.1f);
                left -= 0.1f;
                Assert.That(Battle.FeverSeconds, Is.EqualTo(left).Within(0.001f), name);
                Assert.That((float)Read("fightClock"), Is.EqualTo(clock + 0.1f).Within(0.001f), name);
                Assert.That((float)Read("fightInputSeconds"), Is.EqualTo(input + 0.1f).Within(0.001f), name);
                Assert.That((float)Read("fightFeverInputSeconds"), Is.EqualTo(feverInput + 0.1f).Within(0.001f), name);
                Assert.That(Read("fightIdle"), Is.EqualTo(0f), "정보 창을 보는 동안 힌트 대기는 쌓지 않는다");
                Assert.That(Popup, Is.EqualTo(name), "시간이 남으면 창을 유지한다");
            }

            // 앱을 벗어났다가 '계속하기'로 돌아오면 정보 창에서 다시 흐른다.
            Send("OnApplicationFocus", false);
            var resume = (Rect)typeof(TurnVoyage).GetProperty("FightDialogLeft", Hidden).GetValue(runner);
            Send("HandleFightTap", resume.center);
            Assert.That(Popup, Is.EqualTo("Enemy"));
            Send("TickFight", 0.1f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(left - 0.1f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator SuspendingFightClosesInfoWindow()
        {
            yield return SailAndSettle();
            OpenInfoWindow("Weapon");
            Send("OnApplicationFocus", false);
            var suspend = (Rect)typeof(TurnVoyage).GetProperty("FightSuspendRect", Hidden).GetValue(runner);
            Send("HandleFightTap", suspend.center);
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(Popup, Is.EqualTo("None"), "이어하기 직후 창이 남아 시간이 흐르지 않게 닫는다");

            Type leafType = typeof(TurnVoyage).GetField("leaf", Hidden).FieldType;
            Call("Go", Enum.Parse(leafType, "Main"));
            Assert.That(typeof(TurnVoyage).GetProperty("FightReady", Hidden).GetValue(runner), Is.True);
        }

        [UnityTest]
        public IEnumerator FeverEndingInDefeatLogsOnce()
        {
            yield return SailAndSettle();
            StartTimedFever(0.05f);
            OpenInfoWindow("Enemy");
            // 이동이 없는 상태에서 다음 적 차례의 공격이 반드시 패배가 되게 한다.
            Battle.Moves = 0;
            Battle.Hp = 1;
            Battle.Armor = 0;
            Battle.Bonuses.ConsumableRevives = 0;
            Battle.Bonuses.PermanentRevives = 0;
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Ready = 1;
                enemy.Action = TurnAction.Attack;
                enemy.Amount = 10;
            }

            int logs = 0;
            Application.LogCallback count = (message, stack, type) =>
            {
                if (message.StartsWith("[TurnFight]"))
                {
                    logs++;
                }
            };
            Application.logMessageReceived += count;
            try
            {
                Send("TickFight", 0.1f);
                Assert.That(Battle.Lost, Is.True);
                Assert.That(Popup, Is.EqualTo("None"));
                yield return WaitForPlayback();
                yield return null;
                yield return null;
                Assert.That(Battle, Is.Null);
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
                Assert.That(logs, Is.EqualTo(1));
            }
            finally
            {
                Application.logMessageReceived -= count;
            }
        }

        [UnityTest]
        public IEnumerator StatusAndPauseStopFeverTime()
        {
            yield return SailAndSettle();
            StartTimedFever(10);
            SetExtraHeight(0);
            TapStrip(124, 370);
            Assert.That(Popup, Is.EqualTo("Status"));
            float clock = (float)Read("fightClock");
            float input = (float)Read("fightInputSeconds");
            foreach (string name in new[] { "Status", "End", "Potion" })
            {
                SetPopup(name);
                Send("TickFight", 0.1f);
                Assert.That(Battle.FeverSeconds, Is.EqualTo(10f), name);
            }

            SetPopup("None");
            Write("paused", true);
            Send("TickFight", 0.1f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(10f), "일시정지");

            // 정보 창을 연 채 앱을 벗어나면 일시정지가 우선한다.
            OpenInfoWindow("Weapon");
            Send("OnApplicationFocus", false);
            Send("TickFight", 0.1f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(10f), "정보 창과 일시정지");
            Assert.That((float)Read("fightClock"), Is.EqualTo(clock));
            Assert.That((float)Read("fightInputSeconds"), Is.EqualTo(input));
        }

        [UnityTest]
        public IEnumerator FeverEndingClosesInfoWindow()
        {
            yield return SailAndSettle();
            // 이동이 남은 경우 뒤에, 이동이 없어 적 차례로 넘어가는 경우를 확인한다.
            foreach (bool outOfMoves in new[] { false, true })
            {
                foreach (string name in InfoWindows)
                {
                    string label = $"{name}, 이동 없음={outOfMoves}";
                    StartTimedFever(0.05f);
                    OpenInfoWindow(name);
                    if (outOfMoves)
                    {
                        Battle.Moves = 0;
                    }
                    float feverInput = (float)Read("fightFeverInputSeconds");
                    Write("fightTracking", true);
                    Send("TickFight", 0.1f);
                    Assert.That(Battle.InFever, Is.False, label);
                    Assert.That(Popup, Is.EqualTo("None"), label);
                    Assert.That(Read("fightTracking"), Is.False, "창에서 시작한 누름은 버린다");
                    Assert.That(Animating, Is.True, "종료 연출로 진행한다");
                    Assert.That((float)Read("fightFeverInputSeconds"), Is.EqualTo(feverInput + 0.05f).Within(0.001f),
                        "남아 있던 시간만 센다");
                    Assert.That(Battle.Events.FindAll(e => e.Kind == TurnEventKind.FeverEnd).Count, Is.EqualTo(1), label);
                    Assert.That(Battle.Events.FindAll(e => e.Kind == TurnEventKind.EnemyEnd).Count,
                        Is.EqualTo(outOfMoves ? 1 : 0), label);
                    Send("HandleFightTap", new Vector2(60, 464));
                    Assert.That(Popup, Is.EqualTo("None"), "연출 중에는 창을 열지 않는다");
                    yield return WaitForPlayback();
                }
            }
        }

        [UnityTest]
        public IEnumerator InfoWindowStillBlocksSwap()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            foreach (string name in InfoWindows)
            {
                OpenInfoWindow(name);
                string model = JsonUtility.ToJson(Battle);
                Call("FightSwap", Battle.HintA, Battle.HintB);
                Send("TickFight", 0.1f);
                Call("FightSwap", Battle.HintA, Battle.HintB);
                Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model), name);
                Assert.That(Popup, Is.EqualTo(name), "FEVER가 아니면 창을 닫지 않는다");
            }
            // 창을 닫으면 같은 교환이 적용된다.
            SetPopup("None");
            int moves = Battle.Moves;
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Moves, Is.EqualTo(moves - 1));
        }

        [UnityTest]
        public IEnumerator PuzzleRunesAreHiddenBehindOtherWindows()
        {
            yield return SailAndSettle();
            PropertyInfo hidden = typeof(TurnVoyage).GetProperty("FightBoardHidden", Hidden);
            Assert.That(hidden, Is.Not.Null, "FightBoardHidden 없음");
            // 무기·적 정보 창은 FEVER 중에만 룬을 보여 준다.
            foreach (bool fever in new[] { true, false })
            {
                Battle.Fever = 0;
                Battle.FeverSeconds = fever ? 10 : 0;
                Write("paused", false);
                SetPopup("None");
                Assert.That(hidden.GetValue(runner), Is.False, $"창 없음, FEVER={fever}");
                foreach (string name in InfoWindows)
                {
                    SetPopup(name);
                    Assert.That(hidden.GetValue(runner), Is.EqualTo(!fever), $"{name}, FEVER={fever}");
                }
                foreach (string name in new[] { "Status", "End", "Potion" })
                {
                    SetPopup(name);
                    Assert.That(hidden.GetValue(runner), Is.True, $"{name}, FEVER={fever}");
                }
                SetPopup("None");
                Write("paused", true);
                Assert.That(hidden.GetValue(runner), Is.True, $"Pause, FEVER={fever}");
                SetPopup("Weapon");
                Assert.That(hidden.GetValue(runner), Is.True, $"정보 창 위의 일시정지, FEVER={fever}");
            }
            SetPopup("None");
            Write("paused", false);
            Battle.FeverPrompt = true;
            Assert.That(hidden.GetValue(runner), Is.True, "Fever");
            Battle.FeverPrompt = false;
        }
    }
}
