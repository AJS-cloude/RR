using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 저장 쓰기 실패 뒤의 재시도와 저장 안 된 진행의 보존.
    // 쓰기 횟수를 세는 구간에는 yield 를 두지 않는다. 창 포커스 이탈의 저장은 프레임 사이에만 끼어든다.
    public sealed partial class TurnVoyageSceneTests
    {
        private static readonly FieldInfo FaultField =
            typeof(TurnVoyage).GetField("vWriteFault", BindingFlags.Static | BindingFlags.NonPublic);
        private int writeTries;

        // afterSet 이면 PlayerPrefs 에 값이 들어간 뒤 Save 자리에서 실패한다.
        private void WatchWrites(bool fail, bool afterSet = false)
        {
            writeTries = 0;
            FaultField.SetValue(null, new Action<bool>(atSave =>
            {
                if (!atSave)
                {
                    writeTries++;
                }
                if (fail && atSave == afterSet)
                {
                    throw new IOException("검사용 쓰기 실패");
                }
            }));
        }

        // 화면 시계를 정확히 seconds 만큼 앞당기고 Update 를 한 번 바로 실행한다.
        private void AdvanceClock(float seconds)
        {
            Write("vClock", (float)Read("vClock") + seconds - Time.unscaledDeltaTime);
            Call("Update");
        }

        private void AssertSaveFailed()
        {
            Assert.That(writeTries, Is.GreaterThanOrEqualTo(1), "실패 주입이 실행되지 않음");
            Assert.That((string)Read("toast"), Does.Contain("저장 실패"));
        }

        private Voyage OpenShopAtPort()
        {
            Voyage voyage = AtPort(100);
            Call("VOpenPortShop");
            return voyage;
        }

        private IEnumerator ChooseFirstEnemy()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            yield return WaitForPlayback();
        }

        private IEnumerator SwapWithFailingSave()
        {
            yield return ChooseFirstEnemy();
            int moves = Battle.Moves;
            WatchWrites(true);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Moves, Is.EqualTo(moves - 1));
            AssertSaveFailed();
            yield return WaitForPlayback();
        }

        [UnityTest]
        public IEnumerator FailedWriteKeepsLastSlotAndIsRetriedOnce([Values(false, true)] bool afterSet)
        {
            Voyage voyage = OpenShopAtPort();
            long saved = (long)Read("generation");
            string slot = PlayerPrefs.GetString(testKey + (saved % 2));
            WatchWrites(true, afterSet);
            Assert.That(voyage.BuyMaterials(voyage.PortStockId, 0), Is.True);
            Assert.That(Call("SaveGame"), Is.False);
            AssertSaveFailed();
            Assert.That(Read("generation"), Is.EqualTo(saved));
            Assert.That(PlayerPrefs.GetString(testKey + (saved % 2)), Is.EqualTo(slot));
            string progress = JsonUtility.ToJson(voyage);

            WatchWrites(false);
            AdvanceClock(4);
            Assert.That(writeTries, Is.EqualTo(0), "간격 전에는 다시 쓰지 않는다");
            AdvanceClock(1.5f);
            Assert.That(writeTries, Is.EqualTo(1), "간격이 지나면 입력 없이 다시 쓴다");
            Assert.That(Read("generation"), Is.EqualTo(saved + 1));
            for (int i = 0; i < 3; i++)
            {
                AdvanceClock(6);
            }
            Assert.That(writeTries, Is.EqualTo(1), "성공한 뒤에는 더 쓰지 않는다");

            yield return LoadScene();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(progress));
        }

        [UnityTest]
        public IEnumerator RetriesStaySpacedWhileWritesKeepFailing()
        {
            OpenShopAtPort();
            long saved = (long)Read("generation");
            WatchWrites(true);
            Assert.That(Call("SaveGame"), Is.False);
            for (int tries = 1; tries <= 3; tries++)
            {
                AdvanceClock(4);
                Assert.That(writeTries, Is.EqualTo(tries), "간격 전에는 다시 쓰지 않는다");
                AdvanceClock(1.5f);
                Assert.That(writeTries, Is.EqualTo(tries + 1), "간격마다 한 번 다시 쓴다");
                Assert.That(Read("generation"), Is.EqualTo(saved));
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator WorkingSaveAddsNoWrites()
        {
            OpenShopAtPort();
            WatchWrites(false);
            for (int i = 0; i < 3; i++)
            {
                AdvanceClock(6);
            }
            Assert.That(writeTries, Is.EqualTo(0));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RetryWritesTheFightWithoutReplaying()
        {
            yield return SwapWithFailingSave();
            string fight = JsonUtility.ToJson(Battle);
            string voyage = JsonUtility.ToJson(Run);

            WatchWrites(false);
            AdvanceClock(6);
            Assert.That(writeTries, Is.EqualTo(1));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(voyage));
            Assert.That(Animating, Is.False, "재시도는 사건을 다시 재생하지 않는다");

            yield return LoadScene();
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
        }

        [UnityTest]
        public IEnumerator SettledDefeatIsWrittenByRetry()
        {
            yield return SailAndSettle();
            Run.Gold = 100;
            int expected = Run.Coins + Run.Conversion(true) + Run.Performance;
            WatchWrites(true);
            Battle.Hp = 0;
            Battle.Lost = true;
            Call("FinishBattle");
            AssertSaveFailed();
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));

            WatchWrites(false);
            AdvanceClock(6);
            yield return LoadScene();
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.Coins, Is.EqualTo(expected), "정산은 한 번만 반영한다");
        }

        [UnityTest]
        public IEnumerator UnsavedFightIsNotRewoundByMapPreview(
            [Values(false, true)] bool recovered, [Values("ResumeSavedFight", "Restore")] string back)
        {
            yield return SwapWithFailingSave();
            string fight = JsonUtility.ToJson(Battle);
            Call("SuspendFight");
            // 일지까지 저장에 실패한 뒤에 복구해야 지도 보기의 저장 확인을 거친다.
            if (recovered)
            {
                WatchWrites(false);
            }

            Call("VPrevious");
            if (recovered)
            {
                Assert.That(writeTries, Is.EqualTo(1), "지도 보기 전에 저장한다");
                Assert.That(Battle, Is.Null);
            }
            bool previewed = Battle == null;
            if (previewed)
            {
                Call(back);
            }

            Assert.That(Battle, Is.Not.Null);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight), "교환 전 전투로 되감기면 안 된다");
            Assert.That(previewed, Is.EqualTo(recovered), "저장하지 못하면 지도 보기로 넘어가지 않는다");
        }

        [UnityTest]
        public IEnumerator SavedMapPreviewAddsNoWrites()
        {
            yield return ChooseFirstEnemy();
            string fight = JsonUtility.ToJson(Battle);
            WatchWrites(false);
            Call("VPrevious");
            Assert.That(Battle, Is.Null);
            Call("ResumeSavedFight");
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
            Assert.That(writeTries, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator UnsavedPurchaseSurvivesWeaponDeck([Values(false, true)] bool recovered)
        {
            Voyage voyage = OpenShopAtPort();
            WatchWrites(true);
            Assert.That(voyage.BuyMaterials(voyage.PortStockId, 0), Is.True);
            Assert.That(Call("SaveGame"), Is.False);
            AssertSaveFailed();
            int coins = voyage.Coins;
            int materials = voyage.Materials;
            if (recovered)
            {
                WatchWrites(false);
            }

            Call("OpenDeck");
            yield return null;
            yield return null;
            bool left = SceneManager.GetActiveScene().name == "GyuruDeck";
            if (left)
            {
                DeckCall(UnityEngine.Object.FindAnyObjectByType<GyuruDeck>(), "CloseDeck");
                yield return WaitForScene("TurnVoyage");
                runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            }

            Assert.That(Run.Coins, Is.EqualTo(coins), "저장 안 된 구매가 사라지면 안 된다");
            Assert.That(Run.Materials, Is.EqualTo(materials));
            Assert.That(left, Is.EqualTo(recovered), "저장하지 못하면 씬을 옮기지 않는다");
        }

        [UnityTest]
        public IEnumerator LeavingTheAppRetriesImmediately()
        {
            OpenShopAtPort();
            WatchWrites(true);
            Assert.That(Call("SaveGame"), Is.False);
            WatchWrites(false);
            Call("OnApplicationPause", true);
            Assert.That(writeTries, Is.EqualTo(1));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RetryDoesNotRepeatAdReward()
        {
            Voyage voyage = OpenShopAtPort();
            Call("VBeginAd");
            Assert.That(voyage.PendingAd, Is.Not.EqualTo(0));
            WatchWrites(true);
            Call("VCompleteAd", voyage.PendingAd, true);
            AssertSaveFailed();
            Assert.That(voyage.PortAdsUsed, Is.EqualTo(1));
            string progress = JsonUtility.ToJson(voyage);

            WatchWrites(false);
            AdvanceClock(6);
            Assert.That(writeTries, Is.EqualTo(1));
            yield return LoadScene();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(progress));
        }

        [UnityTest]
        public IEnumerator DeletedRecordIsNotRewrittenByRetry()
        {
            Voyage voyage = OpenShopAtPort();
            voyage.Coins = 777;
            Assert.That(Call("SaveGame"), Is.True);
            WatchWrites(true);
            Assert.That(Call("SaveGame"), Is.False);
            WatchWrites(false);

            Call("VDeleteRecord");
            yield return null;
            yield return null;
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            AdvanceClock(6);
            Assert.That(Run.Coins, Is.Not.EqualTo(777));
            yield return LoadScene();
            Assert.That(Run.Coins, Is.Not.EqualTo(777));
        }
    }
}
