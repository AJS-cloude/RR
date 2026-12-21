using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    public sealed class RealtimeSceneTests
    {
        private PrototypeRunner runner;
        private const BindingFlags RunnerFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        private string voyageTestKey;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("FirstPlayable");
            runner = Object.FindAnyObjectByType<PrototypeRunner>();
            Assert.That(runner, Is.Not.Null);
            runner.SetPaused(false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1;
            if (voyageTestKey != null)
            {
                PlayerPrefs.DeleteKey(voyageTestKey);
                PlayerPrefs.DeleteKey(voyageTestKey + ".recovery");
                PlayerPrefs.Save();
                voyageTestKey = null;
            }
            if (runner != null)
            {
                Object.Destroy(runner.gameObject);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator StartupCoverWaitsForInputAndOnlyAppearsOnLaunch()
        {
            // 테스트에서는 첫 씬이 테스트 러너이므로 게임 시작 콜백을 직접 호출합니다.
            const BindingFlags instance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(PrototypeRunner);
            var startup = type.GetMethod("ShowStartupCover", BindingFlags.Static | BindingFlags.NonPublic);
            var page = type.GetField("page", instance);
            var dismiss = type.GetMethod("DismissCover", instance);
            Assert.That(startup.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>().loadType,
                Is.EqualTo(RuntimeInitializeLoadType.AfterSceneLoad));
            var board = runner.Board;
            startup.Invoke(null, null);
            Assert.That(page.GetValue(runner).ToString(), Is.EqualTo("Cover"));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(page.GetValue(runner).ToString(), Is.EqualTo("Cover"));
            Assert.That(runner.Battle.Phase, Is.EqualTo(BattlePhase.Ready));
            dismiss.Invoke(runner, null);
            Assert.That(page.GetValue(runner).ToString(), Is.EqualTo("Home"));
            Assert.That(runner.Board, Is.SameAs(board));

            runner.RestartGame();
            Assert.That(page.GetValue(runner).ToString(), Is.EqualTo("Home"));
            yield return SceneManager.LoadSceneAsync("FirstPlayable");
            runner = Object.FindAnyObjectByType<PrototypeRunner>();
            Assert.That(page.GetValue(runner).ToString(), Is.EqualTo("Home"));
        }

        [UnityTest]
        public IEnumerator SixSwapsRemainPlayable()
        {
            Assert.That(runner.Board.Width, Is.EqualTo(4));
            Assert.That(runner.Battle.Phase, Is.EqualTo(BattlePhase.Ready));
            Assert.That(runner.TrySwapTiles(0, 1), Is.False);
            Assert.That(runner.StartBattle(), Is.True);
            AdvanceCountdown();
            Time.timeScale = 4;
            for (int swap = 0; swap < 6; swap++)
            {
                int before = runner.Battle.AcceptedMatches;
                StartValidSwap();
                yield return WaitForResolution();
                Assert.That(runner.Battle.AcceptedMatches, Is.GreaterThan(before));
            }

            Assert.That(runner.Battle.CanMatch, Is.True);
        }

        [UnityTest]
        public IEnumerator PauseDuringSwapFreezesCombatAndResolution()
        {
            runner.StartBattle();
            AdvanceCountdown();
            StartValidSwap();
            yield return null;
            runner.SetPaused(true);
            int matches = runner.Battle.AcceptedMatches;
            int ammo = runner.Battle.Ammo.Count;
            float distance = runner.Battle.Enemies[0].Distance;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(runner.IsResolvingBoard, Is.True);
            Assert.That(runner.Battle.AcceptedMatches, Is.EqualTo(matches));
            Assert.That(runner.Battle.Ammo.Count, Is.EqualTo(ammo));
            Assert.That(runner.Battle.Enemies[0].Distance, Is.EqualTo(distance));
            Assert.That(runner.TrySwapTiles(0, 1), Is.False);
            runner.SetPaused(false);
            yield return WaitForResolution();
            Assert.That(runner.Battle.AcceptedMatches, Is.GreaterThan(matches));
        }

        [UnityTest]
        public IEnumerator RestartDisconnectsOldBoardAndCoroutines()
        {
            runner.StartBattle();
            AdvanceCountdown();
            StartValidSwap();
            PuzzleBoard oldBoard = runner.Board;
            BattleModel oldBattle = runner.Battle;
            yield return null;
            runner.RestartGame();
            Assert.That(runner.Battle.BattleId, Is.Not.EqualTo(oldBattle.BattleId));
            Assert.That(runner.IsResolvingBoard, Is.False);
            if (oldBoard.FindMatches().Count == 0)
            {
                Assert.That(oldBoard.TryFindMove(out int from, out int to), Is.True);
                oldBoard.TrySwap(from % oldBoard.Width, from / oldBoard.Width, to % oldBoard.Width, to / oldBoard.Width);
            }

            oldBoard.ClearMatchLines();
            yield return new WaitForSeconds(0.8f);
            Assert.That(runner.Battle.AcceptedMatches, Is.Zero);
            Assert.That(runner.Battle.Ammo.Count, Is.EqualTo(15));
            Assert.That(runner.Battle.Shots, Is.Zero);
            Assert.That(runner.Board.FindMatches(), Is.Empty);
            Assert.That(runner.Battle.Phase, Is.EqualTo(BattlePhase.Ready));
        }

        [UnityTest]
        public IEnumerator EndAndReenableClearPendingWork()
        {
            runner.StartBattle();
            AdvanceCountdown();
            StartValidSwap();
            runner.SetPaused(true);
            Assert.That(runner.Battle.Abandon(), Is.True);
            Assert.That(runner.IsResolvingBoard, Is.False);
            yield return new WaitForSeconds(0.8f);
            Assert.That(runner.Battle.AcceptedMatches, Is.Zero);
            Assert.That(runner.Board.FindMatches(), Is.Empty);
            Assert.That(runner.TrySwapTiles(0, 1), Is.False);
            BattleModel ended = runner.Battle;
            runner.gameObject.SetActive(false);
            runner.gameObject.SetActive(true);
            Assert.That(runner.Battle.BattleId, Is.Not.EqualTo(ended.BattleId));
            Assert.That(runner.Battle.Phase, Is.EqualTo(BattlePhase.Ready));
        }

        [UnityTest]
        public IEnumerator TrialCanReachFinalVictory()
        {
            runner.StartBattle();
            Time.timeScale = 5;
            float deadline = Time.realtimeSinceStartup + 20;
            while (!runner.Battle.IsFinished && Time.realtimeSinceStartup < deadline)
            {
                if (!runner.IsResolvingBoard && runner.Battle.CanMatch)
                {
                    StartValidSwap();
                }

                yield return null;
            }

            Assert.That(runner.Battle.Phase, Is.EqualTo(BattlePhase.Won));
            Assert.That(runner.Battle.WaveNumber, Is.EqualTo(2));
            Assert.That(runner.IsResolvingBoard, Is.False);
            Assert.That(runner.Battle.GetBuffPercent(Element.Fire), Is.Zero);
        }

        private FieldInfo RunnerField(string name) => typeof(PrototypeRunner).GetField(name, RunnerFlags);
        private string CurrentPage => RunnerField("page").GetValue(runner).ToString();
        private RunProgress CurrentRun => (RunProgress)RunnerField("run").GetValue(runner);
        private Profile CurrentProfile => (Profile)RunnerField("profile").GetValue(runner);

        private void InvokeRunner(string name, params object[] arguments)
        {
            typeof(PrototypeRunner).GetMethod(name, RunnerFlags).Invoke(runner, arguments);
        }

        private void AdvanceCountdown()
        {
            BattleModel battle = runner.Battle;
            for (int remaining = 3; remaining > 0; remaining--)
            {
                Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Countdown));
                Assert.That(battle.CountdownRemaining, Is.EqualTo((float)remaining).Within(.001f));
                Assert.That(battle.CanMatch, Is.False);
                Assert.That(battle.Enemies.Count, Is.Zero);
                Assert.That(battle.Shots, Is.Zero);
                for (int tick = 0; tick < 4; tick++)
                {
                    battle.Tick(.25f);
                }
            }
            Assert.That(battle.CountdownRemaining, Is.Zero);
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Fighting));
            Assert.That(battle.Enemies.Count, Is.Positive);
            Assert.That(battle.CanMatch, Is.True);
        }

        private void ReachFirstChoice()
        {
            // 실제 저장본과 구분한 키로만 저장·재개를 왕복합니다.
            voyageTestKey = "Subcom.Test.Voyage." + System.Guid.NewGuid();
            RunnerField("SaveKey").SetValue(runner, voyageTestKey);
            runner.RestartGame();
            InvokeRunner("StartFirstVoyage");
            Assert.That(CurrentPage, Is.EqualTo("Battle"));
            Assert.That(CurrentRun.IsFirstBattle, Is.True);
            Assert.That(runner.Board.Width, Is.EqualTo(8));
            Assert.That(runner.Battle.Ammo.Count, Is.EqualTo(3));
            Assert.That(runner.Battle.WaveCount, Is.EqualTo(1));
            Assert.That(runner.Battle.Weapons[0].Kind, Is.EqualTo(WeaponKind.Pistol));
            Assert.That(runner.Battle.Weapons[0].Element, Is.EqualTo(Element.Fire));
            AdvanceCountdown();
            runner.Battle.Ammo.Add(27);
            for (int tick = 0; tick < 200 && !runner.Battle.IsFinished; tick++)
            {
                runner.Battle.Tick(.25f);
            }
            Assert.That(CurrentPage, Is.EqualTo("FirstChoice"));
            Assert.That(CurrentRun.FirstReward, Is.Positive);
            Assert.That(CurrentRun.Stage, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator ComparisonCountdownPausesThenSpawnsAndFightsWithoutFirstSwap()
        {
            ReachFirstChoice();
            InvokeRunner("ChooseFirstWeapon", WeaponKind.Bow);
            InvokeRunner("EnterNode", 1);
            BattleModel battle = runner.Battle;
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Countdown));
            Assert.That(runner.TrySwapTiles(27, 19), Is.False);
            Assert.That(battle.UsePotion(1, 1), Is.False);
            Assert.That(battle.Ammo.Count, Is.EqualTo(8));
            yield return null;

            runner.SetPaused(true);
            float remaining = battle.CountdownRemaining;
            Assert.That(remaining, Is.Positive);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(battle.CountdownRemaining, Is.EqualTo(remaining));
            Assert.That(battle.Enemies.Count, Is.Zero);
            runner.SetPaused(false);

            // 실제 Update만으로 카운트 종료와 첫 교환 전 이동·자동 사격까지 진행합니다.
            float deadline = Time.realtimeSinceStartup + 10;
            while (battle.Phase == BattlePhase.Countdown && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(battle.Enemies.Count, Is.Zero);
                Assert.That(battle.CanMatch, Is.False);
                yield return null;
            }
            Assert.That(battle.Phase, Is.EqualTo(BattlePhase.Fighting));
            Assert.That(battle.Enemies.Count, Is.EqualTo(2));
            EnemyState first = battle.Enemies[0];
            float spawnDistance = first.Distance;
            while (battle.Shots == 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(battle.Shots, Is.Positive);
            Assert.That(first.Distance, Is.LessThan(spawnDistance));
            Assert.That(battle.AcceptedMatches, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FirstVoyageResumesPendingAndClaimedWithoutDuplicatingSupply()
        {
            ReachFirstChoice();
            string pending = CurrentProfile.Checkpoint;
            runner.RestartGame();
            InvokeRunner("StartFirstVoyage");
            Assert.That(CurrentPage, Is.EqualTo("Home"));
            InvokeRunner("ResumeRun");
            Assert.That(CurrentPage, Is.EqualTo("FirstChoice"));
            Assert.That(CurrentRun.FirstChoice, Is.EqualTo(1));
            yield return null;

            FieldInfo writer = RunnerField("checkpointWriter");
            object originalWriter = writer.GetValue(runner);
            writer.SetValue(runner, new System.Func<string, bool>(_ => false));
            InvokeRunner("ChooseFirstWeapon", WeaponKind.Shotgun);
            Assert.That(CurrentPage, Is.EqualTo("FirstChoice"));
            Assert.That(CurrentRun.FirstChoice, Is.EqualTo(1));
            Assert.That(CurrentRun.Weapons.Count, Is.EqualTo(1));
            Assert.That(CurrentProfile.Checkpoint, Is.EqualTo(pending));
            Assert.That((string)RunnerField("notice").GetValue(runner), Is.Not.Empty);
            writer.SetValue(runner, originalWriter);

            InvokeRunner("ChooseFirstWeapon", WeaponKind.Bow);
            InvokeRunner("ChooseFirstWeapon", WeaponKind.Shotgun);
            Assert.That(CurrentPage, Is.EqualTo("Map"));
            runner.RestartGame();
            InvokeRunner("ResumeRun");
            Assert.That(CurrentPage, Is.EqualTo("Map"));
            Assert.That(CurrentRun.IsComparisonBattle, Is.True);
            Assert.That(CurrentRun.Equipped, Is.EqualTo(2));
            Assert.That(CurrentRun.Weapons.Count, Is.EqualTo(2));
            Assert.That(CurrentRun.Weapons[1].Free, Is.True);
            Assert.That(CurrentRun.Weapons[1].Kind, Is.EqualTo(WeaponKind.Bow));
            Assert.That(CurrentRun.FreePurchases, Is.Zero);
            Assert.That(CurrentProfile.Tickets[(int)WeaponKind.Bow], Is.Zero);
            InvokeRunner("EnterNode", 1);
            Assert.That(runner.Battle.Ammo.Count, Is.EqualTo(8));
            AdvanceCountdown();
            Assert.That(runner.Battle.Shots, Is.Zero);
            Assert.That(runner.TrySwapTiles(27, 19), Is.True);
            yield return WaitForResolution();
            Assert.That(runner.Battle.PierceCharges, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator LostComparisonRecommendsOtherWeaponOnRetry()
        {
            ReachFirstChoice();
            InvokeRunner("ChooseFirstWeapon", WeaponKind.Shotgun);
            InvokeRunner("EnterNode", 1);
            AdvanceCountdown();
            Assert.That(runner.TrySwapTiles(27, 35), Is.True);
            yield return WaitForResolution();
            Assert.That(runner.Battle.GuardCharges, Is.EqualTo(1));
            // 무작위 연쇄로 장전된 탄약이 패배 시나리오를 바꾸지 않도록 소진합니다.
            while (runner.Battle.Ammo.Count > 0)
            {
                runner.Battle.Ammo.TrySpend();
            }
            for (int tick = 0; tick < 600 && !runner.Battle.IsFinished; tick++)
            {
                runner.Battle.Tick(.25f);
            }
            Assert.That(CurrentPage, Is.EqualTo("Defeat"));
            Assert.That(CurrentRun.GuardUses, Is.Positive);
            Assert.That(CurrentProfile.CanResume, Is.False);
            long previousId = CurrentRun.RunId;
            InvokeRunner("StartFirstVoyage");
            Assert.That(CurrentRun.RunId, Is.GreaterThan(previousId));
            Assert.That(CurrentRun.RecommendedWeapon, Is.EqualTo(WeaponKind.Bow));
            Assert.That(CurrentRun.Weapons.Count, Is.EqualTo(1));
            Assert.That(CurrentRun.IsFirstBattle, Is.True);
            Assert.That(runner.Battle.Phase, Is.EqualTo(BattlePhase.Countdown));
            Assert.That(runner.Battle.Enemies.Count, Is.Zero);
        }

        [UnityTest]
        public IEnumerator BossRewardPrecedesOptionalSurveyAndDoesNotAdvanceTwice()
        {
            ReachFirstChoice();
            InvokeRunner("ChooseFirstWeapon", WeaponKind.Bow);
            // 경로 선택 시험과 분리해 10층 입구를 구성합니다.
            CurrentRun.Floor = 9;
            for (int floor = 0; floor < 9; floor++)
            {
                CurrentRun.Path[floor] = 1;
            }
            CurrentRun.Weapons[0].Grade = 4;
            CurrentRun.Weapons[1].Grade = 4;
            InvokeRunner("EnterNode", 0);
            Assert.That(runner.Battle.FirstBoss, Is.True);
            AdvanceCountdown();
            int goldAfterWin = CurrentRun.Gold + CurrentRun.PreviewGold();
            FieldInfo writer = RunnerField("checkpointWriter");
            object originalWriter = writer.GetValue(runner);
            writer.SetValue(runner, new System.Func<string, bool>(_ => false));
            for (int tick = 0; tick < 500 && !runner.Battle.IsFinished; tick++)
            {
                runner.Battle.Ammo.Add(1);
                runner.Battle.Tick(.25f);
            }
            Assert.That(CurrentPage, Is.EqualTo("Victory"));
            Assert.That((bool)RunnerField("savePending").GetValue(runner), Is.True);
            InvokeRunner("AnswerRouteSurvey", 1);
            Assert.That(CurrentProfile.PriceResponse, Is.Zero);
            writer.SetValue(runner, originalWriter);
            InvokeRunner("RetryPendingSave");
            Assert.That((bool)RunnerField("savePending").GetValue(runner), Is.False);
            Profile saved = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(voyageTestKey));
            RunProgress next = JsonUtility.FromJson<RunProgress>(saved.Checkpoint);
            Assert.That(next.Stage, Is.EqualTo(11));
            Assert.That(next.Gold, Is.EqualTo(goldAfterWin));
            Assert.That(saved.PriceResponse, Is.Zero);
            InvokeRunner("AnswerRouteSurvey", 3);
            InvokeRunner("AnswerRouteSurvey", 1);
            Assert.That(CurrentPage, Is.EqualTo("Map"));
            runner.RestartGame();
            InvokeRunner("ResumeRun");
            Assert.That(CurrentProfile.PriceResponse, Is.EqualTo(3));
            Assert.That(CurrentRun.Stage, Is.EqualTo(11));
            Assert.That(CurrentRun.Gold, Is.EqualTo(goldAfterWin));
            yield return null;
        }

        private void StartValidSwap()
        {
            Assert.That(runner.Board.TryFindMove(out int from, out int to), Is.True);
            Assert.That(runner.TrySwapTiles(from, to), Is.True);
        }

        private IEnumerator WaitForResolution()
        {
            float deadline = Time.realtimeSinceStartup + 8;
            while (runner.IsResolvingBoard && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(runner.IsResolvingBoard, Is.False, "puzzle resolution timed out");
        }
    }
}
