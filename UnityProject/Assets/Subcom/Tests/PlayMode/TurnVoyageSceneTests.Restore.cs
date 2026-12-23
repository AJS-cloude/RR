using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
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
    }
}
