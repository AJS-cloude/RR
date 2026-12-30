using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    /// <summary>TurnVoyage 씬의 출항·저장·복원을 격리한 저장 키로 확인한다.</summary>
    public sealed partial class TurnVoyageSceneTests
    {
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo KeyField =
            typeof(TurnVoyage).GetField("VKey", BindingFlags.Static | BindingFlags.NonPublic);
        private TurnVoyage runner;
        private string realKey;
        private string testKey;

        private Voyage Run => (Voyage)typeof(TurnVoyage).GetField("run", Hidden).GetValue(runner);
        private TurnBattle Battle => (TurnBattle)typeof(TurnVoyage).GetField("battle", Hidden).GetValue(runner);
        private string Leaf => typeof(TurnVoyage).GetField("leaf", Hidden).GetValue(runner).ToString();
        private bool Animating => (bool)typeof(TurnVoyage).GetProperty("FightAnimating", Hidden).GetValue(runner);

        private SoundBoard Sounds => (SoundBoard)Read("sounds");
        private Haptics Vibration => (Haptics)Read("haptics");

        private object Call(string method, params object[] args)
        {
            // 배치 실행에서는 창 포커스 상실이 일시정지를 걸 수 있다.
            typeof(TurnVoyage).GetField("paused", Hidden).SetValue(runner, false);
            return typeof(TurnVoyage).GetMethod(method, Hidden).Invoke(runner, args);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            SetCoverSeen(true);
            realKey = (string)KeyField.GetValue(null);
            testKey = "RuneRoute.Test." + Guid.NewGuid().ToString("N") + ".";
            KeyField.SetValue(null, testKey);
            FaultField?.SetValue(null, null);
            yield return LoadScene();
        }

        private static void SetCoverSeen(bool seen) =>
            typeof(TurnVoyage).GetField("vCoverSeen", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, seen);

        [UnityTest]
        public IEnumerator CoverShowsOnceAtLaunchAndLeavesRecordUnchanged()
        {
            SetCoverSeen(false);
            yield return LoadScene();
            var cover = typeof(TurnVoyage).GetField("vCover", Hidden);
            Assert.That(cover.GetValue(runner), Is.True);
            string record = JsonUtility.ToJson(Run);
            string page = Leaf;
            Call("VPressBack");
            Assert.That(cover.GetValue(runner), Is.True, "표지에서는 뒤로 가기에 반응하지 않는다");

            Call("VDismissCover");

            Assert.That(cover.GetValue(runner), Is.False);
            Assert.That(Leaf, Is.EqualTo(page));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record));
            yield return LoadScene();
            Assert.That(cover.GetValue(runner), Is.False, "씬을 다시 열면 건너뛴다");
        }

        [UnityTest]
        public IEnumerator SettingsOnMainOpensDataPageAndReturnsToMain()
        {
            var cover = typeof(TurnVoyage).GetField("vCover", Hidden);
            var account = typeof(TurnVoyage).GetField("vAccount", Hidden);
            string record = JsonUtility.ToJson(Run);
            string page = Leaf;

            Call("VOpenSettings");
            Assert.That(cover.GetValue(runner), Is.True);
            Assert.That(account.GetValue(runner).ToString(), Is.EqualTo("Menu"));
            Call("VPressBack");
            typeof(TurnVoyage).GetField("vTapLock", Hidden).SetValue(runner, 0f);
            Call("VPressBack");

            Assert.That(cover.GetValue(runner), Is.False, "설정에서 뒤로 가면 표지가 아니라 메인이다");
            Assert.That(Leaf, Is.EqualTo(page));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record));
            yield return null;
        }

        private IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TurnVoyage");
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(runner, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            FaultField?.SetValue(null, null);
            if (runner != null)
            {
                UnityEngine.Object.Destroy(runner.gameObject);
            }
            yield return null;
            PlayerPrefs.DeleteKey(testKey + "0");
            PlayerPrefs.DeleteKey(testKey + "1");
            PlayerPrefs.Save();
            KeyField.SetValue(null, realKey);
            AccountServices.Provider = null;
            PlayerPrefs.DeleteKey(testKey + "Before0");
            PlayerPrefs.DeleteKey(testKey + "Before1");
            PlayerPrefs.DeleteKey(testKey + "Linked");
            PlayerPrefs.DeleteKey(testKey + "Rejected");
            PlayerPrefs.DeleteKey(testKey + "Format1");
            PlayerPrefs.DeleteKey(testKey + "Format2");
            PlayerPrefs.DeleteKey(testKey + "SoundOff");
            PlayerPrefs.DeleteKey(testKey + "Volume");
            PlayerPrefs.DeleteKey(testKey + "Vibrate");
        }

        private IEnumerator SailAndSettle()
        {
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Port));
            Assert.That(Run.TutorialDone, Is.False);
            Call("Sail", 1219);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(Battle, Is.Not.Null);
            Assert.That(Battle.TutorialStep, Is.EqualTo(-1), "새 항해의 1층은 보통 전투다");
            LoadOldTutorialFight();
            Assert.That(Battle.TutorialStep, Is.EqualTo(0));
            yield return null;
        }

        // 이전 빌드의 1층 안내 전투로 바꾼다. 저장된 안내 전투는 계속 이어 할 수 있어야 한다.
        private void LoadOldTutorialFight()
        {
            TurnBattle fresh = Battle;
            Write("battle", TurnBattle.Create(1, Run.Difficulty, Run.Floor, fresh.Kind, Run.Hp, Run.MaxHp,
                fresh.Weapons, Run.Potions, fresh.Fever, true, fresh.Bonuses, fresh.Traits));
            Call("ResetFightView");
            // 방금 쓴 저장 칸을 다시 써서 저장 순번을 늘리지 않는다.
            Write("generation", (long)Read("generation") - 1);
            Call("SaveGame");
        }

        private IEnumerator WaitForPlayback()
        {
            float limit = Time.realtimeSinceStartup + 20;
            int released = 0;
            while (Animating)
            {
                // Call과 같은 이유다. 창을 띄운 실행의 포커스 상실은 일시정지를 걸어 재생을 멈춘다.
                if ((bool)Read("paused"))
                {
                    released++;
                    Write("paused", false);
                }
                if (Time.realtimeSinceStartup >= limit)
                {
                    Assert.Fail($"전투 재생이 끝나지 않음: 일시정지 해제 {released}회, fightPopup={Read("fightPopup")}, " +
                        $"fightEvent={((TurnEvent)Read("fightEvent"))?.Kind}");
                }
                yield return null;
            }
            if (released > 0)
            {
                Debug.Log($"[Test] 재생 대기 중 일시정지를 {released}회 풀었다.");
            }
        }
    }
}
