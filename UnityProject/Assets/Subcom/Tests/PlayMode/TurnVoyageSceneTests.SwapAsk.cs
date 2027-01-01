using System.Collections;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 메인 무기를 보조 자리로 내리는 확인 창. 이번 항해의 룬이 파편 예정이 될 때만 연다(R-AC16의 순서 바꾸기).
    public sealed partial class TurnVoyageSceneTests
    {
        private static Vector2 WeaponSlot(int index) => new(18 + index * 94 + 44, 990 + 46);

        // 권총(메인)에 이번 항해의 물·번개 룬을 끼우고 보조 무기 둘을 든 지도.
        private Voyage AtMapWithMainRunes()
        {
            Voyage voyage = UseVoyage(false);
            voyage.MarkSeen(StoryTip.Map);
            voyage.Registered[5] = true;
            voyage.Registered[15] = true;
            voyage.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
            voyage.Weapons.Add(new VoyageWeapon { Code = 3, Sockets = new RuneSockets(1) });
            Rune water = voyage.Pouch.Gain(Element.Water, 2, true);
            Rune bolt = voyage.Pouch.Gain(Element.Lightning, 1, true);
            Assert.That(voyage.SocketWeapon(0, 0, water.Id), Is.EqualTo(RuneResult.Done));
            Assert.That(voyage.SocketWeapon(0, 1, bolt.Id), Is.EqualTo(RuneResult.Done));
            Assert.That(voyage.IsValid(), Is.True);
            Show("Main");
            return voyage;
        }

        private void DragWeapon(int from, int to)
        {
            Write("vTapLock", 0f);
            Pointer2(true, false, WeaponSlot(from));
            Pointer2(false, true, WeaponSlot(to));
        }

        private int[] WeaponCodes => Run.Weapons.ConvertAll(w => w.Code).ToArray();

        [UnityTest]
        public IEnumerator DraggingMainWeaponDownAsksFirst()
        {
            Voyage voyage = AtMapWithMainRunes();
            Invoke("SaveGame");
            yield return WaitForButton(t => t == "정렬0");
            string model = JsonUtility.ToJson(voyage);
            string stored = Stored();

            DragWeapon(0, 1);
            AssertJustLocked();
            yield return CheckTouch("SwapAsk", "순서 바꾸기");
            yield return ShootSizes("swap-ask");
            Assert.That(Actions.ConvertAll(a => a.title), Is.EquivalentTo(new[] { "취소", "순서 바꾸기" }), "뒤 화면은 눌리지 않는다");
            Rect cancel = Actions.Find(a => a.title == "취소").area;
            for (int i = 0; i < 6; i++)
            {
                Assert.That(cancel.Contains(WeaponSlot(i)), Is.True, $"무기 칸 {i}을 연달아 누르면 취소다");
            }
            MenuTap(new Vector2(300, 500));
            DragWeapon(0, 1);
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model), "확인 전에는 바꾸지 않는다");

            yield return Click("취소");
            AssertJustLocked();
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            Assert.That(Stored(), Is.EqualTo(stored), "취소는 저장도 하지 않는다");
            yield return WaitForButton(t => t == "정렬0");

            DragWeapon(0, 1);
            yield return WaitForButton(t => t == "순서 바꾸기");
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Main"), "뒤로 가기는 창만 닫는다");
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            yield return WaitForButton(t => t == "정렬0");
        }

        [UnityTest]
        public IEnumerator ConfirmedSwapMarksRunesAndSaves()
        {
            Voyage voyage = AtMapWithMainRunes();
            // 정렬은 보조 무기를 먼저 눌러도 메인이 내려가면 묻는다.
            yield return Click("정렬2");
            yield return Click("정렬0");
            yield return Click("순서 바꾸기");
            Assert.That(WeaponCodes, Is.EqualTo(new[] { 3, 1, 2 }));
            Assert.That(voyage.Pouch.Runes.TrueForAll(r => r.Marked && r.Gained), Is.True, "파편 예정");
            Assert.That(Read("toast"), Is.EqualTo("무기 순서를 바꿨습니다"));
            AssertJustLocked();

            yield return ReopenAtSavedScreen();
            Assert.That(WeaponCodes, Is.EqualTo(new[] { 3, 1, 2 }));
            Assert.That(Run.Pouch.Runes.TrueForAll(r => r.Marked), Is.True);
            yield return WaitForButton(t => t == "정렬0");
            DragWeapon(2, 0);
            Assert.That(WeaponCodes, Is.EqualTo(new[] { 2, 1, 3 }), "새 메인에 이번 항해의 룬이 없으면 묻지 않는다");
            Assert.That(Run.Settle(false), Is.True);
            Assert.That(Run.Pouch.Runes.Count == 2 && Run.Pouch.Fragments == 0, Is.True, "다시 메인에 두면 가진다");
        }

        [UnityTest]
        public IEnumerator SwapWithoutRunesAtRiskDoesNotAsk()
        {
            AtMapWithMainRunes();
            yield return WaitForButton(t => t == "정렬0");
            DragWeapon(1, 2);
            Assert.That(WeaponCodes, Is.EqualTo(new[] { 2, 3, 1 }), "보조끼리");

            Run.Pouch.Runes.ForEach(r => r.Gained = false);
            yield return WaitForButton(t => t == "정렬0");
            DragWeapon(0, 1);
            Assert.That(WeaponCodes, Is.EqualTo(new[] { 3, 2, 1 }), "원래 갖고 있던 룬은 잃지 않는다");
            Assert.That(Run.Pouch.Runes.Exists(r => r.Marked), Is.False);
        }
    }
}
