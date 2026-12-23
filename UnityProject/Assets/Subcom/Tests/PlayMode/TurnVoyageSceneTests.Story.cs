using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 튜토리얼과 1회 안내 검사다.
        [UnityTest]
        public IEnumerator NewRecordKeepsItsStarterElement()
        {
            int roll = Run.StarterRoll;
            Assert.That(roll, Is.InRange(1, 5));
            for (int i = 0; i < 3; i++)
            {
                yield return LoadScene();
                Assert.That(Run.StarterRoll, Is.EqualTo(roll), "다시 열어도 새로 정하지 않는다");
                Assert.That(Read("vReadOnly"), Is.False, "뽑은 속성의 기록을 읽을 수 있다");
            }
            for (int i = 0; i < 5; i++)
            {
                var element = (Realtime.Element)i;
                Assert.That(Run.Known(2, element), Is.EqualTo(element == Run.StarterElement), "등록 " + element);
            }
            yield return SailAndSettle();
            Assert.That(Run.Weapons[0].Element, Is.EqualTo(Run.StarterElement));
            Assert.That(Battle.Weapons[0].Element, Is.EqualTo(Run.StarterElement));
        }

        [UnityTest]
        public IEnumerator FirstMainCardsHideButtonsUntilAllRead()
        {
            Show("Main");
            int cards = StoryBook.Lines("port.card").Length;
            for (int i = 0; i < cards; i++)
            {
                yield return WaitForButton(t => t == "안내카드");
                Assert.That(Actions.Count, Is.EqualTo(1), "카드 아래의 버튼은 눌리지 않는다");
                Assert.That(Run.Seen(StoryTip.Port), Is.False);
                Press(t => t == "안내카드");
                AssertJustLocked();
            }
            Assert.That(Run.Seen(StoryTip.Port), Is.True);
            yield return WaitForButton(t => t == "첫 항해 시작");
            Assert.That(Actions.Exists(a => a.title == "안내카드"), Is.False);

            yield return LoadScene();
            Assert.That(Run.Seen(StoryTip.Port), Is.True, "다시 보이지 않는다");
        }

        [UnityTest]
        public IEnumerator GuidedSwapOutsideHintExplainsAndCostsNothing()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            string model = JsonUtility.ToJson(Battle);
            int size = Battle.Size;
            int other = 0;
            while (other % size == size - 1 || (other == Battle.HintA && other + 1 == Battle.HintB) ||
                (other == Battle.HintB && other + 1 == Battle.HintA))
            {
                other++;
            }
            Call("FightSwap", other, other + 1);
            Assert.That(Read("fightNotice"), Is.EqualTo(StoryBook.Line("fight.hintOnly")));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
        }

        [UnityTest]
        public IEnumerator TipIsSavedOnNextInputButNotOnPause()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            Assert.That(Read("run"), Is.SameAs(voyage));
            Send("OnApplicationPause", true);
            Assert.That(voyage.Seen(StoryTip.Shop), Is.False, "일시정지는 본 것으로 치지 않는다");
            int transaction = voyage.TransactionId;
            Invoke("VNoteTip");
            Assert.That(voyage.Seen(StoryTip.Shop), Is.True);
            Assert.That(voyage.TransactionId, Is.EqualTo(transaction));

            yield return LoadScene();
            Assert.That(Run.Seen(StoryTip.Shop), Is.True);
            Assert.That(Run.Seen(StoryTip.Rest), Is.False);
        }

        [UnityTest]
        public IEnumerator TipIsNotRecordedFromAnotherPage()
        {
            Voyage voyage = UseVoyage(true);
            Show("Supplies");
            Invoke("VNoteTip");
            Assert.That(voyage.SeenTips, Is.EqualTo(0));
            yield return null;
        }
    }
}
