using System;
using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 룬 도움말(버튼·길게 누르기)과 무기 칸의 스킬 모양 도식 검사다.
    public sealed partial class TurnVoyageSceneTests
    {
        private Vector2 BoardPoint(int cell) =>
            FightArea("FightBoardRect").position + RectOf("FightCellRect", cell).center;

        private void Hold(Vector2 point, float seconds)
        {
            for (float t = 0; t < seconds - 0.001f; t += 0.1f)
            {
                Call("TickFightHold", 0.1f, point);
            }
        }

        [UnityTest]
        public IEnumerator HelpButtonOpensWindowThatFitsAndKeepsFeverRunning()
        {
            EnterFight();
            runner.enabled = false;
            Rect hit = StaticRect("FightHelpHit");
            Assert.That(hit.width >= 80 && hit.height >= 80, Is.True);
            Assert.That(hit.Overlaps(StaticRect("FightSpeedHit")), Is.False);
            Assert.That(hit.Overlaps(StaticRect("FightPauseHit")), Is.False);
            string model = JsonUtility.ToJson(Battle);
            foreach (float extra in LayoutHeights)
            {
                SetExtraHeight(extra);
                SetPopup("None");
                Tap(hit.center);
                Assert.That(Popup, Is.EqualTo("Help"), "E=" + extra);
                Rect panel = FightArea("FightHelpPanel");
                Rect close = FightArea("FightCloseRect");
                Assert.That(panel.yMin >= 0 && panel.yMax <= 1200 + extra, Is.True, "E=" + extra);
                Assert.That(close.yMin >= panel.yMin && close.yMax <= panel.yMax, Is.True, "E=" + extra);
                Tap(close.center);
                Assert.That(Popup, Is.EqualTo("None"), "E=" + extra);
            }
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));

            Battle.Fever = 0;
            Battle.FeverSeconds = 5;
            Tap(hit.center);
            Send("TickFight", 0.1f);
            Assert.That(Battle.FeverSeconds, Is.EqualTo(4.9f).Within(0.001f), "다른 정보 창처럼 시간이 흐른다");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LongPressOpensHelpWithoutDisturbingDrag()
        {
            EnterFight();
            runner.enabled = false;
            SetExtraHeight(0);
            int a = Battle.HintA;
            int b = Battle.HintB;
            string model = JsonUtility.ToJson(Battle);

            Pointer(true, false, BoardPoint(a));
            Hold(BoardPoint(a), 0.3f);
            Assert.That(Popup, Is.EqualTo("None"), "짧게 누른 동안에는 열지 않는다");
            Hold(BoardPoint(a), 0.3f);
            Assert.That(Popup, Is.EqualTo("Help"));
            Pointer(false, true, BoardPoint(a));
            Assert.That(Popup, Is.EqualTo("Help"), "손을 떼도 창을 유지한다");
            Assert.That(Read("fightChosen"), Is.EqualTo(-1), "칸을 고르지 않는다");
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model));
            SetPopup("None");

            // 끌기 시작한 누름은 제자리로 돌아와 오래 있어도 창을 열지 않는다.
            Pointer(true, false, BoardPoint(a));
            Hold(BoardPoint(a) + new Vector2(30, 0), 0.1f);
            Hold(BoardPoint(a), 1f);
            Assert.That(Popup, Is.EqualTo("None"));
            Pointer(false, true, BoardPoint(b));
            Assert.That(Animating, Is.True, "교환은 그대로 된다");
            runner.enabled = true;
            yield return WaitForPlayback();
        }

        [UnityTest]
        public IEnumerator LongPressStaysOffDuringFever()
        {
            EnterFight();
            runner.enabled = false;
            SetExtraHeight(0);
            Battle.Fever = 0;
            Battle.FeverSeconds = 5;
            Pointer(true, false, BoardPoint(0));
            Hold(BoardPoint(0), 1f);
            Assert.That(Popup, Is.EqualTo("None"), "조작 시간 중에는 생각하며 누르고 있어도 창이 뜨지 않는다");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SkippingGuideLeavesAPlayableBattle()
        {
            yield return SailAndSettle();
            yield return WaitForPlayback();
            Write("paused", false);
            Assert.That(Lesson, Is.EqualTo("Intent"));
            Rect skip = FightArea("FightSkipRect");
            Assert.That(skip.width >= 80 && skip.height >= 80, Is.True);

            Tap(skip.center);

            Assert.That(Battle.TutorialStep, Is.EqualTo(-1));
            Assert.That(Lesson, Is.EqualTo("None"));
            Assert.That(Popup, Is.EqualTo("None"), "같은 누름이 아래 소모품을 열지 않는다");
            Assert.That(Battle.CanEnd, Is.True);

            yield return LoadScene();
            Type leafType = typeof(TurnVoyage).GetField("leaf", Hidden).FieldType;
            Call("Go", Enum.Parse(leafType, "Main"));
            Assert.That(Battle.TutorialStep, Is.EqualTo(-1), "이어 해도 안내가 다시 나오지 않는다");
            Assert.That(Lesson, Is.EqualTo("None"));
            int moves = Battle.Moves;
            Call("FightSwap", Battle.HintA, Battle.HintB);
            Assert.That(Battle.Moves, Is.EqualTo(moves - 1), "적을 고르지 않아도 교환한다");
            yield return WaitForPlayback();
        }

        [UnityTest]
        public IEnumerator SkillShapesFitInsideWeaponSlots()
        {
            EnterFight();
            for (int shape = 1; shape <= 5; shape++)
            {
                for (int slot = 0; slot < 6; slot++)
                {
                    Rect box = StaticCall("FightWeaponRect", slot);
                    Rect area = StaticCall("FightSlotShapeRect", slot);
                    var tiles = (Rect[])typeof(TurnVoyage).GetMethod("FightShapeTiles",
                        System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                        .Invoke(null, new object[] { (RuneShape)shape, area, 20f });
                    Assert.That(tiles.Length, Is.EqualTo(shape == 1 || shape == 2 ? 4 : 5), ((RuneShape)shape).ToString());
                    foreach (Rect tile in tiles)
                    {
                        Assert.That(tile.width, Is.GreaterThanOrEqualTo(11), "한 칸이 작게 뭉개지지 않는다");
                        Assert.That(box.Contains(tile.min) && box.Contains(tile.max), Is.True, $"{(RuneShape)shape} {slot}");
                    }
                }
            }
            yield return null;
        }
    }
}
