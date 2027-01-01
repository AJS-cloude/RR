using System.Collections.Generic;
using System.Collections;
using System;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 화면 전환 직후의 입력 잠금 검사다. vTapLock은 직접 넣지 않고 실제 동작이 걸게 한다.
        private const float TapGuard = .35f;

        private float LockLeft => (float)Read("vTapLock") - (float)Read("vClock");

        private List<(Rect area, string title, Action invoke)> Actions =>
            ((List<(Rect area, string title, Action invoke, Rect art)>)Read("vActions"))
                .ConvertAll(a => (a.area, a.title, a.invoke));

        private void Show(string page) =>
            Send("Go", Enum.Parse(typeof(TurnVoyage).GetField("leaf", Hidden).FieldType, page));

        // 버튼 목록은 화면을 그릴 때 만들어지므로 나타날 때까지 프레임을 넘긴다.
        private IEnumerator WaitForButton(Predicate<string> title)
        {
            float limit = Time.realtimeSinceStartup + 10;
            while (!Actions.Exists(a => title(a.title)))
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "버튼이 그려지지 않음");
                yield return null;
            }
        }

        // 누른 직후 프레임을 넘기지 않고 단언해야 남은 잠금 시간이 그대로다.
        private Rect Press(Predicate<string> title)
        {
            var button = Actions.Find(a => title(a.title));
            button.invoke();
            return button.area;
        }

        private void AssertJustLocked() => Assert.That(LockLeft, Is.EqualTo(TapGuard).Within(0.001f));

        private Voyage UseVoyage(bool shop)
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            if (shop)
            {
                voyage.Routes = new[] { StopKind.Shop };
                Assert.That(voyage.Enter(0), Is.True);
                voyage.Gold = 1000;
            }
            Write("run", voyage);
            return voyage;
        }

        [UnityTest]
        public IEnumerator SettleAskLocksBeforeOverlappingConfirm()
        {
            UseVoyage(false);
            Show("Continue");
            yield return WaitForButton(t => t == "항해 종료 후 정산");
            string model = JsonUtility.ToJson(Run);
            Rect ask = Press(t => t == "항해 종료 후 정산");
            Assert.That(Leaf, Is.EqualTo("ConfirmExit"));
            AssertJustLocked();
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model));

            // 잠금이 필요한 전제: 다음 화면의 확정 버튼이 같은 자리에 겹친다.
            yield return WaitForButton(t => t == "정산 확정");
            Assert.That(Actions.Find(a => a.title == "정산 확정").area.Overlaps(ask), Is.True);
        }

        [UnityTest]
        public IEnumerator SettleConfirmLocksResultScreen()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Gold = 100;
            int coins = voyage.Coins + voyage.Conversion(false) + voyage.Performance;
            Show("ConfirmExit");
            yield return WaitForButton(t => t == "정산 확정");
            Press(t => t == "정산 확정");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.Coins, Is.EqualTo(coins));
            Assert.That(Run.Settle(false), Is.False, "정산은 한 번만 반영한다");
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator LeavingShopLocksNextScreen()
        {
            UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "상점 나가기");
            Press(t => t == "상점 나가기");
            Assert.That(Run.Phase, Is.Not.EqualTo(VoyagePhase.Shop));
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator EnteringRouteLocksNextScreen()
        {
            UseVoyage(false);
            Show("Main");
            yield return WaitForButton(t => t.EndsWith(" 진입"));
            Press(t => t.EndsWith(" 진입"));
            Assert.That(Run.Phase, Is.Not.EqualTo(VoyagePhase.Map));
            AssertJustLocked();
        }

        private void Pointer2(bool down, bool up, Vector2 point) =>
            typeof(TurnVoyage).GetMethod("VPointer", Hidden).Invoke(runner, new object[] { down, up, point });

        private void MenuTap(Vector2 point)
        {
            Write("vTapLock", 0f);
            Pointer2(true, false, point);
            Pointer2(false, true, point);
        }

        [UnityTest]
        public IEnumerator ChoosingDifficultyLocksDeparture()
        {
            Write("run", new Voyage { TutorialDone = true });
            Show("Collection");
            yield return WaitForButton(t => t == "난이도 선택");
            Press(t => t == "난이도 선택");
            Assert.That(Leaf, Is.EqualTo("Difficulty"));
            AssertJustLocked();
        }

        [UnityTest]
        public IEnumerator PressDuringLockExtendsIt()
        {
            // 구매 직후 잠금으로 시작해 연장 여부만 확인한다.
            UseVoyage(true);
            Call("VBuy", 4);
            float end = (float)Read("vTapLock");
            Assert.That(Call("VTapLocked", false), Is.True);
            Assert.That(Read("vTapLock"), Is.EqualTo(end), "누르지 않으면 연장하지 않는다");

            for (int i = 1; i <= 5; i++)
            {
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(Call("VTapLocked", true), Is.True, $"{i}번째 누름");
                AssertJustLocked();
            }

            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(Call("VTapLocked", false), Is.False, "쉬면 풀린다");
        }

        [UnityTest]
        public IEnumerator MapOffersRestBeforeBoss()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = 9;
            voyage.Routes = new[] { StopKind.Boss };
            // 휴식 줄은 층이 아니며 9층과 10층 사이에 한 줄을 차지한다.
            float boss = (float)Call("MapFloorY", 10);
            float ninth = (float)Call("MapFloorY", 9);
            Assert.That(ninth - boss, Is.EqualTo(340f).Within(0.001f));
            Assert.That((float)Call("MapFloorY", 8) - ninth, Is.EqualTo(170f).Within(0.001f));

            Show("Main");
            yield return WaitForButton(t => t.EndsWith(" 진입"));
            Assert.That(Actions.Exists(a => a.title == "휴식 진입"), Is.True);
            Press(t => t == "휴식 진입");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Rest));
            Assert.That(Run.Floor, Is.EqualTo(9));
        }

        [UnityTest]
        public IEnumerator ScreenChangeDropsHeldPress()
        {
            UseVoyage(false);
            Write("vHeld", true);
            Show("Continue");
            Assert.That(Read("vHeld"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator InputIsIgnoredRightAfterScreenChange()
        {
            UseVoyage(false);
            Show("Continue");
            Write("vHeld", true);
            string model = JsonUtility.ToJson(Run);
            typeof(TurnVoyage).GetMethod("VHandle", Hidden).Invoke(runner, null);
            Assert.That(Read("vHeld"), Is.False);
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model));
            yield return null;
        }
    }
}
