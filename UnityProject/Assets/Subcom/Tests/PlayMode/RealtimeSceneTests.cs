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
