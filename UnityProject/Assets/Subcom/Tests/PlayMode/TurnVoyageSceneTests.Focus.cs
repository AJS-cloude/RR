using System.Collections;
using System.Reflection;
using System;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래 검사는 Call을 쓰지 않는다. paused를 직접 정하고, 설정과 단언 사이에 프레임을 넘기지 않는다.
        private object Read(string field) => typeof(TurnVoyage).GetField(field, Hidden).GetValue(runner);

        private void Write(string field, object value) =>
            typeof(TurnVoyage).GetField(field, Hidden).SetValue(runner, value);

        private void Send(string method, object argument) =>
            typeof(TurnVoyage).GetMethod(method, Hidden).Invoke(runner, new[] { argument });

        private void HoldFightTouch()
        {
            Write("paused", false);
            Write("fightTracking", true);
            Write("fightPressed", 0);
            Write("fightChosen", 1);
        }

        private void AssertFightTouchCleared()
        {
            Assert.That(Read("fightTracking"), Is.False);
            Assert.That(Read("fightPressed"), Is.EqualTo(-1));
            Assert.That(Read("fightChosen"), Is.EqualTo(-1));
            Assert.That(Read("paused"), Is.True);
        }

        [UnityTest]
        public IEnumerator FocusLossDropsHeldFightTouch()
        {
            yield return SailAndSettle();
            HoldFightTouch();
            Send("OnApplicationFocus", false);
            AssertFightTouchCleared();
        }

        [UnityTest]
        public IEnumerator PauseDropsHeldFightTouchWithoutChangingBattle()
        {
            yield return SailAndSettle();
            string saved = JsonUtility.ToJson(Battle);
            HoldFightTouch();
            Send("OnApplicationPause", true);
            AssertFightTouchCleared();
            Send("OnApplicationFocus", false);
            AssertFightTouchCleared();
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(saved));
        }

        [UnityTest]
        public IEnumerator ReturningToAppDoesNotResume()
        {
            yield return SailAndSettle();
            Write("paused", true);
            Send("OnApplicationFocus", true);
            Send("OnApplicationPause", false);
            Assert.That(Read("paused"), Is.True);
        }

        [UnityTest]
        public IEnumerator ContinueAfterFocusLossKeepsOpenDialog()
        {
            yield return SailAndSettle();
            FieldInfo popup = typeof(TurnVoyage).GetField("fightPopup", Hidden);
            object end = Enum.Parse(popup.FieldType, "End");
            string saved = JsonUtility.ToJson(Battle);
            popup.SetValue(runner, end);
            Write("paused", false);
            Send("OnApplicationFocus", false);
            Assert.That(Read("paused"), Is.True);

            var resume = (Rect)typeof(TurnVoyage).GetProperty("FightDialogLeft", Hidden).GetValue(runner);
            Send("HandleFightTap", resume.center);
            Assert.That(Read("paused"), Is.False);
            Assert.That(popup.GetValue(runner), Is.EqualTo(end), "계속하기는 원래 창의 확인 동작을 실행하지 않는다");
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(saved));
        }

        [UnityTest]
        public IEnumerator FocusLossDropsHeldMenuTouch()
        {
            Assert.That(Battle, Is.Null);
            Write("vHeld", true);
            Send("OnApplicationFocus", false);
            Assert.That(Read("vHeld"), Is.False);
            yield return null;
        }

        private static object DeckValue(GyuruDeck deck, string field) =>
            typeof(GyuruDeck).GetField(field, Hidden).GetValue(deck);

        private static void DeckCall(GyuruDeck deck, string method, params object[] args) =>
            typeof(GyuruDeck).GetMethod(method, Hidden).Invoke(deck, args);

        private IEnumerator WaitForScene(string name)
        {
            float limit = Time.realtimeSinceStartup + 20;
            while (SceneManager.GetActiveScene().name != name)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), name + " 씬을 열지 못함");
                yield return null;
            }
            yield return null;
        }
    }
}
