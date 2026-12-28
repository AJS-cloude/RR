using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 앱을 닫았다가 '훈련 이어하기'를 누른 것과 같다.
        private IEnumerator ReopenTraining(string record)
        {
            string fight = Battle == null ? null : JsonUtility.ToJson(Battle);
            yield return LoadScene();
            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record), "항해 기록은 그대로다");
            yield return WaitForButton(t => t == "훈련 이어하기");
            Call("StartFirstVoyage");
            Assert.That(Battle, Is.Null, "먼저 이어 할지 묻는다");
            yield return WaitForButton(t => t == "이어하기");
            MenuTap(Actions.Find(a => a.title == "이어하기").area.center);
            Assert.That(Battle.Training, Is.True);
            if (fight != null)
            {
                Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight), "하던 판에서 이어 한다");
            }
        }

        [UnityTest]
        public IEnumerator ResumeQuestionClosesWithoutChangeAndCanSkip()
        {
            Run.MarkSeen(StoryTip.Port);
            string record = JsonUtility.ToJson(Run);
            Call("StartFirstVoyage");
            Call("LeaveTraining");
            string kept = (string)Read("vDrill");

            Call("StartFirstVoyage");
            yield return WaitForButton(t => t == "건너뛰기");
            MenuTap(new Vector2(300, 100));
            Assert.That(Read("vAskResume"), Is.False, "창 밖은 닫기만 한다");

            Call("StartFirstVoyage");
            Write("vTapLock", 0f);
            Call("VPressBack");
            Assert.That(Read("vAskResume"), Is.False, "뒤로 가기는 닫기만 한다");
            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Read("vDrill"), Is.EqualTo(kept));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record));

            Call("StartFirstVoyage");
            yield return WaitForButton(t => t == "건너뛰기");
            MenuTap(Actions.Find(a => a.title == "건너뛰기").area.center);
            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Tutorial"));
            Assert.That(Run.Trained, Is.True);
            Assert.That(Read("vDrill"), Is.EqualTo(""));
        }

        [UnityTest]
        public IEnumerator TrainingResumesAtTheSameStepAfterClosing()
        {
            // 항구 설명 카드는 첫 항해를 누르기 전에 지난다.
            Run.MarkSeen(StoryTip.Port);
            string record = JsonUtility.ToJson(Run);
            Call("StartFirstVoyage");
            yield return PlayLesson("Intent", false);

            yield return ReopenTraining(record);
            yield return PlayLesson("Target", false);
            yield return PlayLesson("Runes", true);

            yield return ReopenTraining(record);
            yield return PlayLesson("Water", false);
            yield return PlayLesson("Wind", false);
            yield return PlayLesson("EndTurn", false);

            // 일시정지 창의 '항구로'로 나가도 남는다.
            string fight = JsonUtility.ToJson(Battle);
            Write("paused", true);
            Tap(FightArea("FightDialogRight").center);
            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Main"));
            yield return ReopenTraining(record);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
            Write("paused", false);
            Assert.That(Lesson, Is.EqualTo("Free"), "확인한 턴 종료 단계는 다시 나오지 않는다");
        }

        [UnityTest]
        public IEnumerator TrainingKeepsFeverAndForgetsTheFightAfterWinning()
        {
            Run.MarkSeen(StoryTip.Port);
            string record = JsonUtility.ToJson(Run);
            Call("StartFirstVoyage");
            Assert.That(Battle.Select(0), Is.True);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(Battle.Swap(Battle.HintA, Battle.HintB), Is.True);
            }
            Call("SaveGame");

            yield return ReopenTraining(record);
            yield return PlayLesson("Fever", false);
            yield return WaitForPlayback();
            Write("paused", false);
            Assert.That(Battle.Swap(Battle.HintA, Battle.HintB), Is.True);
            Call("SaveGame");
            // 닫는 동안 시간이 흐르지 않게 멈춘다.
            Write("paused", true);
            float left = Battle.FeverSeconds;
            int held = Battle.Pending.Count;
            Assert.That(held, Is.GreaterThan(0));

            yield return ReopenTraining(record);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(left));
            Assert.That(Battle.Pending.Count, Is.EqualTo(held), "쌓은 효과가 남는다");
            Assert.That(Read("paused"), Is.True, "계속하기를 누른 뒤에 시간이 흐른다");

            Write("paused", false);
            Assert.That(Battle.Tick(30), Is.True);
            yield return WaitForButton(t => t == "권총을 들고 출항");
            Assert.That(Run.Trained, Is.True);
            Assert.That(Read("vDrill"), Is.EqualTo(""), "승리 뒤에는 지운다");
            yield return LoadScene();
            Assert.That(Run.Trained, Is.True);
            Assert.That(Read("vDrill"), Is.EqualTo(""));
            yield return WaitForButton(t => t == "첫 항해 시작" || t == "안내카드");
        }

        [UnityTest]
        public IEnumerator DamagedTrainingRecordStartsOver()
        {
            string record = JsonUtility.ToJson(Run);
            foreach (string damaged in new[] { "{broken", "{\"fight\":\"{}\"}", "{}" })
            {
                Write("vDrill", damaged);
                Call("SaveGame");
                yield return LoadScene();
                Assert.That(Read("vReadOnly"), Is.False, damaged);
                Assert.That(Read("vDrill"), Is.EqualTo(""), damaged);
                Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record), damaged);
                Call("StartFirstVoyage");
                Assert.That(Battle.TutorialStep, Is.EqualTo(0), damaged);
                yield return LoadScene();
            }
        }

        [UnityTest]
        public IEnumerator SkippedTrainingDoesNotComeBack()
        {
            string record = JsonUtility.ToJson(Run);
            Call("StartFirstVoyage");
            yield return null;
            Write("paused", false);
            Tap(FightArea("FightSkipRect").center);

            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Tutorial"));
            Assert.That(Run.Trained, Is.True);
            Assert.That(Read("vDrill"), Is.EqualTo(""));
            Run.Trained = false;
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record), "표시 말고는 바뀌지 않는다");

            yield return LoadScene();
            Assert.That(Run.Trained, Is.True);
            Call("StartFirstVoyage");
            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Tutorial"));
            yield return SailAndSettle();
        }

        [UnityTest]
        public IEnumerator SavedOldTutorialFightStillResumes()
        {
            yield return SailAndSettle();
            string fight = JsonUtility.ToJson(Battle);
            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            Assert.That(Battle.Training, Is.False);
            Assert.That(Battle.TutorialStep, Is.EqualTo(0));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
        }
    }
}
