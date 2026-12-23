using System.Collections;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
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
    }
}
