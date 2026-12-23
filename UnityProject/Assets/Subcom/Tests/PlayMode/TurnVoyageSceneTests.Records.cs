using System.Collections.Generic;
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
    }
}
