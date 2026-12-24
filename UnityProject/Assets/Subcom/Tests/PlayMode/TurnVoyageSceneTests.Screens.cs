using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        [UnityTest]
        public IEnumerator DeckOffersOnlyOwnedWeaponsAndReturnsToMain()
        {
            Call("OpenDeck");
            yield return WaitForScene("GyuruDeck");
            var deck = UnityEngine.Object.FindAnyObjectByType<GyuruDeck>();
            Assert.That(DeckValue(deck, "ownedCount"), Is.EqualTo(1));
            DeckCall(deck, "StepWeapon", 1);
            Assert.That(DeckValue(deck, "weapon"), Is.EqualTo(2), "보유하지 않은 무기는 고를 수 없다");
            DeckCall(deck, "CloseDeck");
            yield return WaitForScene("TurnVoyage");
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Port));
        }

        [UnityTest]
        public IEnumerator DeckVisitKeepsSavedFight()
        {
            yield return SailAndSettle();
            string saved = JsonUtility.ToJson(Battle);
            int transaction = Run.TransactionId;
            Call("SuspendFight");
            Call("OpenDeck");
            yield return WaitForScene("GyuruDeck");
            DeckCall(UnityEngine.Object.FindAnyObjectByType<GyuruDeck>(), "CloseDeck");
            yield return WaitForScene("TurnVoyage");
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(Leaf, Is.EqualTo("Home"));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(saved));
            Assert.That(Run.TransactionId, Is.EqualTo(transaction));
        }

        [UnityTest]
        public IEnumerator CascadeFallsWhileAttacking()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            string model = JsonUtility.ToJson(Battle);
            // 교환 연출(0.14초)이 끝나면 매치와 공격이 같은 순간에 시작한다.
            Send("AdvanceFightMotion", 0.15f);
            var board = (TurnEvent)Read("fightBoardEvent");
            var action = (TurnEvent)Read("fightEvent");
            Assert.That(board?.Kind, Is.EqualTo(TurnEventKind.Match));
            Assert.That(action.Kind, Is.Not.EqualTo(TurnEventKind.Swap));
            Assert.That(action.Kind, Is.Not.EqualTo(TurnEventKind.Match));
            Assert.That(action.Kind, Is.Not.EqualTo(TurnEventKind.Fall));
            Assert.That(Animating, Is.True, "재생 중에는 입력을 받지 않는다");
            yield return WaitForPlayback();
            Assert.That(Read("fightBoardEvent"), Is.Null);
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model), "재생은 모델을 바꾸지 않는다");
        }

        [UnityTest]
        public IEnumerator RewardNeedsExplicitChoice()
        {
            yield return SailAndSettle();
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = 0;
            }
            Battle.Target = -1;
            Battle.Won = true;
            yield return null;
            yield return null;
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            Assert.That(Read("vChoice"), Is.EqualTo(-1));
            Assert.That(Run.ChooseFirst(10), Is.True);
            Assert.That(Read("vPack"), Is.EqualTo(-1));
            Call("ConfirmPack");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Reward), "고르기 전에는 확정되지 않는다");
            Write("vPack", 0);
            int gold = Run.Gold + Run.Packs[0].Gold;
            Call("ConfirmPack");
            Assert.That(Run.Gold, Is.EqualTo(gold));
            Assert.That(Leaf, Is.EqualTo("Payout"));
            var lines = (IEnumerable)Read("vPayout");
            int count = 0;
            foreach (object line in lines)
            {
                count++;
                Assert.That(line.GetType().GetField("Icon").GetValue(line), Is.Not.Null, "지급 결과의 그림");
            }
            Assert.That(count, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator ShopBuysOnceAndRefusesWithoutGold()
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            voyage.Routes = new[] { StopKind.Shop };
            Assert.That(voyage.Enter(0), Is.True);
            voyage.Gold = 1000;
            Write("run", voyage);

            // 다섯 번째 칸은 포션 보장 칸이라 빈 가방에 바로 들어간다.
            int price = voyage.Price(voyage.Stock[4]);
            Call("VBuy", 4);
            Assert.That(voyage.Stock[4].Sold, Is.True);
            Assert.That(voyage.Gold, Is.EqualTo(1000 - price));
            Call("VBuy", 4);
            Assert.That(voyage.Gold, Is.EqualTo(1000 - price), "같은 상품을 두 번 사지 않는다");

            voyage.Gold = 0;
            Call("VBuy", 5);
            Assert.That(voyage.Stock[5].Sold, Is.False);
            Assert.That((string)Read("toast"), Does.Contain("부족"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MapZoomStaysWithinRoute()
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            Write("run", voyage);
            Call("VMapSync");
            Assert.That(Read("vMapZoom"), Is.EqualTo(1f));
            Call("MapShowAll");
            float all = (float)Read("vMapZoom");
            Assert.That(all, Is.LessThan(.4f), "10층 구간이 한 화면");
            Call("MapPinch", new Vector2(250, 400), new Vector2(350, 400));
            Call("MapPinch", new Vector2(100, 400), new Vector2(500, 400));
            Assert.That((float)Read("vMapZoom"), Is.GreaterThan(all));
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShopBuyAreaLeavesButtonColumnOut()
        {
            var area = (Rect)typeof(TurnVoyage).GetMethod("VShopBuyArea", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { 14f, 312f });
            Assert.That(area.x, Is.EqualTo(14 + 90), "그림은 정보");
            Assert.That(area.xMax, Is.EqualTo(14 + 195), "오른쪽은 잠금");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MapOverviewKeepsFloorNumbersClearOfNodes()
        {
            var voyage = new Voyage { TutorialDone = true };
            Assert.That(voyage.Start(77), Is.True);
            Write("run", voyage);
            Call("VMapSync");
            Call("MapShowAll");
            var label = (Rect)Call("MapFloorLabelRect", Voyage.SectionFloors);
            var column = (Vector2)Call("MapToView", new Vector2(300 - 186, 0));
            var size = (float)typeof(TurnVoyage).GetProperty("MapNodeSize", Hidden).GetValue(runner);
            Assert.That(label.xMax, Is.LessThan(column.x - size / 2));
            yield return null;
        }

        [UnityTest]
        public IEnumerator BoardDimsOnlyDuringEnemyAction()
        {
            yield return SailAndSettle();
            PropertyInfo dimmed = typeof(TurnVoyage).GetProperty("FightBoardDimmed", Hidden);
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(dimmed.GetValue(runner), Is.False, "아군 교환·낙하 중에는 판을 가리지 않는다");
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.EnemyAction, Text = "공격" });
            Assert.That(dimmed.GetValue(runner), Is.True);
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.EnemyEnd });
            Assert.That(dimmed.GetValue(runner), Is.False);
        }

        [UnityTest]
        public IEnumerator MapPreviewCannotDiscardPotion()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            yield return WaitForPlayback();
            Run.Potions[0] = 0;
            Call("VPrevious");
            int transaction = Run.TransactionId;
            Call("VDiscard", 0);
            Assert.That(Run.Potions[0], Is.EqualTo(0));
            Assert.That(Run.TransactionId, Is.EqualTo(transaction));
        }

        private static void ExpectTimeLog(int restored) =>
            LogAssert.Expect(LogType.Log, new Regex($@"^\[TurnFight\] .* difficulty=\d swaps=\d+ enemyTurns=\d+ lostHp=\d+ maxHp=\d+ fevers=\d+ cancels=\d+ relics=\S* restored={restored}$"));

        [UnityTest]
        public IEnumerator RestoredFightIsMarkedInTimeLog()
        {
            yield return SailAndSettle();
            ExpectTimeLog(0);
            Call("ReportFightTime");

            // 앱 이탈은 일시정지만 걸고 누계와 표시를 유지한다.
            Write("paused", false);
            Write("fightClock", 12.5f);
            Send("OnApplicationFocus", false);
            Assert.That(Read("fightClock"), Is.EqualTo(12.5f));
            ExpectTimeLog(0);
            Call("ReportFightTime");

            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            ExpectTimeLog(1);
            Call("ReportFightTime");

            yield return LoadScene();
            Assert.That(Battle, Is.Not.Null);
            ExpectTimeLog(1);
            Call("ReportFightTime");

            // 복원 표시는 다음 새 전투로 넘어가지 않는다.
            Call("BeginBattle");
            ExpectTimeLog(0);
            Call("ReportFightTime");
        }

        [UnityTest]
        public IEnumerator ResumedFightIsMarkedInTimeLog()
        {
            yield return SailAndSettle();
            Call("FightSelect", 0);
            Call("FightSwap", Battle.HintA, Battle.HintB);
            yield return WaitForPlayback();
            Call("VPrevious");
            Assert.That(Battle, Is.Null);
            Call("ResumeSavedFight");
            Assert.That(Battle, Is.Not.Null);
            ExpectTimeLog(1);
            Call("ReportFightTime");
        }
    }
}
