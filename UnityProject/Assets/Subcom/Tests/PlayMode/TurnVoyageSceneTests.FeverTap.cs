using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 재개 직후의 FEVER 확인창 연타 검사다. 누름과 뗌을 나눠 실제 입력 처리(FightPointer)를 지난다.
        // FightExtraHeight는 Update가 다시 정하므로 설정한 뒤에는 프레임을 넘기지 않는다.
        private void Pointer(bool down, bool up, Vector2 point) =>
            typeof(TurnVoyage).GetMethod("FightPointer", Hidden).Invoke(runner, new object[] { down, up, point });

        private void Tap(Vector2 point)
        {
            Pointer(true, false, point);
            Pointer(false, true, point);
        }

        private void Later(float seconds) => Write("vClock", (float)Read("vClock") + seconds);

        private float TapSoundAt => Sounds.PlayedAt(Sfx.Tap);

        private Rect FightArea(string property) =>
            (Rect)typeof(TurnVoyage).GetProperty(property, Hidden).GetValue(runner);

        private Rect DialogButton(bool endTurn) => FightArea(endTurn ? "FightDialogRight" : "FightDialogLeft");

        // 첫 항해의 유도 전투에서는 FEVER를 쓸 수 없으므로 일반 전투를 만든다.
        private void EnterFight()
        {
            Voyage voyage = UseVoyage(false);
            Assert.That(voyage.Enter(0), Is.True);
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Fight));
            Invoke("BeginBattle");
            Show("Main");
            Write("paused", false);
        }

        private void EnterFeverPrompt()
        {
            EnterFight();
            Battle.Moves = 0;
            Battle.Fever = 150;
            Battle.FeverPrompt = true;
            Assert.That(Battle.IsValid(), Is.True);
            Invoke("SaveGame");
            Write("vTapLock", 0f);
        }

        // 앱을 벗어났다가 '계속하기'를 눌러 돌아온다.
        private void PauseAndResume()
        {
            Send("OnApplicationPause", true);
            Tap(DialogButton(false).center);
            Assert.That(Read("paused"), Is.False, "계속하기");
        }

        private void AssertTapBlocked(Vector2 point)
        {
            MethodInfo tip = typeof(TurnVoyage).GetMethod("FightTip", Hidden);
            Assert.That(tip.Invoke(runner, null), Is.EqualTo(StoryTip.Fever), "확인창의 안내가 보이는 상태");
            Assert.That(Run.Seen(StoryTip.Fever), Is.False);
            Assert.That(Sounds.Muted, Is.False);
            Assert.That((float)Read("vClock") - TapSoundAt, Is.GreaterThanOrEqualTo(.06f), "효과음 간격 밖");
            string fight = JsonUtility.ToJson(Battle);
            string stored = Stored();
            float sound = TapSoundAt;

            Tap(point);

            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight), "발동·턴 종료가 실행되지 않는다");
            Assert.That(Stored(), Is.EqualTo(stored), "저장하지 않는다");
            Assert.That(Run.Seen(StoryTip.Fever), Is.False, "안내를 본 것으로 치지 않는다");
            Assert.That(TapSoundAt, Is.EqualTo(sound), "효과음을 내지 않는다");
        }

        private void AssertTapDecidesOnce(Vector2 point, bool endTurn)
        {
            int turn = Battle.Turn;
            Tap(point);
            Assert.That(Battle.FeverPrompt, Is.False);
            Assert.That(Battle.Turn, Is.EqualTo(endTurn ? turn + 1 : turn));
            Assert.That(Battle.Fever, Is.EqualTo(endTurn ? 150 : 0));
            Assert.That(Battle.FeverSeconds, Is.EqualTo(endTurn ? 0f : (float)Battle.FeverLength));
            string fight = JsonUtility.ToJson(Battle);
            Tap(point);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight), "한 번만 실행한다");
        }

        // '이어하기'를 누른 직후 같은 화면 자리를 다시 누른다. 전투 화면은 추가 높이의 절반만큼 위에서 시작한다.
        private IEnumerator ResumeFromLogAndTapAgain(float extra, bool endTurn)
        {
            yield return WaitForButton(t => t == "이어하기");
            Rect resume = Press(t => t == "이어하기");
            SetExtraHeight(extra);
            var point = new Vector2(endTurn ? 400 : 185, 790 + extra / 2);
            Assert.That(resume.Contains(point - new Vector2(0, extra / 2)), Is.True);
            Assert.That(DialogButton(endTurn).Contains(point), Is.True, "확인창 버튼이 같은 자리에 겹친다");
            Later(.1f);
            AssertTapBlocked(point);
        }

        [UnityTest]
        public IEnumerator ResumeFromLogDoubleTapKeepsFeverChoice([Values(0f, 140f)] float extra,
            [Values(false, true)] bool endTurn)
        {
            EnterFeverPrompt();
            Show("Continue");
            yield return ResumeFromLogAndTapAgain(extra, endTurn);
        }

        [UnityTest]
        public IEnumerator RestartResumeDoubleTapKeepsFeverChoice([Values(false, true)] bool endTurn)
        {
            EnterFeverPrompt();
            yield return LoadScene();
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(Battle.FeverPrompt, Is.True);
            yield return ResumeFromLogAndTapAgain(0, endTurn);
        }

        [UnityTest]
        public IEnumerator PauseResumeDoubleTapKeepsFeverChoice([Values(0f, 140f)] float extra)
        {
            EnterFeverPrompt();
            SetExtraHeight(extra);
            PauseAndResume();
            Later(.1f);
            AssertTapBlocked(DialogButton(false).center);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResumeLockRestartsOnPressAndReleases([Values(false, true)] bool endTurn)
        {
            EnterFeverPrompt();
            SetExtraHeight(0);
            PauseAndResume();
            Vector2 point = DialogButton(endTurn).center;
            Later(.2f);
            Pointer(true, false, point);
            Assert.That(LockLeft, Is.EqualTo(TapGuard).Within(0.001f), "잠금 중 새 누름은 다시 잠근다");
            string fight = JsonUtility.ToJson(Battle);
            Later(.4f);
            Pointer(false, true, point);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight), "잠금 중에 시작한 누름은 버린다");

            PauseAndResume();
            Write("vClock", (float)Read("vTapLock"));
            AssertTapDecidesOnce(point, endTurn);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ResumeDuringPlaybackLocksFeverDialog([Values(false, true)] bool endTurn)
        {
            EnterFeverPrompt();
            SetExtraHeight(0);
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.EnemyEnd });
            Assert.That(Animating, Is.True);
            PauseAndResume();
            Vector2 point = DialogButton(endTurn).center;
            Later(.2f);
            Tap(point);
            Send("AdvanceFightMotion", 1f);
            Assert.That(Animating, Is.False);
            // 재개에서는 0.35초가 지났지만 연출 중의 누름에서는 지나지 않았다.
            Later(.2f);
            AssertTapBlocked(point);
            Later(.4f);
            AssertTapDecidesOnce(point, endTurn);
            yield return null;
        }

        // FEVER 중에 저장한 훈련은 일시정지 창으로 열린다. '이어하기' 자리에 '동작 줄이기'와 '훈련 건너뛰기'가 있다.
        [UnityTest]
        public IEnumerator TrainingResumeDoubleTapDoesNotSkip([Values(0f, 140f)] float extra)
        {
            Run.MarkSeen(StoryTip.Port);
            Call("StartFirstVoyage");
            Battle.FeverSeconds = Battle.FeverLength;
            Assert.That(Battle.IsValid(), Is.True);
            Call("LeaveTraining");
            Call("StartFirstVoyage");
            yield return WaitForButton(t => t == "이어하기");
            Rect resume = Actions.Find(a => a.title == "이어하기").area;
            MenuTap(resume.center);
            SetExtraHeight(extra);
            Assert.That(Read("paused"), Is.True);

            // 전투 화면은 추가 높이의 절반만큼 위에서 시작한다.
            var shift = new Vector2(0, extra / 2);
            Vector2 calm = new Vector2(300, 590) + shift;
            Vector2 skip = new Vector2(300, 650) + shift;
            Assert.That(resume.Contains(calm - shift) && resume.Contains(skip - shift), Is.True);
            Assert.That(FightArea("FightCalmRect").Contains(calm), Is.True);
            Assert.That(FightArea("FightSuspendRect").Contains(skip), Is.True);
            object motion = Read("fightCalm");
            string fight = JsonUtility.ToJson(Battle);

            Later(.1f);
            Tap(skip);
            Assert.That(Run.Trained, Is.False, "연타로 건너뛰지 않는다");
            Later(.1f);
            Tap(calm);
            Assert.That(Read("fightCalm"), Is.EqualTo(motion), "동작 줄이기를 바꾸지 않는다");
            // 잠금 중에 시작한 누름은 잠금이 풀린 뒤에 떼도 실행하지 않는다.
            Later(.2f);
            Pointer(true, false, skip);
            Later(.4f);
            Pointer(false, true, skip);

            Assert.That(Run.Trained, Is.False);
            Assert.That(Read("fightCalm"), Is.EqualTo(motion));
            Assert.That(Read("paused"), Is.True);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));

            // 직접 연 일시정지 창은 지연 없이 반응한다.
            Tap(DialogButton(false).center);
            Assert.That(Read("paused"), Is.False);
            Later(.4f);
            Tap(StaticRect("FightPauseHit").center);
            Tap(calm);
            Assert.That(Read("fightCalm"), Is.Not.EqualTo(motion));
            Tap(skip);
            Assert.That(Run.Trained, Is.True, "잠금이 풀린 뒤에는 건너뛸 수 있다");
            Assert.That(Battle, Is.Null);
        }

        [UnityTest]
        public IEnumerator FeverResumeTakesFirstTapAtOnce()
        {
            EnterFight();
            Battle.Moves = 0;
            Battle.Fever = 0;
            Battle.FeverSeconds = 10;
            Assert.That(Battle.IsValid(), Is.True);
            Show("Continue");
            yield return WaitForButton(t => t == "이어하기");
            Press(t => t == "이어하기");
            SetExtraHeight(0);

            Tap(FightArea("FightBoardRect").position + new Vector2(10, 10));

            Assert.That(Read("fightChosen"), Is.EqualTo(0));
            Assert.That(Battle.FeverSeconds, Is.EqualTo(10f));
        }

        [UnityTest]
        public IEnumerator NormalFightTakesFirstTapAtOnce()
        {
            EnterFight();
            SetExtraHeight(0);
            Tap(FightArea("FightBoardRect").position + new Vector2(10, 10));
            Assert.That(Read("fightChosen"), Is.EqualTo(0), "새 전투 진입 직후");

            Write("fightChosen", -1);
            Show("Continue");
            yield return WaitForButton(t => t == "이어하기");
            Press(t => t == "이어하기");
            SetExtraHeight(0);
            Tap(FightArea("FightBoardRect").position + new Vector2(10, 10));
            Assert.That(Read("fightChosen"), Is.EqualTo(0), "이어하기 직후");
        }

        [UnityTest]
        public IEnumerator ResumeLockKeepsFightClock()
        {
            EnterFeverPrompt();
            SetExtraHeight(0);
            PauseAndResume();
            Later(.1f);
            float clock = (float)Read("fightClock");
            Send("TickFight", 0.1f);
            Assert.That((float)Read("fightClock"), Is.EqualTo(clock + 0.1f).Within(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PauseButtonWorksDuringResumeLock()
        {
            EnterFeverPrompt();
            SetExtraHeight(0);
            PauseAndResume();
            Later(.1f);
            Tap(StaticRect("FightPauseHit").center);
            Assert.That(Read("paused"), Is.True);
            yield return null;
        }
    }
}
