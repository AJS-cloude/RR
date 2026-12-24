using System.Collections.Generic;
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
        public IEnumerator WeaponClaimShowsOwnedWeaponsAndReplacesPickedOne()
        {
            Voyage voyage = UseVoyage(true);
            voyage.Weapons.Clear();
            for (int i = 0; i < 6; i++)
            {
                voyage.Weapons.Add(new VoyageWeapon { Code = i * 5 + 1, Element = (Subcom.Realtime.Element)(i % 5) });
            }
            voyage.Weapons[4].Charge = 2;
            voyage.Gold = 9999;
            voyage.Stock[0].Kind = ProductKind.Weapon;
            voyage.Stock[0].Code = 18;
            Show("Main");
            yield return WaitForButton(t => t == "정보");
            Press(t => t == "정보");
            yield return WaitForButton(t => t == "×");
            yield return Shoot("weapon-info");
            Press(t => t == "×");
            Write("vTapLock", 0f);
            Send("VBuy", 0);
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Claim));
            yield return WaitForButton(t => t == "교체4");
            Assert.That(Actions.FindAll(a => a.title.StartsWith("교체")).Count, Is.EqualTo(6), "고르기 전에는 확정할 수 없다");
            Press(t => t == "교체4");
            yield return WaitForButton(t => t == "교체 확정");
            yield return Shoot("weapon-claim");
            Press(t => t == "교체 확정");
            Assert.That(voyage.Weapons[4].Code, Is.EqualTo(18));
            Assert.That(voyage.Weapons.Count, Is.EqualTo(6));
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
        public IEnumerator FullRewardPackShowsOneRowAndOnlyBlankAreaSelects()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Packs.Add(new RewardPack { Gold = 40 });
            var full = new RewardPack { Gold = 120, Coins = 40 };
            for (int i = 0; i < 3; i++)
            {
                full.Items.Add(new Product { Kind = ProductKind.Potion, Code = i });
            }
            full.Relics.AddRange(new[] { 1, 6, 9 });
            voyage.Packs.Add(full);
            voyage.Phase = VoyagePhase.Reward;
            Show("Main");
            yield return WaitForButton(t => t == "묶음1");
            Rect row = Actions.Find(a => a.title == "묶음1").area;
            string[] names = { "아이템1_0", "아이템1_1", "아이템1_2", "후보1_0", "후보1_1", "후보1_2" };
            var pictures = new List<Rect>();
            foreach (string name in names)
            {
                Assert.That(Actions.Exists(a => a.title == name), Is.True, name);
                pictures.Add(Actions.Find(a => a.title == name).area);
            }
            for (int i = 0; i < pictures.Count; i++)
            {
                Assert.That(pictures[i].y, Is.EqualTo(pictures[0].y), "한 줄");
                Assert.That(row.Contains(pictures[i].min) && row.Contains(pictures[i].max), Is.True, names[i]);
                for (int j = i + 1; j < pictures.Count; j++)
                {
                    Assert.That(pictures[i].Overlaps(pictures[j]), Is.False, $"{names[i]}, {names[j]}");
                }
            }

            int[] codes = { 0, 1, 2, 1, 6, 9 };
            for (int i = 0; i < pictures.Count; i++)
            {
                yield return WaitForButton(t => t == names[i]);
                MenuTap(pictures[i].center);
                var shown = (Product)Read("vInfo");
                Assert.That(shown.Kind, Is.EqualTo(i < 3 ? ProductKind.Potion : ProductKind.Relic), names[i]);
                Assert.That(shown.Code, Is.EqualTo(codes[i]), names[i]);
                Assert.That(Read("vPack"), Is.EqualTo(-1), "그림은 묶음을 고르지 않는다");
                yield return WaitForButton(t => t == "×");
                Write("vTapLock", 0f);
                Press(t => t == "×");
            }

            yield return WaitForButton(t => t == "묶음1");
            MenuTap(new Vector2(row.x + 30, row.y + 15));
            Assert.That(Read("vPack"), Is.EqualTo(1));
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
    }
}
