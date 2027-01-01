using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 장비 보관함은 착용하지 않은 장비만 보인다. 누르기는 Inventory의 실제 번호로 이어져야 한다.
    public sealed partial class TurnVoyageSceneTests
    {
        private static Outfit Gear(int slot, int grade) => new()
        {
            Slot = slot, Grade = grade, Options = new[] { 0, 1, 2 }[..(grade / 2 + 1)], Locked = new bool[grade / 2 + 1]
        };

        // 착용 중인 것이 목록의 처음·가운데·끝에 섞이도록 둔다. 착용하지 않은 것은 1, 2, 4, 5, 7이다.
        private Voyage WithMixedGear()
        {
            Voyage voyage = AtPort(500);
            foreach (int slot in new[] { 0, 0, 1, 1, 2, 3, 4, 4, 2 })
            {
                voyage.Inventory.Add(Gear(slot, 4));
            }
            voyage.Equipped = new[] { 0, 3, 8, -1, 6 };
            Assert.That(voyage.IsValid(), Is.True);
            return voyage;
        }

        private List<string> LockerTitles(string start) =>
            Actions.FindAll(a => a.title.StartsWith(start) && a.title != "장착 해제").ConvertAll(a => a.title);

        [UnityTest]
        public IEnumerator LockerListsOnlyUnwornGear()
        {
            Voyage voyage = WithMixedGear();
            Show("Outfit");
            yield return WaitForButton(t => t.StartsWith("보관함"));
            yield return ShootSizes("outfit");
            Show("Locker");
            yield return WaitForButton(t => t == "내 장비로");
            yield return ShootSizes("locker-mixed");
            Assert.That(LockerTitles("장착"), Is.EqualTo(new[] { "장착1", "장착2", "장착4" }), "버튼까지 보이는 세 줄");
            Assert.That(Actions.Find(a => a.title == "장착1").area.y, Is.EqualTo(166 + 149), "첫 줄부터 채운다");
            Assert.That(Actions.Find(a => a.title == "장착2").area.y, Is.EqualTo(166 + 149 + 255), "빠진 장비의 자리를 비우지 않는다");

            Write("vScroll", 9999f);
            yield return null;
            yield return null;
            Assert.That(Read("vScroll"), Is.EqualTo(5 * 255 - 890f), "스크롤 높이도 보이는 수를 따른다");
            Assert.That(LockerTitles("장착")[^1], Is.EqualTo("장착7"));

            Show("Outfit");
            yield return Click("보관함   ·   장비 5개");
            Assert.That(Leaf, Is.EqualTo("Locker"));
            yield return CheckTouch("Locker", "장착1");
        }

        [UnityTest]
        public IEnumerator LockerButtonsUseInventoryIndex()
        {
            Voyage voyage = WithMixedGear();
            Outfit target = voyage.Inventory[4];
            Outfit worn = voyage.Inventory[8];
            Show("Locker");
            yield return Click("분해4");
            Assert.That(Leaf, Is.EqualTo("Recycle"));
            Assert.That(Read("vShelf"), Is.EqualTo(4));
            yield return Click("분해 확정");
            Assert.That(voyage.Inventory.Contains(target), Is.False);
            Assert.That(voyage.Inventory[voyage.Equipped[2]], Is.SameAs(worn), "착용 중인 장비는 그대로다");

            Outfit next = voyage.Inventory[1];
            yield return Click("장착1");
            Assert.That(voyage.Inventory[voyage.Equipped[0]], Is.SameAs(next));
            Assert.That(Leaf, Is.EqualTo("Outfit"));
            Show("Locker");
            yield return WaitForButton(t => t == "장착0");
            Assert.That(Has("장착1"), Is.False, "바꿔 낀 장비가 목록에서 자리를 바꾼다");
        }

        [UnityTest]
        public IEnumerator UnequipMovesGearToLocker()
        {
            Voyage voyage = WithMixedGear();
            Write("vSlot", 0);
            Show("Outfit");
            yield return CheckTouch("Outfit", "장착 해제");
            yield return Click("장착 해제");
            Assert.That(voyage.Equipped[0], Is.EqualTo(-1));
            Assert.That(Leaf, Is.EqualTo("Outfit"));
            yield return WaitForButton(t => t == "보관함   ·   장비 6개");
            Assert.That(Has("장착 해제"), Is.False, "빈 부위에서는 누를 수 없다");
            Show("Locker");
            yield return WaitForButton(t => t == "장착0");

            yield return LoadScene();
            Assert.That(Run.Equipped[0], Is.EqualTo(-1), "해제는 바로 저장한다");
            Assert.That(Run.Inventory.Count, Is.EqualTo(9));
        }

        [UnityTest]
        public IEnumerator LockerSaysEmptyWhenNothingIsStored()
        {
            Voyage voyage = AtPort(500);
            Show("Locker");
            yield return WaitForButton(t => t == "내 장비로");
            yield return ShootSizes("locker-none");
            string noneStored = (string)typeof(TurnVoyage).GetProperty("VLockerNotice", Hidden)?.GetValue(runner);

            for (int slot = 0; slot < 5; slot++)
            {
                voyage.Inventory.Add(Gear(slot, 2));
                voyage.Equipped[slot] = slot;
            }
            Assert.That(voyage.IsValid(), Is.True);
            yield return null;
            yield return null;
            yield return ShootSizes("locker-allworn");
            UseVoyage(false);
            Show("Supplies");
            yield return WaitForButton(t => t == "돌아가기");
            yield return ShootSizes("supplies-empty");
            Write("run", voyage);
            Show("Locker");
            yield return WaitForButton(t => t == "내 장비로");

            Assert.That(noneStored, Is.EqualTo("비어 있음"), "장비가 없을 때");
            Assert.That(Value("VLockerNotice"), Is.EqualTo("비어 있음"), "전부 착용했을 때");
            Assert.That(LockerTitles("장착"), Is.Empty);
            Assert.That(LockerTitles("분해"), Is.Empty);
            Show("Outfit");
            yield return WaitForButton(t => t == "보관함   ·   장비 0개");

            voyage.Inventory.Add(Gear(0, 2));
            Assert.That(Value("VLockerNotice"), Is.Empty, "하나라도 있으면 안내가 없다");
        }
    }
}
