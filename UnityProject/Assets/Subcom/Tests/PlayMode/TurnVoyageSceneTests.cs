using System;
using System.Collections;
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
            realKey = (string)KeyField.GetValue(null);
            testKey = "RuneRoute.Test." + Guid.NewGuid().ToString("N") + ".";
            KeyField.SetValue(null, testKey);
            yield return LoadScene();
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
            while (Animating)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "전투 재생이 끝나지 않음");
                yield return null;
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
            Assert.That(((System.Collections.Generic.List<string>)Read("vPayout")).Count, Is.GreaterThan(0));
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
    }
}
