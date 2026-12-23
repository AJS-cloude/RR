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
    public sealed class TurnVoyageSceneTests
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
            Assert.That(Battle.TutorialStep, Is.EqualTo(0));
            yield return null;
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

        [UnityTest]
        public IEnumerator FirstBattleInputIsRestoredWithoutReplay()
        {
            yield return SailAndSettle();
            int moves = Battle.Moves;
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Moves, Is.EqualTo(moves), "적 선택 전 교환은 비용이 없다");
            yield return WaitForPlayback();
            Call("FightSelect", 0);
            Assert.That(Battle.Target, Is.EqualTo(0));
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Moves, Is.EqualTo(moves - 1));
            yield return WaitForPlayback();
            Call("FightSwap", Battle.HintA, Battle.HintB);
            yield return WaitForPlayback();
            Assert.That(Battle.TutorialStep, Is.EqualTo(3));
            string saved = JsonUtility.ToJson(Battle);
            int transaction = Run.TransactionId;

            yield return LoadScene();
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(Battle, Is.Not.Null);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(saved), "복원 후 같은 교환을 다시 정산하지 않는다");
            Assert.That(Run.TransactionId, Is.EqualTo(transaction));
        }

        [UnityTest]
        public IEnumerator DecidedDefeatCannotBeUndoneByReconnecting()
        {
            yield return SailAndSettle();
            Run.Gold = 100;
            int coins = Run.Coins;
            int expected = Run.Conversion(true) + Run.Performance;
            // 패배가 확정된 입력 직후, 결과 화면으로 넘어가기 전에 앱이 닫힌 저장을 만든다.
            Battle.Hp = 0;
            Battle.Lost = true;
            Assert.That(Battle.IsValid(), Is.True);
            // 실행 중인 화면이 먼저 결과를 처리하지 않게 멈추고 저장만 남긴다.
            runner.enabled = false;
            Call("SaveGame");

            yield return LoadScene();
            Assert.That(Battle, Is.Null);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.Defeated, Is.True);
            Assert.That(Run.Coins, Is.EqualTo(coins + expected));
            Assert.That(Leaf, Is.EqualTo("Main"));

            yield return LoadScene();
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.Coins, Is.EqualTo(coins + expected), "재접속으로 정산이 반복되지 않는다");
        }

        [UnityTest]
        public IEnumerator DecidedVictoryIsRewardedOnceAfterReconnecting()
        {
            yield return SailAndSettle();
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = 0;
            }
            Battle.Target = -1;
            Battle.Won = true;
            Assert.That(Battle.IsValid(), Is.True);
            // 실행 중인 화면이 먼저 결과를 처리하지 않게 멈추고 저장만 남긴다.
            runner.enabled = false;
            Call("SaveGame");

            yield return LoadScene();
            Assert.That(Battle, Is.Null);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            Assert.That(Run.CompletedFloor, Is.EqualTo(1));
            Assert.That(Run.Packs.Count, Is.EqualTo(1));
            int gold = Run.Packs[0].Gold;

            yield return LoadScene();
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            Assert.That(Run.Packs.Count == 1 && Run.Packs[0].Gold == gold, Is.True, "보상을 다시 뽑지 않는다");
        }

        [UnityTest]
        public IEnumerator MapPreviewCannotRestartOrSettleFight()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            yield return WaitForPlayback();
            string saved = JsonUtility.ToJson(Battle);
            Assert.That(Run.Settle(false), Is.False, "전투 중 자발 정산 금지");

            Call("VPrevious");
            Assert.That(Battle, Is.Null);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Map));
            yield return null;
            yield return null;
            // 살펴보는 동안에는 저장하지 않으므로 다시 열어도 같은 전투가 남아 있다.
            Call("SaveGame");
            Call("ResumeSavedFight");
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(saved));
        }

        [UnityTest]
        public IEnumerator ReducedMotionAndSpeedPersist()
        {
            yield return SailAndSettle();
            Call("SetFightSpeed", 2);
            typeof(TurnVoyage).GetField("fightCalm", Hidden).SetValue(runner, true);
            Call("SaveGame");

            yield return LoadScene();
            Assert.That(typeof(TurnVoyage).GetField("speed", Hidden).GetValue(runner), Is.EqualTo(2));
            Assert.That(typeof(TurnVoyage).GetField("fightCalm", Hidden).GetValue(runner), Is.True);
        }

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

        [UnityTest]
        public IEnumerator DeckOffersOnlyOwnedWeaponsAndReturnsToMain()
        {
            Call("OpenDeck");
            yield return WaitForScene("GyuruDeck");
            var deck = UnityEngine.Object.FindAnyObjectByType<GyuruDeck>();
            Assert.That(DeckValue(deck, "ownedCount"), Is.EqualTo(1));
            DeckCall(deck, "StepWeapon", 1);
            Assert.That(DeckValue(deck, "weapon"), Is.EqualTo(2), "보유하지 않은 무기는 고를 수 없다");
            DeckCall(deck, "CloseDeck");
            yield return WaitForScene("TurnVoyage");
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Port));
        }

        [UnityTest]
        public IEnumerator DeckVisitKeepsSavedFight()
        {
            yield return SailAndSettle();
            string saved = JsonUtility.ToJson(Battle);
            int transaction = Run.TransactionId;
            Call("SuspendFight");
            Call("OpenDeck");
            yield return WaitForScene("GyuruDeck");
            DeckCall(UnityEngine.Object.FindAnyObjectByType<GyuruDeck>(), "CloseDeck");
            yield return WaitForScene("TurnVoyage");
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(Leaf, Is.EqualTo("Home"));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(saved));
            Assert.That(Run.TransactionId, Is.EqualTo(transaction));
        }

        [UnityTest]
        public IEnumerator CascadeFallsWhileAttacking()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            string model = JsonUtility.ToJson(Battle);
            // 교환 연출(0.14초)이 끝나면 매치와 공격이 같은 순간에 시작한다.
            Send("AdvanceFightMotion", 0.15f);
            var board = (TurnEvent)Read("fightBoardEvent");
            var action = (TurnEvent)Read("fightEvent");
            Assert.That(board?.Kind, Is.EqualTo(TurnEventKind.Match));
            Assert.That(action.Kind, Is.Not.EqualTo(TurnEventKind.Swap));
            Assert.That(action.Kind, Is.Not.EqualTo(TurnEventKind.Match));
            Assert.That(action.Kind, Is.Not.EqualTo(TurnEventKind.Fall));
            Assert.That(Animating, Is.True, "재생 중에는 입력을 받지 않는다");
            yield return WaitForPlayback();
            Assert.That(Read("fightBoardEvent"), Is.Null);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model), "재생은 모델을 바꾸지 않는다");
        }

        [UnityTest]
        public IEnumerator RewardNeedsExplicitChoice()
        {
            yield return SailAndSettle();
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = 0;
            }
            Battle.Target = -1;
            Battle.Won = true;
            yield return null;
            yield return null;
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            Assert.That(Read("vChoice"), Is.EqualTo(-1));
            Assert.That(Run.ChooseFirst(10), Is.True);
            Assert.That(Read("vPack"), Is.EqualTo(-1));
            Call("ConfirmPack");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Reward), "고르기 전에는 확정되지 않는다");
            Write("vPack", 0);
            int gold = Run.Gold + Run.Packs[0].Gold;
            Call("ConfirmPack");
            Assert.That(Run.Gold, Is.EqualTo(gold));
            Assert.That(Leaf, Is.EqualTo("Payout"));
            var lines = (IEnumerable)Read("vPayout");
            int count = 0;
            foreach (object line in lines)
            {
                count++;
                Assert.That(line.GetType().GetField("Icon").GetValue(line), Is.Not.Null, "지급 결과의 그림");
            }
            Assert.That(count, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator ShopBuysOnceAndRefusesWithoutGold()
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            voyage.Routes = new[] { StopKind.Shop };
            Assert.That(voyage.Enter(0), Is.True);
            voyage.Gold = 1000;
            Write("run", voyage);

            // 다섯 번째 칸은 포션 보장 칸이라 빈 가방에 바로 들어간다.
            int price = voyage.Price(voyage.Stock[4]);
            Call("VBuy", 4);
            Assert.That(voyage.Stock[4].Sold, Is.True);
            Assert.That(voyage.Gold, Is.EqualTo(1000 - price));
            Call("VBuy", 4);
            Assert.That(voyage.Gold, Is.EqualTo(1000 - price), "같은 상품을 두 번 사지 않는다");

            voyage.Gold = 0;
            Call("VBuy", 5);
            Assert.That(voyage.Stock[5].Sold, Is.False);
            Assert.That((string)Read("toast"), Does.Contain("부족"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MapZoomStaysWithinRoute()
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            Write("run", voyage);
            Call("VMapSync");
            Assert.That(Read("vMapZoom"), Is.EqualTo(1f));
            Call("MapShowAll");
            float all = (float)Read("vMapZoom");
            Assert.That(all, Is.LessThan(.4f), "10층 구간이 한 화면");
            Call("MapPinch", new Vector2(250, 400), new Vector2(350, 400));
            Call("MapPinch", new Vector2(100, 400), new Vector2(500, 400));
            Assert.That((float)Read("vMapZoom"), Is.GreaterThan(all));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShopBuyAreaLeavesButtonColumnOut()
        {
            var area = (Rect)typeof(TurnVoyage).GetMethod("VShopBuyArea", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { 14f, 312f });
            Assert.That(area.x, Is.EqualTo(14));
            Assert.That(area.xMax, Is.EqualTo(14 + 205));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MapOverviewKeepsFloorNumbersClearOfNodes()
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            Write("run", voyage);
            Call("VMapSync");
            Call("MapShowAll");
            var label = (Rect)Call("MapFloorLabelRect", Voyage.SectionFloors);
            var column = (Vector2)Call("MapToView", new Vector2(300 - 186, 0));
            var size = (float)typeof(TurnVoyage).GetProperty("MapNodeSize", Hidden).GetValue(runner);
            Assert.That(label.xMax, Is.LessThan(column.x - size / 2));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BoardDimsOnlyDuringEnemyAction()
        {
            yield return SailAndSettle();
            PropertyInfo dimmed = typeof(TurnVoyage).GetProperty("FightBoardDimmed", Hidden);
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(dimmed.GetValue(runner), Is.False, "아군 교환·낙하 중에는 판을 가리지 않는다");
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.EnemyAction, Text = "공격" });
            Assert.That(dimmed.GetValue(runner), Is.True);
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.EnemyEnd });
            Assert.That(dimmed.GetValue(runner), Is.False);
        }

        [UnityTest]
        public IEnumerator MapPreviewCannotDiscardPotion()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            yield return WaitForPlayback();
            Run.Potions[0] = 0;
            Call("VPrevious");
            int transaction = Run.TransactionId;
            Call("VDiscard", 0);
            Assert.That(Run.Potions[0], Is.EqualTo(0));
            Assert.That(Run.TransactionId, Is.EqualTo(transaction));
        }

        private static void ExpectTimeLog(int restored) =>
            LogAssert.Expect(LogType.Log, new Regex($@"^\[TurnFight\] .* restored={restored}$"));

        [UnityTest]
        public IEnumerator RestoredFightIsMarkedInTimeLog()
        {
            yield return SailAndSettle();
            ExpectTimeLog(0);
            Call("ReportFightTime");

            // 앱 이탈은 일시정지만 걸고 누계와 표시를 유지한다.
            Write("paused", false);
            Write("fightClock", 12.5f);
            Send("OnApplicationFocus", false);
            Assert.That(Read("fightClock"), Is.EqualTo(12.5f));
            ExpectTimeLog(0);
            Call("ReportFightTime");

            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            ExpectTimeLog(1);
            Call("ReportFightTime");

            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            ExpectTimeLog(1);
            Call("ReportFightTime");

            // 복원 표시는 다음 새 전투로 넘어가지 않는다.
            Call("BeginBattle");
            ExpectTimeLog(0);
            Call("ReportFightTime");
        }

        [UnityTest]
        public IEnumerator ResumedFightIsMarkedInTimeLog()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            yield return WaitForPlayback();
            Call("VPrevious");
            Assert.That(Battle, Is.Null);
            Call("ResumeSavedFight");
            Assert.That(Battle, Is.Not.Null);
            ExpectTimeLog(1);
            Call("ReportFightTime");
        }

        // 아래 상태 띠 검사도 설정과 단언 사이에 프레임을 넘기지 않는다. VLayout이 FightExtraHeight를 다시 쓴다.
        private static readonly float[] ExtraHeights = { 0f, 133f };
        private static readonly float[] MarginColumns = { -37.5f, -0.1f, 600f, 637.5f };

        private void SetExtraHeight(float value) =>
            typeof(TurnVoyage).GetProperty("FightExtraHeight", Hidden).SetValue(runner, value);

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
                    TapStrip(x, 330 + extra);
                    Assert.That(Popup, Is.EqualTo("None"), $"여백 x={x}, E={extra}");
                    Assert.That(Read("fightChosen"), Is.EqualTo(0), "고른 룬을 유지한다");
                }
            }
            for (int i = 0; i < 5; i++)
            {
                TapStrip(-37.5f, 330 + 133);
                Assert.That(Popup, Is.EqualTo("None"), "여백 연속 탭");
            }
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
            Assert.That(PlayerPrefs.GetString(testKey + "0"), Is.EqualTo(first));
            Assert.That(PlayerPrefs.GetString(testKey + "1"), Is.EqualTo(second));

            TapStrip(300, 330 + 133);
            Assert.That(Popup, Is.EqualTo("Status"), "띠 안은 한 번에 열린다");
            var close = (Rect)typeof(TurnVoyage).GetProperty("FightDialogClose", Hidden).GetValue(runner);
            Send("HandleFightTap", close.center);
            Assert.That(Popup, Is.EqualTo("None"), "한 번에 닫힌다");
        }

        [UnityTest]
        public IEnumerator StatusStripKeepsItsEdges()
        {
            yield return SailAndSettle();
            foreach (float extra in ExtraHeights)
            {
                SetExtraHeight(extra);
                foreach (float x in new[] { 0f, 300f, 599.9f })
                {
                    TapStrip(x, 330 + extra);
                    Assert.That(Popup, Is.EqualTo("Status"), $"띠 안 x={x}, E={extra}");
                }
                TapStrip(300, 304 + extra);
                Assert.That(Popup, Is.EqualTo("Status"), $"위 경계 포함, E={extra}");
                TapStrip(300, 303.9f + extra);
                Assert.That(Popup, Is.Not.EqualTo("Status"), $"위 경계 밖, E={extra}");
                TapStrip(300, 358 + extra);
                Assert.That(Popup, Is.Not.EqualTo("Status"), $"아래 경계 제외, E={extra}");

                ResetStripTap();
                Assert.That(Call("FightHoverArea", new Vector2(300, 330 + extra)),
                    Is.EqualTo(new Rect(0, 304 + extra, 600, 54)));
                Assert.That(Call("FightHoverArea", new Vector2(-0.1f, 330 + extra)), Is.Null);
                Assert.That(Call("FightHoverArea", new Vector2(600, 330 + extra)), Is.Null);

                TapStrip(60, 408 + extra);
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
            TapStrip(-37.5f, 330);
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
                TapStrip(x, 330);
                Assert.That(Popup, Is.EqualTo("None"), $"복원 뒤 여백 x={x}");
            }
            TapStrip(300, 330);
            Assert.That(Popup, Is.EqualTo("Status"));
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
                TapStrip(60, 408);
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
            TapStrip(300, 330);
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
                    Send("HandleFightTap", new Vector2(60, 408));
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

        // 아래는 튜토리얼과 1회 안내 검사다.
        [UnityTest]
        public IEnumerator NewRecordKeepsItsStarterElement()
        {
            int roll = Run.StarterRoll;
            Assert.That(roll, Is.InRange(1, 5));
            for (int i = 0; i < 3; i++)
            {
                yield return LoadScene();
                Assert.That(Run.StarterRoll, Is.EqualTo(roll), "다시 열어도 새로 정하지 않는다");
                Assert.That(Read("vReadOnly"), Is.False, "뽑은 속성의 기록을 읽을 수 있다");
            }
            for (int i = 0; i < 5; i++)
            {
                var element = (Realtime.Element)i;
                Assert.That(Run.Known(2, element), Is.EqualTo(element == Run.StarterElement), "등록 " + element);
            }
            yield return SailAndSettle();
            Assert.That(Run.Weapons[0].Element, Is.EqualTo(Run.StarterElement));
            Assert.That(Battle.Weapons[0].Element, Is.EqualTo(Run.StarterElement));
        }

        [UnityTest]
        public IEnumerator FirstMainCardsHideButtonsUntilAllRead()
        {
            Show("Main");
            int cards = StoryBook.Lines("port.card").Length;
            for (int i = 0; i < cards; i++)
            {
                yield return WaitForButton(t => t == "안내카드");
                Assert.That(Actions.Count, Is.EqualTo(1), "카드 아래의 버튼은 눌리지 않는다");
                Assert.That(Run.Seen(StoryTip.Port), Is.False);
                Press(t => t == "안내카드");
                AssertJustLocked();
            }
            Assert.That(Run.Seen(StoryTip.Port), Is.True);
            yield return WaitForButton(t => t == "첫 항해 시작");
            Assert.That(Actions.Exists(a => a.title == "안내카드"), Is.False);

            yield return LoadScene();
            Assert.That(Run.Seen(StoryTip.Port), Is.True, "다시 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator GuidedSwapOutsideHintExplainsAndCostsNothing()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            string model = JsonUtility.ToJson(Battle);
            int size = Battle.Size;
            int other = 0;
            while (other % size == size - 1 || (other == Battle.HintA && other + 1 == Battle.HintB) ||
                (other == Battle.HintB && other + 1 == Battle.HintA))
            {
                other++;
            }
            Call("FightSwap", other, other + 1);
            Assert.That(Read("fightNotice"), Is.EqualTo(StoryBook.Line("fight.hintOnly")));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
        }

        [UnityTest]
        public IEnumerator TipIsSavedOnNextInputButNotOnPause()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            Assert.That(Read("run"), Is.SameAs(voyage));
            Send("OnApplicationPause", true);
            Assert.That(voyage.Seen(StoryTip.Shop), Is.False, "일시정지는 본 것으로 치지 않는다");
            int transaction = voyage.TransactionId;
            Invoke("VNoteTip");
            Assert.That(voyage.Seen(StoryTip.Shop), Is.True);
            Assert.That(voyage.TransactionId, Is.EqualTo(transaction));

            yield return LoadScene();
            Assert.That(Run.Seen(StoryTip.Shop), Is.True);
            Assert.That(Run.Seen(StoryTip.Rest), Is.False);
        }

        [UnityTest]
        public IEnumerator TipIsNotRecordedFromAnotherPage()
        {
            Voyage voyage = UseVoyage(true);
            Show("Supplies");
            Invoke("VNoteTip");
            Assert.That(voyage.SeenTips, Is.EqualTo(0));
            yield return null;
        }

        // 아래는 화면 전환 직후의 입력 잠금 검사다. vTapLock은 직접 넣지 않고 실제 동작이 걸게 한다.
        private const float TapGuard = .35f;

        private float LockLeft => (float)Read("vTapLock") - (float)Read("vClock");

        private List<(Rect area, string title, Action invoke)> Actions =>
            (List<(Rect area, string title, Action invoke)>)Read("vActions");

        private void Show(string page) =>
            Send("Go", Enum.Parse(typeof(TurnVoyage).GetField("leaf", Hidden).FieldType, page));

        // 버튼 목록은 화면을 그릴 때 만들어지므로 나타날 때까지 프레임을 넘긴다.
        private IEnumerator WaitForButton(Predicate<string> title)
        {
            float limit = Time.realtimeSinceStartup + 10;
            while (!Actions.Exists(a => title(a.title)))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "버튼이 그려지지 않음");
                yield return null;
            }
        }

        // 누른 직후 프레임을 넘기지 않고 단언해야 남은 잠금 시간이 그대로다.
        private Rect Press(Predicate<string> title)
        {
            var button = Actions.Find(a => title(a.title));
            button.invoke();
            return button.area;
        }

        private void AssertJustLocked() => Assert.That(LockLeft, Is.EqualTo(TapGuard).Within(0.001f));

        private Voyage UseVoyage(bool shop)
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            if (shop)
            {
                voyage.Routes = new[] { StopKind.Shop };
                Assert.That(voyage.Enter(0), Is.True);
                voyage.Gold = 1000;
            }
            Write("run", voyage);
            return voyage;
        }

        [UnityTest]
        public IEnumerator SettleAskLocksBeforeOverlappingConfirm()
        {
            UseVoyage(false);
            Show("Continue");
            yield return WaitForButton(t => t == "항해 종료 후 정산");
            string model = JsonUtility.ToJson(Run);
            Rect ask = Press(t => t == "항해 종료 후 정산");
            Assert.That(Leaf, Is.EqualTo("ConfirmExit"));
            AssertJustLocked();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model));

            // 잠금이 필요한 전제: 다음 화면의 확정 버튼이 같은 자리에 겹친다.
            yield return WaitForButton(t => t == "정산 확정");
            Assert.That(Actions.Find(a => a.title == "정산 확정").area.Overlaps(ask), Is.True);
        }

        [UnityTest]
        public IEnumerator SettleConfirmLocksResultScreen()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Gold = 100;
            int coins = voyage.Coins + voyage.Conversion(false) + voyage.Performance;
            Show("ConfirmExit");
            yield return WaitForButton(t => t == "정산 확정");
            Press(t => t == "정산 확정");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.Coins, Is.EqualTo(coins));
            Assert.That(Run.Settle(false), Is.False, "정산은 한 번만 반영한다");
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator LeavingShopLocksNextScreen()
        {
            UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "상점 나가기");
            Press(t => t == "상점 나가기");
            Assert.That(Run.Phase, Is.Not.EqualTo(VoyagePhase.Shop));
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator EnteringRouteLocksNextScreen()
        {
            UseVoyage(false);
            Show("Main");
            yield return WaitForButton(t => t.EndsWith(" 진입"));
            Press(t => t.EndsWith(" 진입"));
            Assert.That(Run.Phase, Is.Not.EqualTo(VoyagePhase.Map));
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator ShopInfoPopupBlocksShopUntilClosed()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "상품1");
            var behind = new List<Vector2>();
            foreach (var action in Actions)
            {
                if (action.title is "상품1" or "잠금" or "상점 나가기" or "소모품" or "메뉴")
                {
                    behind.Add(action.area.center);
                }
            }
            Press(t => t == "정보");
            AssertJustLocked();
            Assert.That(Leaf, Is.EqualTo("Main"), "같은 화면 위에 연다");
            yield return WaitForButton(t => t == "×");
            Assert.That(Actions.Count, Is.EqualTo(2), "닫기와 구매만 누를 수 있다");
            Rect close = Actions.Find(a => a.title == "×").area;
            Assert.That(Mathf.Min(close.width, close.height), Is.GreaterThanOrEqualTo(60));
            // 팝업의 구매 버튼과 겹치는 자리는 뒤 화면 확인에서 뺀다.
            behind.RemoveAll(point => Actions.Exists(a => a.area.Contains(point)));
            Assert.That(behind.Count, Is.GreaterThan(3));
            string model = JsonUtility.ToJson(voyage);

            foreach (Vector2 point in behind)
            {
                Assert.That(Call("VHoverArea", point), Is.Null, "뒤 화면 호버");
                MenuTap(point);
            }
            MenuTap(new Vector2(5, 5));

            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Read("vInfo"), Is.Not.Null, "딤을 눌러도 닫히지 않는다");

            MenuTap(close.center);
            Assert.That(Read("vInfo"), Is.Null);
            AssertJustLocked();
            string stored = Stored();
            Vector2 under = behind[0];
            Pointer2(true, false, under);
            Pointer2(false, true, under);
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model), "닫은 직후의 연타");
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator BackClosesInfoPopupOnly()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "정보");
            Press(t => t == "정보");
            Assert.That(voyage.Seen(StoryTip.Shop), Is.False);
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(voyage.Seen(StoryTip.Shop), Is.False, "팝업에 가린 안내는 본 것으로 치지 않는다");
            Assert.That(Read("vInfo"), Is.Null);
            Assert.That(Leaf, Is.EqualTo("Main"), "이어하기 창을 열지 않는다");
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator BuyingFromInfoPopupClosesIt()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "정보");
            Press(t => t == "정보");
            yield return WaitForButton(t => t.StartsWith("구매"));
            Press(t => t.StartsWith("구매"));
            Assert.That(voyage.Stock[0].Sold || voyage.Phase == VoyagePhase.Claim, Is.True);
            Assert.That(Read("vInfo"), Is.Null);
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator ScreenOrPhaseChangeDropsInfoPopup()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "정보");
            Press(t => t == "정보");
            Show("Supplies");
            Assert.That(Read("vInfo"), Is.Null);

            Show("Main");
            yield return WaitForButton(t => t == "정보");
            Press(t => t == "정보");
            Assert.That(voyage.LeaveShop(), Is.True);
            yield return null;
            yield return null;
            Assert.That(Read("vInfo"), Is.Null);
        }

        [UnityTest]
        public IEnumerator RewardPicturesOpenInfoAndRestOfRowSelects()
        {
            Voyage voyage = UseVoyage(false);
            var pack = new RewardPack { Gold = 40, Coins = 5 };
            pack.Items.Add(new Product { Kind = ProductKind.Weapon, Code = 2 });
            pack.Items.Add(new Product { Kind = ProductKind.Potion });
            pack.Relics.AddRange(new[] { 0, 1, 2 });
            voyage.Packs.Add(pack);
            voyage.Phase = VoyagePhase.Reward;
            Show("Main");
            yield return WaitForButton(t => t == "묶음0");
            Rect row = Actions.Find(a => a.title == "묶음0").area;
            List<Rect> pictures = Actions.FindAll(a => a.title.StartsWith("아이템") || a.title.StartsWith("후보"))
                .ConvertAll(a => a.area);
            Assert.That(pictures.Count, Is.EqualTo(5));
            for (int i = 0; i < pictures.Count; i++)
            {
                Assert.That(row.Contains(pictures[i].min) && row.Contains(pictures[i].max), Is.True, $"그림 {i} 잘림");
                for (int j = i + 1; j < pictures.Count; j++)
                {
                    Assert.That(pictures[i].Overlaps(pictures[j]), Is.False, $"그림 {i}, {j} 겹침");
                }
            }

            Write("vTapLock", 0f);
            MenuTap(pictures[0].center);
            Assert.That(Read("vInfo"), Is.Not.Null);
            Assert.That(Read("vPack"), Is.EqualTo(-1), "그림은 묶음을 고르지 않는다");
            yield return WaitForButton(t => t == "×");
            Assert.That(Actions.Count, Is.EqualTo(1), "구매 버튼이 없다");
            Press(t => t == "×");

            yield return WaitForButton(t => t == "묶음0");
            Write("vTapLock", 0f);
            MenuTap(new Vector2(row.x + 30, row.y + 20));
            Assert.That(Read("vPack"), Is.EqualTo(0));
            Assert.That(Read("vInfo"), Is.Null);
        }

        [UnityTest]
        public IEnumerator PayoutAndBagPicturesOpenInfo()
        {
            Voyage voyage = UseVoyage(false);
            var potion = new Product { Kind = ProductKind.Potion, Code = 1 };
            typeof(TurnVoyage).GetMethod("VAddPayout", Hidden)
                .Invoke(runner, new object[] { "획득", Texture2D.whiteTexture, potion });
            Show("Payout");
            yield return WaitForButton(t => t == "지급0");
            Press(t => t == "지급0");
            yield return WaitForButton(t => t == "×");
            Assert.That(Actions.Count, Is.EqualTo(1));
            Press(t => t == "×");
            Assert.That(Leaf, Is.EqualTo("Payout"));

            voyage.Potions[0] = 0;
            Show("Supplies");
            yield return WaitForButton(t => t == "가방0");
            string model = JsonUtility.ToJson(voyage);
            Write("vArmed", 0);
            Press(t => t == "가방0");
            Assert.That(Read("vArmed"), Is.EqualTo(-1), "폐기 확정 대기 해제");
            yield return WaitForButton(t => t == "×");
            Assert.That(Actions.Count, Is.EqualTo(1));
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
        }

        [UnityTest]
        public IEnumerator VolumeSliderFollowsDragAndSavesOnRelease()
        {
            UseVoyage(false);
            Call("VShowSettings");
            Rect bar = StaticRect("VVolumeArea");
            Write("vTapLock", 0f);

            Pointer2(true, false, bar.center);
            Assert.That(Read("vVolume"), Is.EqualTo(50));
            Pointer2(false, false, new Vector2(900, 40));
            Assert.That(Read("vVolume"), Is.EqualTo(100), "막대를 벗어나도 따라간다");
            Assert.That(PlayerPrefs.GetInt(testKey + "Volume", -1), Is.EqualTo(-1), "떼기 전에는 저장하지 않는다");
            Pointer2(false, true, new Vector2(-50, 900));
            Assert.That(Read("vVolume"), Is.EqualTo(0));
            Assert.That(PlayerPrefs.GetInt(testKey + "Volume", -1), Is.EqualTo(0));

            yield return LoadScene();
            Assert.That(Read("vVolume"), Is.EqualTo(0));

            Call("VShowSettings");
            Write("vSoundOff", true);
            Write("vTapLock", 0f);
            Pointer2(true, false, bar.center);
            Pointer2(false, true, bar.center);
            Assert.That(Read("vVolume"), Is.EqualTo(0), "효과음이 꺼지면 움직이지 않는다");
        }

        [UnityTest]
        public IEnumerator SettingsHaveNoFightSpeed()
        {
            UseVoyage(false);
            Call("VShowSettings");
            yield return WaitForButton(t => t.StartsWith("진동"));
            Assert.That(Actions.Exists(a => a.title.StartsWith("×")), Is.False);
        }

        [UnityTest]
        public IEnumerator VibrationFollowsOnlyRealPlayerDamage()
        {
            EnterFight();
            int Buzzes() => (int)Read("vBuzzes");
            void Play(TurnEventKind kind, int value)
            {
                Later(1);
                Send("BeginFightEvent", new TurnEvent { Kind = kind, Value = value, Text = "" });
            }
            foreach (TurnEventKind kind in new[] { TurnEventKind.Damage, TurnEventKind.Counter, TurnEventKind.Thorns,
                TurnEventKind.Blast, TurnEventKind.Fixed })
            {
                int before = Buzzes();
                Play(kind, 3);
                Assert.That(Buzzes(), Is.EqualTo(before + 1), kind.ToString());
                Play(kind, 0);
                Assert.That(Buzzes(), Is.EqualTo(before + 1), "방어도로 막음");
            }
            int count = Buzzes();
            Play(TurnEventKind.Absorb, 4);
            Assert.That(Buzzes(), Is.EqualTo(count));

            Play(TurnEventKind.Damage, 3);
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.Damage, Value = 3, Text = "" });
            Assert.That(Buzzes(), Is.EqualTo(count + 1), "최소 간격");

            Send("VSetVibrate", false);
            Play(TurnEventKind.Damage, 3);
            Assert.That(Buzzes(), Is.EqualTo(count + 1));
            // 적 정보가 없는 시험용 사건이 다음 프레임에 그려지지 않게 치운다.
            Write("fightEvent", null);
            yield return LoadScene();
            Assert.That(Read("vVibrate"), Is.False);
        }

        [UnityTest]
        public IEnumerator VibrationFollowsEnemyAttack()
        {
            EnterFight();
            bool hit = false;
            for (int turn = 0; turn < 8 && !hit; turn++)
            {
                Battle.Armor = 0;
                int hp = Battle.Hp;
                int before = (int)Read("vBuzzes");
                Call("FightEndTurn");
                yield return WaitForPlayback();
                hit = Battle.Hp < hp;
                Assert.That((int)Read("vBuzzes") > before, Is.EqualTo(hit), $"{turn + 1}번째 적 차례");
            }
            Assert.That(hit, Is.True, "적의 공격이 한 번은 닿아야 한다");
        }

        private void Pointer2(bool down, bool up, Vector2 point) =>
            typeof(TurnVoyage).GetMethod("VPointer", Hidden).Invoke(runner, new object[] { down, up, point });

        private void MenuTap(Vector2 point)
        {
            Write("vTapLock", 0f);
            Pointer2(true, false, point);
            Pointer2(false, true, point);
        }

        [UnityTest]
        public IEnumerator ChoosingDifficultyLocksDeparture()
        {
            Write("run", new Voyage { TutorialDone = true });
            Show("Collection");
            yield return WaitForButton(t => t == "난이도 선택");
            Press(t => t == "난이도 선택");
            Assert.That(Leaf, Is.EqualTo("Difficulty"));
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator PressDuringLockExtendsIt()
        {
            // 구매 직후 잠금으로 시작해 연장 여부만 확인한다.
            UseVoyage(true);
            Call("VBuy", 4);
            float end = (float)Read("vTapLock");
            Assert.That(Call("VTapLocked", false), Is.True);
            Assert.That(Read("vTapLock"), Is.EqualTo(end), "누르지 않으면 연장하지 않는다");

            for (int i = 1; i <= 5; i++)
            {
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(Call("VTapLocked", true), Is.True, $"{i}번째 누름");
                AssertJustLocked();
            }

            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(Call("VTapLocked", false), Is.False, "쉬면 풀린다");
        }

        [UnityTest]
        public IEnumerator MapOffersRestBeforeBoss()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = 9;
            voyage.Routes = new[] { StopKind.Boss };
            // 휴식 줄은 층이 아니며 9층과 10층 사이에 한 줄을 차지한다.
            float boss = (float)Call("MapFloorY", 10);
            float ninth = (float)Call("MapFloorY", 9);
            Assert.That(ninth - boss, Is.EqualTo(340f).Within(0.001f));
            Assert.That((float)Call("MapFloorY", 8) - ninth, Is.EqualTo(170f).Within(0.001f));

            Show("Main");
            yield return WaitForButton(t => t.EndsWith(" 진입"));
            Assert.That(Actions.Exists(a => a.title == "휴식 진입"), Is.True);
            Press(t => t == "휴식 진입");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Rest));
            Assert.That(Run.Floor, Is.EqualTo(9));
        }

        [UnityTest]
        public IEnumerator ScreenChangeDropsHeldPress()
        {
            UseVoyage(false);
            Write("vHeld", true);
            Show("Continue");
            Assert.That(Read("vHeld"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InputIsIgnoredRightAfterScreenChange()
        {
            UseVoyage(false);
            Show("Continue");
            Write("vHeld", true);
            string model = JsonUtility.ToJson(Run);
            typeof(TurnVoyage).GetMethod("VHandle", Hidden).Invoke(runner, null);
            Assert.That(Read("vHeld"), Is.False);
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model));
            yield return null;
        }

        // 아래는 계정·데이터 관리 검사다. 실제 SDK 대신 가짜 공급자를 쓴다.
        private sealed class FakeAccount : IAccountServices
        {
            public bool SignedIn { get; set; }
            public bool Succeed = true;
            public bool Hold;
            public bool HoldFetch;
            public bool Twice;
            public bool Throw;
            public string Server = "";
            public int Backups;
            public int Deletes;
            public readonly List<Action> Held = new();

            private void Reply(Action reply)
            {
                if (Throw)
                {
                    throw new InvalidOperationException("user@example.com token-1234");
                }
                if (Hold)
                {
                    Held.Add(reply);
                    return;
                }
                reply();
                if (Twice)
                {
                    reply();
                }
            }

            public void SignIn(Action<bool> completed) => Reply(() =>
            {
                SignedIn = Succeed;
                completed(Succeed);
            });

            public void SignOut(Action<bool> completed) => Reply(() =>
            {
                SignedIn = !Succeed;
                completed(Succeed);
            });

            public void Backup(string record, Action<bool> completed)
            {
                Backups++;
                if (Succeed)
                {
                    Server = record;
                }
                Reply(() => completed(Succeed));
            }

            public void Fetch(Action<bool, string> completed)
            {
                if (HoldFetch)
                {
                    Held.Add(() => completed(Succeed, Server));
                    return;
                }
                Reply(() => completed(Succeed, Server));
            }

            public void DeleteAccount(Action<bool> completed)
            {
                Deletes++;
                Reply(() => completed(Succeed));
            }
        }

        private static FakeAccount UseAccount(bool signedIn)
        {
            var account = new FakeAccount { SignedIn = signedIn };
            AccountServices.Provider = account;
            return account;
        }

        private static string LocalRecord() =>
            (string)typeof(TurnVoyage).GetMethod("VLocalRecord", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);

        private IEnumerator OpenCover()
        {
            SetCoverSeen(false);
            yield return LoadScene();
            Assert.That(Read("vCover"), Is.True);
        }

        private IEnumerator Click(string title)
        {
            yield return WaitForButton(t => t == title);
            Press(t => t == title);
        }

        private bool Has(string title) => Actions.Exists(a => a.title == title);

        private IEnumerator WaitForReload(TurnVoyage old)
        {
            float limit = Time.realtimeSinceStartup + 20;
            while (old != null)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "씬을 다시 열지 않음");
                yield return null;
            }
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(runner, Is.Not.Null);
        }

        // 서버에는 보석 500, 휴대폰에는 0인 서로 다른 기록을 만든다.
        private string SplitRecords()
        {
            Run.Coins = 500;
            Invoke("SaveGame");
            string server = LocalRecord();
            Run.Coins = 0;
            Invoke("SaveGame");
            return server;
        }

        [UnityTest]
        public IEnumerator CoverWithoutProviderKeepsServerFeaturesOff()
        {
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That((string)Read("toast"), Does.Contain("연결되지 않았습니다"));
            Assert.That(Read("vCover"), Is.True);
            Assert.That(Has("안내카드"), Is.False, "화면 전체 탭으로 시작하지 않는다");

            yield return Click("데이터 관리");
            yield return WaitForButton(t => t == "이 휴대폰 기록 삭제");
            Assert.That(Has("서버에 백업") || Has("서버에서 복원") || Has("계정 삭제"), Is.False);
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Read("vAccount").ToString(), Is.EqualTo("Cover"));
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Read("vCover"), Is.True, "표지에서는 뒤로 가기에 반응하지 않는다");

            yield return Click("게스트로 시작");
            Assert.That(Read("vCover"), Is.False);
        }

        [UnityTest]
        public IEnumerator SignInBacksUpOnceWhenServerIsEmpty()
        {
            FakeAccount account = UseAccount(false);
            account.Twice = true;
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That(account.Backups, Is.EqualTo(1), "중복 응답은 한 번만 처리한다");
            Assert.That(account.Server, Is.EqualTo(LocalRecord()));
            yield return WaitForButton(t => t == "시작");
            Assert.That(Has("게스트로 시작"), Is.False);
        }

        [UnityTest]
        public IEnumerator LateReplyAfterStartingAsGuestIsIgnored()
        {
            FakeAccount account = UseAccount(false);
            account.Hold = true;
            yield return OpenCover();
            yield return Click("Google로 로그인");
            yield return Click("게스트로 시작");
            account.Hold = false;
            string stored = Stored();
            account.Held.ForEach(reply => reply());
            Assert.That(account.Backups, Is.EqualTo(0));
            Assert.That(Read("vAccount").ToString(), Is.EqualTo("Cover"));
            Assert.That(Read("vCover"), Is.False);
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator ServerRecordIsAppliedOnlyAfterTwoConfirmations()
        {
            FakeAccount account = UseAccount(true);
            account.Server = SplitRecords();
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return Click("서버 기록 적용");
            string stored = Stored();
            yield return Click("계속");
            Assert.That(Stored(), Is.EqualTo(stored), "첫 확인만으로는 바꾸지 않는다");
            Assert.That(account.Backups, Is.EqualTo(0));

            TurnVoyage old = runner;
            yield return Click("서버 기록 적용 확정");
            yield return WaitForReload(old);
            Assert.That(Run.Coins, Is.EqualTo(500));
            string kept = PlayerPrefs.GetString(testKey + "Before0") + PlayerPrefs.GetString(testKey + "Before1");
            Assert.That(kept, Does.Contain("\\\"Coins\\\":0,"), "덮기 전 기록을 남긴다");
        }

        [UnityTest]
        public IEnumerator InvalidServerRecordLeavesLocalRecord()
        {
            FakeAccount account = UseAccount(true);
            account.Server = "{broken";
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return WaitForButton(t => t == "휴대폰 기록 남기기");
            Assert.That(Has("서버 기록 적용"), Is.False);
            string stored = Stored();
            Invoke("VApplyServer");
            Assert.That(Stored(), Is.EqualTo(stored));
            Assert.That(PlayerPrefs.GetString(testKey + "Before0"), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ServerFightRecordRestoresTheSameBattle()
        {
            yield return SailAndSettle();
            Invoke("SaveGame");
            string server = LocalRecord();
            string fight = JsonUtility.ToJson(Battle);
            Call("FightSelect", 0);
            Invoke("SaveGame");

            FakeAccount account = UseAccount(true);
            account.Server = server;
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return Click("서버 기록 적용");
            yield return Click("계속");
            TurnVoyage old = runner;
            yield return Click("서버 기록 적용 확정");
            yield return WaitForReload(old);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
        }

        [UnityTest]
        public IEnumerator DeletingRecordNeedsTwoStepsAndStartsFresh()
        {
            Run.Coins = 500;
            Invoke("SaveGame");
            PlayerPrefs.SetString(testKey + "Rejected", "damaged");
            yield return OpenCover();
            string stored = Stored();
            yield return Click("데이터 관리");
            yield return Click("이 휴대폰 기록 삭제");
            yield return Click("계속");
            yield return WaitForButton(t => t == "기록 삭제 확정");
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            yield return WaitForButton(t => t == "계속");
            Assert.That(Stored(), Is.EqualTo(stored), "뒤로 가면 한 단계 위이고 지우지 않는다");

            yield return Click("계속");
            TurnVoyage old = runner;
            yield return Click("기록 삭제 확정");
            yield return WaitForReload(old);
            Assert.That(Run.Coins, Is.EqualTo(0));
            Assert.That(Run.StarterRoll, Is.InRange(1, 5));
            Assert.That(Read("vCover"), Is.True);
            Assert.That(PlayerPrefs.HasKey(testKey + "Rejected"), Is.False);
        }

        [UnityTest]
        public IEnumerator DeletingAccountKeepsLocalRecord()
        {
            FakeAccount account = UseAccount(true);
            yield return OpenCover();
            string stored = Stored();
            yield return Click("데이터 관리");
            yield return Click("계정 삭제");
            yield return Click("계속");
            Assert.That(account.Deletes, Is.EqualTo(0));
            yield return Click("계정 삭제 확정");
            Assert.That(account.Deletes, Is.EqualTo(1));
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator DamagedRecordIsNeverBackedUp()
        {
            PlayerPrefs.SetString(testKey + "0", "damaged-0");
            PlayerPrefs.SetString(testKey + "1", "damaged-1");
            FakeAccount account = UseAccount(false);
            yield return OpenCover();
            string stored = Stored();
            yield return Click("Google로 로그인");
            yield return Click("데이터 관리");
            yield return WaitForButton(t => t == "로그아웃");
            Assert.That(Has("서버에 백업"), Is.False);
            Assert.That(account.Backups, Is.EqualTo(0));
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator SigningInAgainAsksBeforeUploading()
        {
            FakeAccount account = UseAccount(false);
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That(account.Backups, Is.EqualTo(1));
            yield return Click("데이터 관리");
            yield return Click("로그아웃");
            // 다른 계정은 서버가 비어 있다.
            account.Server = "";
            yield return Click("Google로 로그인");
            yield return WaitForButton(t => t == "휴대폰 기록 남기기");
            Assert.That(account.Backups, Is.EqualTo(1), "묻기 전에는 올리지 않는다");
            Assert.That(Has("서버 기록 적용"), Is.False);
        }

        [UnityTest]
        public IEnumerator ServerChangedDuringConfirmIsNotOverwritten()
        {
            FakeAccount account = UseAccount(true);
            account.Server = SplitRecords();
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에 백업");
            yield return Click("휴대폰 기록 남기기");
            yield return Click("계속");
            account.Server = "changed";
            yield return Click("서버에 올리기 확정");
            Assert.That(account.Backups, Is.EqualTo(0));
            Assert.That(account.Server, Is.EqualTo("changed"));
        }

        [UnityTest]
        public IEnumerator ProviderFailureLogsNoAccountText()
        {
            FakeAccount account = UseAccount(false);
            account.Throw = true;
            yield return OpenCover();
            string stored = Stored();
            LogAssert.Expect(LogType.Warning, "계정 요청 실패 InvalidOperationException");
            yield return Click("Google로 로그인");
            Assert.That((string)Read("toast"), Does.Contain("실패"));
            Assert.That(Read("vPending"), Is.EqualTo(0));
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        // 아래는 전투 밖 뒤로 가기 검사다. 화면 전환 직후에는 잠금이 걸리므로 목적지 검사는 VBack을 직접 부른다.
        // Call은 paused를 덮어쓰므로 쓰지 않는다.
        private void Invoke(string method) => typeof(TurnVoyage).GetMethod(method, Hidden).Invoke(runner, null);

        private string Stored() =>
            PlayerPrefs.GetString(testKey + "0") + "\n" + PlayerPrefs.GetString(testKey + "1");

        private void BackUnlocked()
        {
            Write("vTapLock", 0f);
            Invoke("VBack");
        }

        private void AssertBackMoves(string from, string to)
        {
            Show(from);
            string model = JsonUtility.ToJson(Run);
            string stored = Stored();
            BackUnlocked();
            Assert.That(Leaf, Is.EqualTo(to), from);
            AssertJustLocked();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model), from);
            Assert.That(Stored(), Is.EqualTo(stored), from);
        }

        private void AssertBackIgnored(string page)
        {
            foreach (bool paused in new[] { true, false })
            {
                Show(page);
                Write("paused", paused);
                Write("vTapLock", 0f);
                string model = JsonUtility.ToJson(Run);
                string fight = Battle == null ? "" : JsonUtility.ToJson(Battle);
                string stored = Stored();
                Invoke("VBack");
                string label = $"{page}, {Run.Phase}, paused={paused}";
                Assert.That(Leaf, Is.EqualTo(page), label);
                Assert.That(Read("paused"), Is.EqualTo(paused), label);
                Assert.That(Read("vTapLock"), Is.EqualTo(0f), label);
                Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model), label);
                Assert.That(Battle == null ? "" : JsonUtility.ToJson(Battle), Is.EqualTo(fight), label);
                Assert.That(Stored(), Is.EqualTo(stored), label);
            }
        }

        [UnityTest]
        public IEnumerator BackMovesToParentWithoutModelChange()
        {
            UseVoyage(false);
            Invoke("SaveGame");
            foreach (string page in new[] { "Collection", "Tutorial", "Outfit", "Relics", "Supplies", "Settings" })
            {
                AssertBackMoves(page, "Main");
            }
            AssertBackMoves("Difficulty", "Collection");
            AssertBackMoves("ConfirmGear", "Outfit");
            AssertBackMoves("Locker", "Outfit");
            AssertBackMoves("Recycle", "Locker");
            AssertBackMoves("ConfirmExit", "Continue");
            AssertBackMoves("AfterFirst", "Continue");
            Show("Continue");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackFromVoyagePhasesOpensLog()
        {
            Voyage voyage = UseVoyage(false);
            var reward = new RewardPack();
            reward.Items.Add(new Product { Kind = ProductKind.Potion });
            voyage.Packs.Add(reward);
            voyage.Selected = 0;
            Invoke("SaveGame");
            VoyagePhase[] phases =
            {
                VoyagePhase.Map, VoyagePhase.Rest, VoyagePhase.Event, VoyagePhase.Reward, VoyagePhase.Relic,
                VoyagePhase.Shop, VoyagePhase.FirstChoice, VoyagePhase.Carry, VoyagePhase.Claim
            };
            foreach (VoyagePhase phase in phases)
            {
                voyage.Phase = phase;
                AssertBackMoves("Main", "Continue");
            }

            voyage.Phase = VoyagePhase.Map;
            Write("vMapPreview", true);
            AssertBackMoves("Main", "Continue");
            Assert.That(Read("vMapPreview"), Is.True);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackFromLogWithoutFightResumes()
        {
            UseVoyage(false);
            Show("Continue");
            Write("paused", true);
            BackUnlocked();
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Read("paused"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackDoesNothingWhereOnlyProgressRemains()
        {
            Write("run", new Voyage { TutorialDone = true });
            Invoke("SaveGame");
            AssertBackIgnored("Main");

            Voyage voyage = UseVoyage(false);
            AssertBackIgnored("Home");
            AssertBackIgnored("Payout");
            Assert.That(voyage.Settle(false), Is.True);
            AssertBackIgnored("Main");
            AssertBackIgnored("Payout");
            Show("Main");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackNeverResumesSuspendedFight()
        {
            yield return SailAndSettle();
            Call("SuspendFight");
            AssertBackIgnored("Continue");

            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            AssertBackIgnored("Continue");
        }

        [UnityTest]
        public IEnumerator BackKeepsDamagedRecord()
        {
            PlayerPrefs.SetString(testKey + "0", "damaged-0");
            PlayerPrefs.SetString(testKey + "1", "damaged-1");
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.True);
            string stored = Stored();
            AssertBackIgnored("Main");
            AssertBackMoves("Tutorial", "Main");
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        private Voyage FullBagShop()
        {
            Voyage voyage = UseVoyage(true);
            while (voyage.Weapons.Count < 6)
            {
                voyage.Weapons.Add(new VoyageWeapon { Code = 2, Element = Realtime.Element.Fire });
            }
            for (int i = 0; i < voyage.Potions.Length; i++)
            {
                voyage.Potions[i] = 0;
            }
            return voyage;
        }

        private static Voyage Copy(Voyage source) => JsonUtility.FromJson<Voyage>(JsonUtility.ToJson(source));

        [UnityTest]
        public IEnumerator BackCancelsPurchaseClaim()
        {
            // 상점의 보장 칸: 0 무기, 2 장비, 4 포션.
            foreach (int slot in new[] { 0, 2, 4 })
            {
                Voyage voyage = FullBagShop();
                Show("Main");
                Send("VBuy", slot);
                Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Claim), $"칸 {slot}");
                Assert.That(voyage.Buying, Is.EqualTo(slot));

                Voyage expected = Copy(voyage);
                expected.Buying = -1;
                expected.Phase = VoyagePhase.Shop;
                expected.TransactionId++;
                BackUnlocked();
                Assert.That(Leaf, Is.EqualTo("Main"), $"칸 {slot}");
                AssertJustLocked();
                Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(JsonUtility.ToJson(expected)), $"칸 {slot}");
                Assert.That(Run.Stock[slot].Sold, Is.False);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackCancelsPurchaseAfterReconnecting()
        {
            FullBagShop();
            Send("VBuy", 4);
            int gold = Run.Gold;

            yield return LoadScene();
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Claim));
            Assert.That(Leaf, Is.EqualTo("Continue"));
            BackUnlocked();
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Claim));
            BackUnlocked();
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Shop));
            Assert.That(Run.Buying, Is.EqualTo(-1));
            Assert.That(Run.Gold, Is.EqualTo(gold));
            Assert.That(Run.Stock[4].Sold, Is.False);
        }

        private void AssertBackCancelsAd()
        {
            Assert.That(Run.BeginAd(), Is.Not.EqualTo(0));
            Show("Ad");
            Voyage expected = Copy(Run);
            expected.PendingAd = 0;
            expected.TransactionId++;
            BackUnlocked();
            Assert.That(Leaf, Is.EqualTo("Main"), Run.Phase.ToString());
            AssertJustLocked();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(JsonUtility.ToJson(expected)), Run.Phase.ToString());
        }

        [UnityTest]
        public IEnumerator BackCancelsAdWithoutSpendingIt()
        {
            UseVoyage(true);
            AssertBackCancelsAd();

            Voyage voyage = UseVoyage(false);
            voyage.Routes = new[] { StopKind.Normal };
            Assert.That(voyage.Enter(0), Is.True);
            Assert.That(voyage.Win(), Is.True);
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Reward));
            AssertBackCancelsAd();
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackDropsPendingDiscard()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Potions[0] = 0;
            Show("Supplies");
            Write("vArmed", 0);
            BackUnlocked();
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Read("vArmed"), Is.EqualTo(-1));
            Assert.That(voyage.Potions[0], Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackIsIgnoredWhileLocked()
        {
            UseVoyage(false);
            Show("Main");
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Main"), "전환 직후의 지도");

            Show("Collection");
            Write("vHeld", true);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Collection"));
            Assert.That(Read("vHeld"), Is.False);

            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(LockLeft, Is.LessThan(TapGuard));
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Collection"));
            AssertJustLocked();

            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Main"), "잠금이 풀리면 이동한다");
        }

        private static int ActiveListeners() => Array.FindAll(Resources.FindObjectsOfTypeAll<AudioListener>(),
            listener => listener.isActiveAndEnabled && listener.gameObject.scene == SceneManager.GetActiveScene())
            .Length;

        [UnityTest]
        public IEnumerator EachSceneHasExactlyOneAudioListener()
        {
            Assert.That(ActiveListeners(), Is.EqualTo(1), "TurnVoyage");
            Call("OpenDeck");
            yield return WaitForScene("GyuruDeck");
            Assert.That(ActiveListeners(), Is.EqualTo(1), "GyuruDeck");
            DeckCall(UnityEngine.Object.FindAnyObjectByType<GyuruDeck>(), "CloseDeck");
            yield return WaitForScene("TurnVoyage");
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(ActiveListeners(), Is.EqualTo(1), "TurnVoyage 재진입");
        }

        [UnityTest]
        public IEnumerator RejectedSlotIsKeptBeforeNextSaveOverwritesIt()
        {
            Invoke("SaveGame");
            Invoke("SaveGame");
            PlayerPrefs.SetString(testKey + "1", "damaged-newest");

            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.False, "진행은 막지 않는다");
            Invoke("SaveGame");
            Invoke("SaveGame");

            Assert.That(PlayerPrefs.GetString(testKey + "Rejected"), Is.EqualTo("damaged-newest"));
            Assert.That(Stored(), Does.Not.Contain("damaged-newest"));
        }

        [UnityTest]
        public IEnumerator StartingBeforeServerCheckKeepsFirstLink()
        {
            FakeAccount account = UseAccount(false);
            account.HoldFetch = true;
            yield return OpenCover();
            yield return Click("Google로 로그인");
            yield return Click("시작");
            account.Held.ForEach(reply => reply());
            Assert.That(PlayerPrefs.HasKey(testKey + "Linked"), Is.False);
            Assert.That(account.Backups, Is.EqualTo(0));

            account.HoldFetch = false;
            account.SignedIn = false;
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That(account.Backups, Is.EqualTo(1), "다시 첫 연결로 처리한다");
            Assert.That(PlayerPrefs.HasKey(testKey + "Linked"), Is.True);
        }

        [UnityTest]
        public IEnumerator MissingStoryLinesShowNoTipAndStayUnseen()
        {
            FieldInfo lines = typeof(StoryBook).GetField("lines", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo tip = typeof(TurnVoyage).GetMethod("VTip", Hidden);
            UseVoyage(true);
            Show("Main");
            try
            {
                lines.SetValue(null, new Dictionary<string, string[]>());
                Assert.That(tip.Invoke(runner, null), Is.Null);
                Invoke("VNoteTip");
                Assert.That(Run.Seen(StoryTip.Shop), Is.False);
            }
            finally
            {
                lines.SetValue(null, null);
            }
            Assert.That(tip.Invoke(runner, null), Is.EqualTo(StoryTip.Shop));
            yield return null;
        }

        private static readonly float[] LayoutHeights = { 0f, 70f, 140f };

        private Rect RectOf(string method, params object[] args) =>
            (Rect)typeof(TurnVoyage).GetMethod(method, Hidden).Invoke(runner, args);

        private static Rect StaticRect(string field) =>
            (Rect)typeof(TurnVoyage).GetField(field, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        // 가짜 적으로 그리지 않도록 프레임을 넘기기 전에 원래 적을 되돌린다.
        private void ForEachEnemyLayout(Action<int, int, float> check)
        {
            Write("fightEvent", null);
            TurnEnemy[] original = Battle.Enemies;
            for (int count = 1; count <= 3; count++)
            {
                var enemies = new TurnEnemy[count];
                for (int i = 0; i < count; i++)
                {
                    enemies[i] = new TurnEnemy { Name = "적", Hp = 1, MaxHp = 1 };
                }
                Battle.Enemies = enemies;
                foreach (float extra in LayoutHeights)
                {
                    SetExtraHeight(extra);
                    for (int i = 0; i < count; i++)
                    {
                        check(count, i, extra);
                    }
                }
            }
            Battle.Enemies = original;
        }

        [UnityTest]
        public IEnumerator FightStoryStripLeavesEnemyForecastVisible()
        {
            yield return SailAndSettle();
            ForEachEnemyLayout((count, i, extra) =>
            {
                foreach (bool raised in new[] { false, true })
                {
                    Rect strip = RectOf("FightStoryRect", 2, raised);
                    string label = $"적 {count}의 {i}, E={extra}, raised={raised}";
                    Assert.That(strip.Overlaps(RectOf("FightForecastRect", i)), Is.False, label);
                    Assert.That(strip.Overlaps(RectOf("EnemyTraitRect", i)), Is.False, label);
                    Assert.That(strip.yMin, Is.GreaterThanOrEqualTo(56), label);
                }
            });
        }

        [UnityTest]
        public IEnumerator FightTopButtonsHaveLargeSeparateHitAreas()
        {
            yield return SailAndSettle();
            Rect speedHit = StaticRect("FightSpeedHit");
            Rect pauseHit = StaticRect("FightPauseHit");
            foreach (Rect hit in new[] { speedHit, pauseHit })
            {
                Assert.That(Mathf.Min(hit.width, hit.height), Is.GreaterThanOrEqualTo(80));
            }
            Assert.That(speedHit.Overlaps(pauseHit), Is.False);
            ForEachEnemyLayout((count, i, extra) =>
            {
                Rect enemy = RectOf("EnemyTouchRect", i);
                string label = $"적 {count}의 {i}, E={extra}";
                Assert.That(enemy.Overlaps(speedHit) || enemy.Overlaps(pauseHit), Is.False, label);
                Assert.That(enemy.height, Is.GreaterThan(40), label);
            });

            ResetStripTap();
            MethodInfo hover = typeof(TurnVoyage).GetMethod("FightHoverArea", Hidden);
            Assert.That(hover.Invoke(runner, new object[] { new Vector2(445, 75) }), Is.EqualTo(speedHit));
            Assert.That(hover.Invoke(runner, new object[] { new Vector2(595, 75) }), Is.EqualTo(pauseHit));
            TapStrip(595, 75);
            Assert.That(Read("paused"), Is.True, "그림 밖의 판정도 눌린다");
        }

        [UnityTest]
        public IEnumerator SettingsHitAreaIsLargeAndSeparate()
        {
            var voyage = new Voyage { TutorialDone = true };
            voyage.MarkSeen(StoryTip.Port);
            Write("run", voyage);
            Show("Main");
            yield return WaitForButton(t => t == "설정");
            Rect area = Actions.Find(a => a.title == "설정").area;

            Assert.That(Mathf.Min(area.width, area.height), Is.GreaterThanOrEqualTo(80));
            Assert.That(Actions.Exists(a => a.title != "설정" && a.area.Overlaps(area)), Is.False);
        }

        [UnityTest]
        public IEnumerator SettingsKeepSoundAcrossReloadAndResetTips()
        {
            Voyage voyage = UseVoyage(false);
            voyage.MarkSeen(StoryTip.Shop);
            Show("Main");
            Call("VShowSettings");
            Assert.That(Leaf, Is.EqualTo("Settings"));
            yield return Click("효과음  켜짐");
            yield return Click("안내 다시 보기");
            Assert.That(Run.SeenTips, Is.EqualTo(0));
            yield return Click("데이터 관리");
            Assert.That(Read("vAccount").ToString(), Is.EqualTo("Menu"));
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Settings"));

            yield return LoadScene();
            Assert.That(Read("vSoundOff"), Is.True);
        }

        private bool Sound(string name)
        {
            MethodInfo chime = typeof(TurnVoyage).GetMethod("Chime", Hidden);
            object sound = Enum.Parse(chime.GetParameters()[0].ParameterType, name);
            return (bool)chime.Invoke(runner, new[] { sound });
        }

        [UnityTest]
        public IEnumerator SameSoundWaitsAndMutedSoundIsSilent()
        {
            Write("vClock", 10f);
            Assert.That(Sound("Tap"), Is.True);
            Assert.That(Sound("Tap"), Is.False, "같은 음의 최소 간격");
            Assert.That(Sound("Swap"), Is.True, "다른 음");
            Write("vClock", 11f);
            Write("vSoundOff", true);
            Assert.That(Sound("Tap"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EventSoundsAreDistinctAndOutcomeIsNotRepeated()
        {
            MethodInfo method = typeof(TurnVoyage).GetMethod("EventSound", BindingFlags.Static | BindingFlags.NonPublic);
            string Of(TurnEventKind kind, int value = 0) =>
                method.Invoke(null, new object[] { new TurnEvent { Kind = kind, Value = value } })?.ToString();

            Assert.That(Of(TurnEventKind.Win), Is.Null);
            Assert.That(Of(TurnEventKind.Lose), Is.Null);
            Assert.That(Of(TurnEventKind.FeverEnd), Is.Not.EqualTo("Lose"));
            Assert.That(Of(TurnEventKind.FeverStart), Is.Not.EqualTo(Of(TurnEventKind.Revive)));
            Assert.That(Of(TurnEventKind.Match, 1), Is.Not.EqualTo(Of(TurnEventKind.Match)));
            foreach (TurnEventKind kind in new[] { TurnEventKind.FeverFull, TurnEventKind.Phase, TurnEventKind.Wave,
                TurnEventKind.Cancel, TurnEventKind.Invalid, TurnEventKind.Potion, TurnEventKind.Heal,
                TurnEventKind.Shuffle })
            {
                Assert.That(Of(kind), Is.Not.Null, kind.ToString());
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstMapTipIsMarkedByNextInput()
        {
            Voyage voyage = UseVoyage(false);
            Show("Main");
            MethodInfo tip = typeof(TurnVoyage).GetMethod("VTip", Hidden);
            Assert.That(tip.Invoke(runner, null), Is.EqualTo(StoryTip.Map));
            Invoke("VNoteTip");
            Assert.That(voyage.Seen(StoryTip.Map), Is.True);
            Assert.That(tip.Invoke(runner, null), Is.Null);
            yield return null;
        }

        private Voyage Defeated(int code)
        {
            Voyage voyage = UseVoyage(false);
            voyage.Registered[code * 5 + (int)Subcom.Realtime.Element.Fire] = true;
            voyage.LastLoadout = code * 5 + (int)Subcom.Realtime.Element.Fire + 1;
            Assert.That(voyage.Settle(false), Is.True);
            Show("Main");
            return voyage;
        }

        [UnityTest]
        public IEnumerator RetrySailsSameLoadoutOnce()
        {
            Voyage voyage = Defeated(2);
            yield return Click("같은 조합으로 다시 출항");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Map));
            Assert.That(voyage.Weapons.Count, Is.EqualTo(1));
            Assert.That(voyage.Weapons[0].Code, Is.EqualTo(2));
            Assert.That(LockLeft, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator RetryWithoutGemsOpensCollection()
        {
            Voyage voyage = Defeated(14);
            voyage.Coins = 0;
            yield return Click("보석 20 부족  ·  컬렉션에서 고르기");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Port));
            Assert.That(Leaf, Is.EqualTo("Collection"));
        }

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

        private float TapSoundAt => ((float[])Read("vSounded"))[0];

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
            Assert.That(Read("vSoundOff"), Is.False);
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
            Assert.That(Battle.FeverSeconds, Is.EqualTo(endTurn ? 0f : 10f));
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
