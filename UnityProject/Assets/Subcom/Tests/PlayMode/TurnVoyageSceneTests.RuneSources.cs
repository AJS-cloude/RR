using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 룬 획득처(S5)의 화면 흐름. 거래가 한 번만 반영되고, 고르다 닫은 선택이 다시 열리는지 본다.
    // 확률과 규칙은 tools/TurnChecks의 RuneCases가 맡는다.
    public sealed partial class TurnVoyageSceneTests
    {
        // 화면이 쓰는 이름을 그대로 읽어 버튼을 찾는다.
        private static string RuneName(int code) => (string)typeof(TurnVoyage).GetMethod("VRuneName",
            BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(int) }, null)
            .Invoke(null, new object[] { code });

        // 일반전을 이긴 직후, 룬 하나만 든 묶음을 고르는 화면. held는 가방에 미리 넣어 둘 룬 수다.
        private Voyage AtRuneReward(Product rune, int held)
        {
            Voyage voyage = UseVoyage(false);
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
            voyage.Routes = new[] { StopKind.Normal };
            Assert.That(voyage.Enter(0) && voyage.Win(), Is.True);
            for (int i = 0; i < held; i++)
            {
                Assert.That(voyage.Pouch.Gain(Element.Earth, 1, true), Is.Not.Null);
            }
            RewardPack pack = voyage.Packs[0];
            pack.Items.Clear();
            pack.Relics.Clear();
            pack.Runes.Clear();
            pack.Runes.Add(rune);
            Show("Main");
            return voyage;
        }

        private IEnumerator ReopenAtSavedScreen()
        {
            string saved = JsonUtility.ToJson(Run);
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(saved), "닫기 전과 같은 기록");
            Show("Main");
        }

        [UnityTest]
        public IEnumerator BossRuneChoiceReopensAfterReloadAndPaysOnce()
        {
            int fire = RuneRules.Code(Element.Fire, 2);
            int water = RuneRules.Code(Element.Water, 2);
            AtRuneReward(new Product { Kind = ProductKind.Rune, Code = fire, RuneOther = water + 1 }, 0);
            yield return Click("묶음0");
            yield return Click("선택한 묶음 확정");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Claim));
            Assert.That(Run.Pouch.Runes, Is.Empty, "고르기 전에는 주지 않는다");
            yield return CheckTouch("ClaimRuneChoice", "획득 포기");
            Assert.That(Has(RuneName(fire)) && Has(RuneName(water)), Is.True);

            yield return ReopenAtSavedScreen();
            yield return Click(RuneName(water));
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Map));
            Assert.That(Leaf, Is.EqualTo("Payout"));
            Assert.That(Run.Pouch.Runes.Count, Is.EqualTo(1));
            Assert.That(Run.Pouch.Runes[0].Element, Is.EqualTo(Element.Water));
            Assert.That(Run.Pouch.Runes[0].Place, Is.EqualTo(RunePlace.Bag));
            Assert.That(Run.Accept(1), Is.False, "같은 선택을 다시 받지 않는다");

            yield return ReopenAtSavedScreen();
            Assert.That(Run.Pouch.Runes.Count, Is.EqualTo(1), "받은 뒤 다시 열어도 하나");
        }

        [UnityTest]
        public IEnumerator FullRuneBagSwapReopensAfterReloadAndDropsOne()
        {
            int wind = RuneRules.Code(Element.Wind, 2);
            string owned = RuneName(RuneRules.Code(Element.Earth, 1));
            AtRuneReward(new Product { Kind = ProductKind.Rune, Code = wind }, RunePouch.BagSpare);
            yield return Click("묶음0");
            yield return Click("선택한 묶음 확정");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Claim));
            yield return CheckTouch("ClaimRuneSwap", "획득 포기");
            Assert.That(Actions.FindAll(a => a.title == owned).Count, Is.EqualTo(RunePouch.BagSpare));
            Assert.That(Has("교체 확정"), Is.False, "버릴 룬을 고르기 전에는 확정할 수 없다");

            yield return ReopenAtSavedScreen();
            yield return WaitForButton(t => t == owned);
            int dropped = Run.BagRune(2).Id;
            Actions.FindAll(a => a.title == owned)[2].invoke();
            yield return Click("교체 확정");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Map));
            Assert.That(Run.Pouch.Find(dropped), Is.Null);
            Assert.That(Run.Pouch.Count(RunePlace.Bag), Is.EqualTo(RunePouch.BagSpare));
            Assert.That(Run.Pouch.Fragments, Is.Zero, "버린 룬은 파편을 주지 않는다");
            Assert.That(Run.Pouch.Runes.Exists(r => r.Element == Element.Wind && r.Tier == 2 && r.Gained), Is.True);
        }

        [UnityTest]
        public IEnumerator PortShopSellsThreeRunesADay()
        {
            Voyage voyage = AtPort(500);
            Call("VOpenPortShop");
            Assert.That(voyage.PortRune, Is.GreaterThan(0));
            string rune = "구매" + (Voyage.PortItems + 1);
            int price = Voyage.PortRunePrice(voyage.PortRune - 1);

            yield return Click(rune);
            Assert.That(voyage.Coins, Is.EqualTo(500), "확인하기 전에는 쓰지 않는다");
            yield return CheckTouch("PortBuyRune", "취소");
            yield return Click("취소");
            Assert.That(voyage.Coins == 500 && voyage.Pouch.Runes.Count == 0 && Leaf == "PortShop", Is.True);
            yield return Click(rune);
            yield return Click("구매  ·  보석 " + price);
            Assert.That(voyage.Coins == 500 - price && voyage.PortRunesBought == 1 && Leaf == "PortShop", Is.True);
            Assert.That(voyage.Pouch.Count(RunePlace.Storage), Is.EqualTo(1));
            Assert.That(voyage.BuyPortRune(voyage.PortStockId, 0), Is.False, "같은 요청을 다시 받지 않는다");

            yield return ReopenAtSavedScreen();
            Assert.That(Run.Coins == 500 - price && Run.PortRunesBought == 1 && Run.Pouch.Runes.Count == 1, Is.True);
            Run.Coins = 5000;
            Call("VOpenPortShop");
            for (int bought = 2; bought <= Voyage.PortRuneLimit; bought++)
            {
                yield return Click(rune);
                yield return Click("구매  ·  보석 " + Voyage.PortRunePrice(Run.PortRune - 1));
                Assert.That(Run.PortRunesBought == bought && Run.Pouch.Runes.Count == bought, Is.True);
            }
            yield return WaitForButton(t => t == "항구로");
            yield return ShootSizes("port-shop-soldout");
            Assert.That(Run.PortRuneSold && !Has(rune), Is.True, "세 개를 사면 품절이다");
        }

        [UnityTest]
        public IEnumerator RuneBoughtDuringFailedSaveIsWrittenOnce()
        {
            Voyage voyage = AtPort(500);
            Call("VOpenPortShop");
            string rune = "구매" + (Voyage.PortItems + 1);
            int price = Voyage.PortRunePrice(voyage.PortRune - 1);
            yield return Click(rune);
            yield return WaitForButton(t => t == "구매  ·  보석 " + price);
            string before = Stored();

            WatchWrites(true);
            Press(t => t == "구매  ·  보석 " + price);
            AssertSaveFailed();
            Assert.That(Stored(), Is.EqualTo(before), "실패한 쓰기는 기록을 바꾸지 않는다");
            Assert.That(voyage.Coins == 500 - price && voyage.PortRunesBought == 1 && voyage.Pouch.Runes.Count == 1, Is.True);
            Assert.That(voyage.BuyPortRune(voyage.PortStockId, 0), Is.False, "저장 전에도 다시 살 수 없다");
            string progress = JsonUtility.ToJson(voyage);

            WatchWrites(false);
            AdvanceClock(6);
            Assert.That(writeTries, Is.EqualTo(1));
            yield return LoadScene();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(progress), "룬과 보석을 한 번만 반영한다");
        }

        [UnityTest]
        public IEnumerator FirstClearRuneShowsOnResultAndSurvivesReload()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = Voyage.SectionFloors;
            Show("ConfirmExit");
            yield return Click("정산 확정");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.MilestoneRunes.Count, Is.EqualTo(1));
            Assert.That(Run.Pouch.Count(RunePlace.Storage), Is.EqualTo(1));
            // '첫 통과 룬' 줄까지 오류 없이 그린 뒤에 버튼이 나온다.
            yield return WaitForButton(t => t.Contains("항구") || t.Contains("출항"));

            yield return ReopenAtSavedScreen();
            Assert.That(Run.Settle(false), Is.False, "정산은 한 번만 반영한다");
            Assert.That(Run.MilestoneRunes.Count == 1 && Run.Pouch.Runes.Count == 1, Is.True);
        }
    }
}
