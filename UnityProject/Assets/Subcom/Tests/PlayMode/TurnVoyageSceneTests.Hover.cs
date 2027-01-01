using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 전투 호버 표시가 그려진 버튼과 같은 자리인지 본다. 누르기 판정은 그림보다 넓을 수 있다.
    public sealed partial class TurnVoyageSceneTests
    {
        private static readonly string[] TopButtons = { "Help", "Speed", "Pause" };

        // 마우스 없이 호버를 촬영한다. 게임 화면 위에 그 지점의 호버를 그대로 그린다.
        private sealed class HoverProbe : MonoBehaviour
        {
            public Action Draw;

            private void OnGUI()
            {
                GUI.depth = -10;
                Draw?.Invoke();
            }
        }

        private Rect? HoverAt(Vector2 point) => (Rect?)Call("FightGuideHover", point);

        private void DrawProbe(Vector2 point)
        {
            Matrix4x4 old = GUI.matrix;
            float scale = (float)Read("uiScale");
            GUI.matrix = Matrix4x4.TRS((Vector2)Read("uiOrigin"), Quaternion.identity, new Vector3(scale, scale, 1));
            Send("DrawFightHover", point);
            GUI.matrix = old;
        }

        // 판정의 네 귀퉁이와 한가운데 어디에 올려도 그림 자리만 밝아져야 한다.
        private void AssertHover(Rect hit, Rect art, string label)
        {
            Assert.That(hit.xMin <= art.xMin && hit.yMin <= art.yMin && hit.xMax >= art.xMax && hit.yMax >= art.yMax,
                Is.True, label + ": 그림은 모두 눌린다");
            foreach (Vector2 point in new[] { hit.center, hit.min + Vector2.one, hit.max - Vector2.one,
                new Vector2(hit.xMin + 1, hit.yMax - 1), new Vector2(hit.xMax - 1, hit.yMin + 1) })
            {
                Assert.That(HoverAt(point), Is.EqualTo(art), $"{label} {point}");
            }
        }

        private static Rect Down(Rect area, float shift)
        {
            area.y += shift;
            return area;
        }

        [UnityTest]
        public IEnumerator HoverShotsOfTopButtons()
        {
            EnterFight();
            var probe = new GameObject("HoverProbe").AddComponent<HoverProbe>();
            foreach (string name in TopButtons)
            {
                Vector2 point = StaticRect($"Fight{name}Hit").center;
                probe.Draw = () => DrawProbe(point);
                yield return ShootSizes("hover-" + name);
            }
            UnityEngine.Object.Destroy(probe.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FightHoverMatchesDrawnButtons()
        {
            EnterFight();
            Battle.Fever = 150;
            Battle.Shuffles = 1;
            Battle.Potions[0] = 0;
            Assert.That(Battle.CanFever && Battle.CanEnd, Is.True);
            foreach (float extra in LayoutHeights)
            {
                SetExtraHeight(extra);
                Write("fightTipStrip", null);
                ResetStripTap();
                string label = "E=" + extra;
                foreach (string name in TopButtons)
                {
                    AssertHover(StaticRect($"Fight{name}Hit"), StaticRect($"Fight{name}Rect"), name + " " + label);
                }
                foreach (string name in new[] { "FightFeverRect", "FightShuffleRect" })
                {
                    Rect area = Down(StaticRect(name), UpperShift);
                    AssertHover(area, area, name + " " + label);
                }
                AssertHover(Down(StaticCall("FightWeaponRect", 0), UpperShift),
                    Down(StaticCall("FightWeaponFrame", 0), UpperShift), "무기 " + label);
                Rect end = Down(StaticRect("FightEndRect"), extra);
                AssertHover(end, end, "턴 종료 " + label);
                Rect potion = Down(StaticCall("FightPotionRect", 0), extra);
                AssertHover(potion, potion, "소모품 " + label);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FightPopupHoverMatchesDrawnButtons()
        {
            EnterFeverPrompt();
            Battle.Potions[0] = 3;
            foreach (float extra in LayoutHeights)
            {
                SetExtraHeight(extra);
                string label = "E=" + extra;
                Rect left = FightArea("FightDialogLeft");
                Rect right = FightArea("FightDialogRight");
                Battle.FeverPrompt = true;
                SetPopup("None");
                AssertHover(StaticRect("FightPauseHit"), StaticRect("FightPauseRect"), "FEVER 창의 일시정지 " + label);
                AssertHover(left, left, "FEVER 발동 " + label);
                AssertHover(right, right, "FEVER 턴 종료 " + label);

                Battle.FeverPrompt = false;
                foreach (string popup in new[] { "Weapon", "Enemy", "Status", "Help" })
                {
                    SetPopup(popup);
                    Rect close = FightArea("FightCloseRect");
                    AssertHover(close, close, popup + " " + label);
                }
                SetPopup("End");
                AssertHover(right, right, "턴 종료 확인 " + label);
                SetPopup("None");
                // Call은 일시정지를 풀기 때문에 직접 부른다.
                Write("paused", true);
                var areas = new List<Rect> { left, right, FightArea("FightCalmRect"), FightArea("FightSuspendRect"),
                    RectOf("FightRateRect", 1), RectOf("FightRateRect", 2) };
                foreach (Rect area in areas)
                {
                    Assert.That(typeof(TurnVoyage).GetMethod("FightGuideHover", Hidden)
                        .Invoke(runner, new object[] { area.min + Vector2.one }), Is.EqualTo(area), "일시정지 창 " + label);
                }
                Write("paused", false);
            }
            Battle.FeverPrompt = true;
            yield return null;
        }
    }
}
