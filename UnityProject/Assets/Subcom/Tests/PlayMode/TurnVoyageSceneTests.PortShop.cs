using System;
using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 항구 상점의 화면 흐름. 갱신과 한도, 저장 검사는 tools/TurnChecks의 PortShopCases가 맡는다.
    public sealed partial class TurnVoyageSceneTests
    {
        private Voyage AtPort(int coins)
        {
            var voyage = new Voyage { TutorialDone = true, Coins = coins, Seed = 77 };
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
            Write("run", voyage);
            Show("Main");
            return voyage;
        }

        [UnityTest]
        public IEnumerator PortShopAsksThenBuysOnce()
        {
            Voyage voyage = AtPort(500);
            yield return WaitForButton(t => t.EndsWith("상점"));
            Press(t => t.EndsWith("상점"));
            yield return CheckTouch("PortShop", "항구로");
            Assert.That(voyage.PortGear.Count, Is.EqualTo(3));

            yield return Click("구매3");
            Assert.That(voyage.Coins, Is.EqualTo(500), "확인하기 전에는 쓰지 않는다");
            yield return CheckTouch("PortBuyMaterial", "취소");
            yield return Click("취소");
            Assert.That(voyage.Coins == 500 && voyage.Materials == 0, Is.True);
            yield return Click("구매3");
            yield return Click("구매  ·  보석 20");
            Assert.That(voyage.Coins == 480 && voyage.Materials == 20 && Leaf == "PortShop", Is.True);

            int price = Voyage.PortPrice(voyage.PortGear[0]);
            yield return Click("구매0");
            yield return CheckTouch("PortBuyGear", "취소");
            Call("VBack");
            Assert.That(Leaf, Is.EqualTo("PortShop"));
            yield return Click("구매0");
            yield return Click("구매  ·  보석 " + price);
            Assert.That(voyage.Coins == 480 - price && voyage.Inventory.Count == 1 && voyage.PortSold[0], Is.True);
            yield return WaitForButton(t => t == "항구로");
            yield return Shoot("port-shop-sold");
            Assert.That(Has("구매0"), Is.False, "산 상품은 다시 누를 수 없다");
            yield return Click("정보1");
            yield return CheckTouch("PortInfo", "×");
            yield return Click("×");
            Assert.That(voyage.IsValid(), Is.True);
        }

        // 다섯 부위의 화면 확인용. 배치와 그림은 RR_SHOT_DIR 캡처(outfit-5, portshop-5)로 본다.
        [UnityTest]
        public IEnumerator FiveGearScreensShowEveryPart()
        {
            var art = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            for (int grade = 0; grade < 5; grade++)
            {
                Assert.That(art.HeadIcon(grade), Is.Not.Null, "머리 " + grade);
                Assert.That(art.LegsIcon(grade), Is.Not.Null, "다리 " + grade);
            }

            Voyage voyage = AtPort(500);
            voyage.Inventory.Add(new Outfit { Slot = 0, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3] });
            voyage.Inventory.Add(new Outfit { Slot = 1, Grade = 3, Options = new[] { 1, 2 }, Locked = new bool[2] });
            voyage.Inventory.Add(new Outfit { Slot = 2, Grade = 4, Options = new[] { 2, 3, 0 }, Locked = new bool[3] });
            voyage.Inventory.Add(new Outfit { Slot = 3, Grade = 3, Options = new[] { 0, 3 }, Locked = new bool[2] });
            voyage.Inventory.Add(new Outfit { Slot = 4, Grade = 4, Granted = true });
            voyage.Equipped = new[] { 0, 1, 2, 3, 4 };
            voyage.Levels = new[] { 25, 7, 12, 25, 3 };
            Assert.That(voyage.IsValid(), Is.True);
            Show("Outfit");
            yield return WaitForButton(t => t == "장비칸4");
            yield return Shoot("outfit-5");

            Call("VOpenPortShop");
            voyage.PortGear[0] = new Outfit { Slot = 3, Grade = 2, Options = new[] { 0, 1 }, Locked = new bool[2] };
            voyage.PortGear[1] = new Outfit { Slot = 4, Grade = 1, Options = new[] { 1 }, Locked = new bool[1] };
            voyage.PortGear[2] = new Outfit { Slot = 0, Grade = 0, Options = new[] { 3 }, Locked = new bool[1] };
            Assert.That(voyage.IsValid(), Is.True);
            yield return WaitForButton(t => t == "구매0");
            yield return Shoot("portshop-5");
        }

        [UnityTest]
        public IEnumerator PortShopAdReturnsToShopWithNewGear()
        {
            Voyage voyage = AtPort(0);
            Call("VOpenPortShop");
            yield return WaitForButton(t => t == "항구로");
            yield return Shoot("port-shop-poor");
            Assert.That(Actions.Exists(a => a.title.StartsWith("구매")), Is.False, "보석이 없으면 살 수 없다");
            int stock = voyage.PortStockId;
            Press(t => t.StartsWith("광고로"));
            yield return Click("취소");
            Assert.That(Leaf == "PortShop" && voyage.PortStockId == stock && voyage.PortAdsUsed == 0, Is.True);
            yield return WaitForButton(t => t.StartsWith("광고로"));
            Press(t => t.StartsWith("광고로"));
            yield return Click("시청 완료 시험");
            Assert.That(Leaf == "PortShop" && voyage.PortStockId == stock + 1 && voyage.PortAdsUsed == 1, Is.True);
        }

        [UnityTest]
        public IEnumerator PortShopStaysClosedBeforeFirstWinAndWhileSailing()
        {
            var fresh = new Voyage();
            fresh.MarkSeen(StoryTip.Port);
            Write("run", fresh);
            Show("Main");
            yield return WaitForButton(t => t == "첫 항해 시작");
            Assert.That(Actions.Exists(a => a.title.EndsWith("상점")), Is.False);

            UseVoyage(false);
            Show("Home");
            yield return WaitForButton(t => t == "항해 이어하기");
            Assert.That(Actions.Exists(a => a.title.EndsWith("상점")), Is.False);
        }

        [UnityTest]
        public IEnumerator PortShopRestocksWhenDayPassesWhileOpen()
        {
            Voyage voyage = AtPort(100);
            Call("VOpenPortShop");
            int stock = voyage.PortStockId;
            Assert.That(voyage.BuyMaterials(stock, 0), Is.True);
            voyage.PortDay--;
            yield return WaitForButton(t => t == "항구로");
            yield return null;
            Assert.That(voyage.PortStockId == stock + 1 && voyage.PortPacks == 0 && voyage.Coins == 80, Is.True);
        }

        [UnityTest]
        public IEnumerator SaveFailureNoticeOutlivesPageChange()
        {
            AtPort(100);
            yield return null;
            float until = (float)Read("vClock") + 1.5f;
            Write("toast", "저장 실패");
            Write("toastUntil", until);
            Write("vSaveWarning", until);
            Show("Outfit");
            Call("Tell", "강화 성공");
            Assert.That(Read("toast"), Is.EqualTo("저장 실패"));
            Assert.That(Read("toastUntil"), Is.EqualTo(until));

            // 다음 저장이 성공하면 다시 보통 문구가 나온다.
            Call("SaveGame");
            Call("Tell", "강화 성공");
            Assert.That(Read("toast"), Is.EqualTo("강화 성공"));
        }

        [UnityTest]
        public IEnumerator PortShopSurvivesReload()
        {
            Voyage voyage = AtPort(100);
            Call("VOpenPortShop");
            Assert.That(voyage.BuyMaterials(voyage.PortStockId, 0), Is.True);
            SaveBothSlots();
            string goods = JsonUtility.ToJson(voyage);
            yield return LoadScene();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(goods));

            // 상점 값만 망가진 기록은 상점만 비우고 보석과 재료를 살린다.
            Run.PortPacks = 50;
            SaveBothSlots();
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(Run.Coins == 80 && Run.Materials == 20 && Run.PortStockId == 0, Is.True);
        }
    }
}
