using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 첫 항해 안내 검사다. 버튼 동작을 직접 부르지 않고 실제 누름 처리(VPointer, FightPointer)를 지난다.
        private object Value(string property) =>
            typeof(TurnVoyage).GetProperty(property, Hidden).GetValue(runner);

        private string Lesson => Value("FightLessonNow").ToString();

        private Rect LessonRect => RectOf("FightLessonRect", Value("FightLessonNow"));

        // RR_SHOT_DIR을 준 실행에서만 화면을 남긴다.
        private static IEnumerator Shoot(string name)
        {
            string folder = Environment.GetEnvironmentVariable("RR_SHOT_DIR");
            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
            yield return null;
            yield return null;
        }

        // 화면 전체를 40 간격으로 눌러 본다. 안내한 버튼 밖에서는 화면도 기록도 바뀌지 않아야 한다.
        private void AssertOnlyGuidedAreaResponds(string label)
        {
            string page = Leaf;
            string model = JsonUtility.ToJson(Run);
            var areas = Actions.ConvertAll(a => a.area);
            Assert.That(areas, Is.Not.Empty, label);
            for (float y = 20; y < 1200; y += 40)
            {
                for (float x = 20; x < 600; x += 40)
                {
                    var point = new Vector2(x, y);
                    if (areas.Exists(a => a.Contains(point)))
                    {
                        continue;
                    }
                    MenuTap(point);
                    Assert.That(Leaf, Is.EqualTo(page), $"{label} {point}");
                    Assert.That(Read("vInfo"), Is.Null, $"{label} {point}");
                }
            }
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model), label);
        }

        private IEnumerator TapGuided(string title, int count = 1)
        {
            yield return WaitForButton(t => t == title);
            yield return Shoot(title.Replace(" ", ""));
            Assert.That(Actions.Count, Is.EqualTo(count), title + " 말고 누를 수 있는 것이 없다");
            AssertOnlyGuidedAreaResponds(title);
            MenuTap(Actions.Find(a => a.title == title).area.center);
        }

        private void AssertLessonBlocksOthers()
        {
            string lesson = Lesson;
            string fight = JsonUtility.ToJson(Battle);
            object speed = Read("speed");
            Rect spot = LessonRect;
            Rect pause = StaticRect("FightPauseHit");
            Rect skip = FightArea("FightSkipRect");
            Assert.That(skip.Overlaps(spot), Is.False, lesson + ": 건너뛰기가 안내한 곳을 가리지 않는다");
            for (float y = 20; y < 1200; y += 40)
            {
                for (float x = 20; x < 600; x += 40)
                {
                    var point = new Vector2(x, y);
                    if (spot.Contains(point) || pause.Contains(point) || skip.Contains(point))
                    {
                        continue;
                    }
                    Tap(point);
                    Assert.That(Popup, Is.EqualTo("None"), $"{lesson} {point}");
                    Assert.That(Read("fightChosen"), Is.EqualTo(-1), $"{lesson} {point}");
                }
            }
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight), lesson);
            Assert.That(Read("speed"), Is.EqualTo(speed), lesson);
            Assert.That(Lesson, Is.EqualTo(lesson));
        }

        // 강조한 자리는 그 단계가 입력을 받는 자리와 같고, 그 안에 눌러야 할 그림이 들어 있어야 한다.
        private void AssertSpotIsInput(string lesson)
        {
            Rect spot = LessonRect;
            Rect expected;
            switch (lesson)
            {
                case "Runes":
                    expected = StaticRect("FightHelpHit");
                    Assert.That(HoverAt(spot.min + Vector2.one), Is.EqualTo(StaticRect("FightHelpRect")), "호버는 버튼 그림만");
                    break;
                case "Intent":
                    expected = RectOf("EnemyIntentRect", 0);
                    for (int i = 1; i < Battle.Enemies.Length; i++)
                    {
                        Rect next = RectOf("EnemyIntentRect", i);
                        expected = Rect.MinMaxRect(Mathf.Min(expected.x, next.x), Mathf.Min(expected.y, next.y),
                            Mathf.Max(expected.xMax, next.xMax), Mathf.Max(expected.yMax, next.yMax));
                    }
                    break;
                case "Fever":
                    expected = StaticRect("FightFeverRect");
                    expected.y += (float)Value("FightUpperShift");
                    break;
                case "EndTurn":
                    expected = StaticRect("FightEndRect");
                    expected.y += (float)Value("FightExtraHeight");
                    break;
                case "Target":
                    expected = RectOf("EnemyTouchRect", 0);
                    foreach (string art in new[] { "EnemyIntentRect", "FightEnemyLifeRect" })
                    {
                        Rect inside = RectOf(art, 0);
                        Assert.That(spot.Contains(inside.min) && spot.Contains(inside.max - Vector2.one * .1f), Is.True, art);
                    }
                    break;
                default:
                    Vector2 a = CellCenter(Battle.HintA);
                    Vector2 b = CellCenter(Battle.HintB);
                    Vector2 cell = RectOf("FightCellRect", Battle.HintA).size;
                    expected = Rect.MinMaxRect(Mathf.Min(a.x, b.x) - cell.x / 2, Mathf.Min(a.y, b.y) - cell.y / 2,
                        Mathf.Max(a.x, b.x) + cell.x / 2, Mathf.Max(a.y, b.y) + cell.y / 2);
                    break;
            }
            Assert.That(Vector2.Distance(spot.min, expected.min), Is.LessThan(.01f), lesson);
            Assert.That(Vector2.Distance(spot.max, expected.max), Is.LessThan(.01f), lesson);
        }

        private IEnumerator PlayLesson(string lesson, bool popup)
        {
            yield return WaitForPlayback();
            Write("paused", false);
            Assert.That(Lesson, Is.EqualTo(lesson));
            AssertSpotIsInput(lesson);
            yield return Shoot("Fight" + lesson);
            Write("paused", false);
            AssertLessonBlocksOthers();
            if (lesson == "Water" || lesson == "Wind" || lesson == "Free")
            {
                DragHint();
                yield break;
            }
            string before = JsonUtility.ToJson(Battle);
            Tap(LessonRect.center);
            if (lesson == "Fever")
            {
                Assert.That(Battle.InFever, Is.True, "누르면 FEVER가 시작된다");
                yield break;
            }
            Assert.That((float)Read("fightNoticeUntil"), Is.LessThanOrEqualTo((float)Read("fightClock")), "다음 지시를 가리지 않는다");
            if (lesson != "Target")
            {
                Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(before), lesson + ": 확인 단계는 전투를 바꾸지 않는다");
                Assert.That(Lesson, Is.Not.EqualTo(lesson));
            }
            if (popup)
            {
                Assert.That(Popup, Is.Not.EqualTo("None"), lesson);
                yield return Shoot("Fight" + lesson + "Open");
                Write("paused", false);
                Tap(FightArea("FightCloseRect").center);
                Assert.That(Popup, Is.EqualTo("None"), lesson);
            }
        }

        private Vector2 CellCenter(int cell) =>
            RectOf("FightCellRect", cell).center + FightArea("FightBoardRect").position;

        private void DragHint()
        {
            Vector2 from = CellCenter(Battle.HintA);
            Vector2 to = CellCenter(Battle.HintB);
            int moves = Battle.Moves;
            // 안내한 칸에서 시작해도 반대쪽으로 끌면 교환하지 않는다.
            Pointer(true, false, from);
            Pointer(false, true, from * 2 - to);
            Assert.That(Battle.Moves, Is.EqualTo(moves), "다른 칸과는 바꾸지 않는다");
            Pointer(true, false, from);
            Pointer(false, true, to);
            Assert.That(Animating, Is.True, "안내한 두 칸은 바뀐다");
        }

        [UnityTest]
        public IEnumerator FirstVoyageLeadsThroughEveryTapInOrder()
        {
            Show("Main");
            for (int i = 0; i < StoryBook.Lines("port.card").Length; i++)
            {
                yield return null;
                yield return null;
                yield return TapGuided("안내카드");
            }
            yield return TapGuided("첫 항해 시작");
            Assert.That(Battle.Training, Is.True, "훈련 섬이 먼저다");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Port), "훈련은 항해가 아니다");
            string record = JsonUtility.ToJson(Run);

            yield return PlayLesson("Intent", false);
            yield return PlayLesson("Target", false);
            Assert.That(Battle.Target, Is.EqualTo(0));
            yield return PlayLesson("Runes", true);
            yield return PlayLesson("Water", false);
            yield return PlayLesson("Wind", false);
            yield return PlayLesson("EndTurn", false);
            yield return PlayLesson("Free", false);
            yield return WaitForPlayback();
            Assert.That(Battle.Turn, Is.EqualTo(2), "적 차례를 겪고 다시 내 차례가 된다");
            yield return PlayLesson("Fever", false);
            yield return WaitForPlayback();
            Write("paused", false);
            Assert.That(Lesson, Is.EqualTo("None"), "FEVER 중에는 자유롭게 조작한다");
            yield return Shoot("FightTrainingFever");
            Write("paused", false);
            Assert.That(Battle.Swap(Battle.HintA, Battle.HintB), Is.True);
            Assert.That(Battle.Tick(30), Is.True);
            Assert.That(Battle.Won, Is.True, "일괄 공격으로 끝난다");
            yield return WaitForButton(t => t == "권총을 들고 출항");
            Assert.That(Battle, Is.Null);
            Assert.That(Leaf, Is.EqualTo("Tutorial"));
            Assert.That(Run.Trained, Is.True);
            Run.Trained = false;
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(record), "훈련 결과는 항해에 남지 않는다");
            Run.Trained = true;

            yield return Shoot("Depart");
            MenuTap(Actions.Find(a => a.title == "권총을 들고 출항").area.center);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(Run.Floor, Is.EqualTo(1));
            Assert.That(Battle.Training, Is.False);
            Assert.That(Battle.TutorialStep, Is.EqualTo(-1), "1층은 보통 전투다");
        }

        [UnityTest]
        public IEnumerator FirstRewardLeadsToFirstRoute()
        {
            yield return SailAndSettle();
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = 0;
            }
            Battle.Target = -1;
            Battle.Won = true;
            yield return WaitForButton(t => t == "무기0");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            yield return TapGuided("무기0", 2);
            yield return WaitForButton(t => t.EndsWith("장착 확정"));
            yield return Shoot("Equip");
            Assert.That(Actions.Exists(a => a.title == "무기10"), Is.True, "확정 전에는 다시 고를 수 있다");
            MenuTap(Actions.Find(a => a.title.EndsWith("장착 확정")).area.center);
            yield return WaitForButton(t => t == "전투 보상 확인");
            yield return Shoot("Equipped");
            MenuTap(Actions.Find(a => a.title == "전투 보상 확인").area.center);
            yield return TapGuided("묶음0");
            yield return WaitForButton(t => t == "선택한 묶음 확정");
            yield return Shoot("Take");
            MenuTap(Actions.Find(a => a.title == "선택한 묶음 확정").area.center);
            yield return WaitForButton(t => t == "확인하고 항로로");
            yield return Shoot("Payout");
            MenuTap(Actions.Find(a => a.title == "확인하고 항로로").area.center);

            yield return WaitForButton(t => t == "길0");
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Map));
            // 강조하는 길의 누름 영역은 지도에 그린 칸 그림을 덮는다.
            float node = (float)typeof(TurnVoyage).GetProperty("MapNodeSize", Hidden).GetValue(runner);
            Rect map = StaticRect("VMapRect");
            for (int i = 0; i < Run.Routes.Length; i++)
            {
                Vector2 center = map.position + (Vector2)Call("MapToView", (Vector2)Call("MapChoicePoint", i));
                Rect link = Actions.Find(a => a.title == "길" + i).area;
                Assert.That(link.Contains(center - Vector2.one * (node / 2 - 1)), Is.True, "길" + i);
                Assert.That(link.Contains(center + Vector2.one * (node / 2 - 1)), Is.True, "길" + i);
            }
            yield return TapGuided("길0", Run.Routes.Length);
            yield return WaitForButton(t => t.EndsWith(" 진입"));
            yield return Shoot("Enter");
            Assert.That(Run.Seen(StoryTip.Map), Is.False);
            MenuTap(Actions.Find(a => a.title.EndsWith(" 진입")).area.center);
            Assert.That(Run.Phase, Is.Not.EqualTo(VoyagePhase.Map));
            Assert.That(Run.Seen(StoryTip.Map), Is.True, "첫 항로에 들어가면 안내가 끝난다");
        }

        [UnityTest]
        public IEnumerator ButtonsBehindDimNeitherPressNorLookPressed()
        {
            MethodInfo reach = typeof(TurnVoyage).GetMethod("VReachable", Hidden);
            bool Reachable(string title) => (bool)reach.Invoke(runner, new object[] { title });
            UseVoyage(true);
            Show("Main");
            yield return WaitForButton(t => t == "상점 나가기");
            Rect leave = Actions.Find(a => a.title == "상점 나가기").area;
            Assert.That(Reachable("상점 나가기"), Is.True);

            Call("VOpenInfo", new Product { Kind = ProductKind.Potion }, -1);
            yield return WaitForButton(t => t == "×");
            string model = JsonUtility.ToJson(Run);
            MenuTap(leave.center);
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(model));
            Assert.That(Read("vInfo"), Is.Not.Null);
            Write("vBehind", true);
            Assert.That(Reachable("상점 나가기"), Is.False, "팝업 아래를 그리는 동안에는 눌린 모양이 없다");
            Write("vBehind", false);

            Write("run", new Voyage());
            Show("Main");
            yield return WaitForButton(t => t == "안내카드");
            Assert.That(Reachable("첫 항해 시작"), Is.False);
            Assert.That(Reachable("설정"), Is.False);
        }
    }
}
