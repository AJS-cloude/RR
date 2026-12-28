using System.Collections;
using System.Reflection;
using System;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        private static readonly float[] LayoutHeights = { 0f, 70f, 140f };

        private Rect RectOf(string method, params object[] args) =>
            (Rect)typeof(TurnVoyage).GetMethod(method, Hidden).Invoke(runner, args);

        private static Rect StaticRect(string field) =>
            (Rect)typeof(TurnVoyage).GetField(field, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        // 가짜 적으로 그리지 않도록 프레임을 넘기기 전에 원래 적을 되돌린다.
        private void ForEachEnemyLayout(Action<int, int, float> check)
        {
            Write("fightEvent", null);
            TurnEnemy[] original = Battle.Enemies;
            // 일반 적만 있는 구성과 첫 칸이 정예·보스·준정예인 구성(소환 포함)을 모두 본다.
            foreach (int strong in new[] { 0, 1, 2, 3 })
            {
                for (int count = 1; count <= 3; count++)
                {
                    var enemies = new TurnEnemy[count];
                    for (int i = 0; i < count; i++)
                    {
                        enemies[i] = new TurnEnemy { Name = "적", Hp = 1, MaxHp = 1 };
                    }
                    enemies[0].Elite = strong == 1;
                    enemies[0].Boss = strong == 2;
                    enemies[0].Role = strong == 3 ? TurnRole.Captain : TurnRole.None;
                    Battle.Enemies = enemies;
                    foreach (float extra in LayoutHeights)
                    {
                        SetExtraHeight(extra);
                        for (int i = 0; i < count; i++)
                        {
                            check(count, i, extra);
                        }
                    }
                }
            }
            Battle.Enemies = original;
        }

        [UnityTest]
        public IEnumerator FightStoryStripLeavesEnemyForecastVisible()
        {
            yield return SailAndSettle();
            ForEachEnemyLayout((count, i, extra) =>
            {
                foreach (int lines in new[] { 2, -2, 3, -3 })
                {
                    bool upper = lines < 0;
                    Rect strip = RectOf("FightStoryRect", Mathf.Abs(lines), upper);
                    string label = $"적 {count}의 {i}, E={extra}, {lines}줄";
                    Assert.That(strip.yMax, Is.LessThanOrEqualTo(FightArea("FightBoardRect").y), label);
                    Assert.That(strip.Overlaps(RectOf("EnemyIntentRect", i)), Is.False, label);
                    Assert.That(strip.Overlaps(RectOf("FightEnemyLifeRect", i)), Is.False, label);
                    Assert.That(strip.Overlaps(RectOf("EnemyTraitRect", i)), Is.False, label);
                    Assert.That(strip.yMin, Is.GreaterThanOrEqualTo(56), label);
                }
            });
        }

        [UnityTest]
        public IEnumerator EnemyLifeBarsStayInFieldAndApart()
        {
            yield return SailAndSettle();
            ForEachEnemyLayout((count, i, extra) =>
            {
                Rect bar = RectOf("FightEnemyLifeRect", i);
                Rect intent = RectOf("EnemyIntentRect", i);
                string label = $"적 {count}의 {i}, E={extra}";
                float notice = (float)typeof(TurnVoyage).GetProperty("FightNoticeY", Hidden).GetValue(runner);
                // 선택 표시(바 아래 16)까지 안내 문구 띠 위에 있어야 한다.
                Assert.That(bar.yMin >= 56 && bar.yMax + 16 <= notice, Is.True, label);
                Assert.That(intent.yMin, Is.GreaterThanOrEqualTo(StaticRect("FightPauseHit").yMax), label);
                Assert.That(bar.xMin >= 228 && bar.xMax <= 596, Is.True, label);
                Assert.That(RectOf("EnemyTraitRect", i).Overlaps(bar), Is.False, label);
                for (int other = 0; other < count; other++)
                {
                    Assert.That(bar.Overlaps(RectOf("EnemyIntentRect", other)), Is.False, label);
                    if (other != i)
                    {
                        Assert.That(bar.Overlaps(RectOf("FightEnemyLifeRect", other)), Is.False, label);
                        Assert.That(intent.Overlaps(RectOf("EnemyIntentRect", other)), Is.False, label);
                        Assert.That(RectOf("EnemyTouchRect", i).Overlaps(RectOf("EnemyTouchRect", other)), Is.False, label);
                    }
                }
            });
        }

        [UnityTest]
        public IEnumerator TipStripTapDoesNotReachButtonsBelow()
        {
            EnterFight();
            Run.MarkSeen(StoryTip.Aim);
            Run.MarkSeen(StoryTip.Fever);
            Battle.Weapons[0].Code += 12;
            Battle.Fever = 150;
            Assert.That(Battle.CanFever, Is.True);
            float limit = Time.realtimeSinceStartup + 10;
            while (Read("fightTipStrip") == null)
            {
                Write("paused", false);
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "안내 띠가 그려지지 않음");
                yield return null;
            }
            Write("paused", false);
            var strip = (Rect)Read("fightTipStrip");
            Rect fever = StaticRect("FightFeverRect");
            fever.y += UpperShift;
            var point = new Vector2(fever.center.x, strip.center.y);
            Assert.That(fever.Contains(point), Is.True, "안내 띠가 FEVER 버튼을 가리는 상황");
            string model = JsonUtility.ToJson(Battle);

            Tap(point);

            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(model), "가린 버튼은 눌리지 않는다");
            Assert.That(Run.Seen(StoryTip.Skill), Is.True, "읽은 것으로 저장한다");
        }

        [UnityTest]
        public IEnumerator FightTopButtonsHaveLargeSeparateHitAreas()
        {
            yield return SailAndSettle();
            Rect speedHit = StaticRect("FightSpeedHit");
            Rect pauseHit = StaticRect("FightPauseHit");
            foreach (Rect hit in new[] { speedHit, pauseHit })
            {
                Assert.That(Mathf.Min(hit.width, hit.height), Is.GreaterThanOrEqualTo(80));
            }
            Assert.That(speedHit.Overlaps(pauseHit), Is.False);
            ForEachEnemyLayout((count, i, extra) =>
            {
                Rect enemy = RectOf("EnemyTouchRect", i);
                string label = $"적 {count}의 {i}, E={extra}";
                Assert.That(enemy.Overlaps(speedHit) || enemy.Overlaps(pauseHit), Is.False, label);
                Assert.That(enemy.height, Is.GreaterThan(40), label);
            });

            ResetStripTap();
            MethodInfo hover = typeof(TurnVoyage).GetMethod("FightHoverArea", Hidden);
            Assert.That(hover.Invoke(runner, new object[] { new Vector2(445, 75) }), Is.EqualTo(speedHit));
            Assert.That(hover.Invoke(runner, new object[] { new Vector2(595, 75) }), Is.EqualTo(pauseHit));
            TapStrip(595, 75);
            Assert.That(Read("paused"), Is.True, "그림 밖의 판정도 눌린다");
        }

        [UnityTest]
        public IEnumerator SettingsHitAreaIsLargeAndSeparate()
        {
            var voyage = new Voyage { TutorialDone = true };
            voyage.MarkSeen(StoryTip.Port);
            Write("run", voyage);
            Show("Main");
            yield return WaitForButton(t => t == "설정");
            Rect area = Actions.Find(a => a.title == "설정").area;

            Assert.That(Mathf.Min(area.width, area.height), Is.GreaterThanOrEqualTo(80));
            Assert.That(Actions.Exists(a => a.title != "설정" && a.area.Overlaps(area)), Is.False);
        }

        [UnityTest]
        public IEnumerator SettingsKeepSoundAcrossReloadAndResetTips()
        {
            Voyage voyage = UseVoyage(false);
            voyage.MarkSeen(StoryTip.Shop);
            voyage.MarkSeen(StoryTip.Clear);
            voyage.MarkSeen(StoryTip.Port);
            Show("Main");
            Call("VShowSettings");
            Assert.That(Leaf, Is.EqualTo("Settings"));
            yield return Click("효과음  켜짐");
            yield return Click("안내 다시 보기");
            Assert.That(Run.SeenTips, Is.EqualTo(1 << (int)StoryTip.Port), "항구 소개는 다시 열지 않는다");
            yield return Click("데이터 관리");
            Assert.That(Read("vAccount").ToString(), Is.EqualTo("Menu"));
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Settings"));

            yield return LoadScene();
            Assert.That(Sounds.Muted, Is.True);
        }

        private bool Sound(string name)
        {
            MethodInfo chime = typeof(TurnVoyage).GetMethod("Chime", Hidden);
            object sound = Enum.Parse(chime.GetParameters()[0].ParameterType, name);
            return (bool)chime.Invoke(runner, new[] { sound });
        }

        [UnityTest]
        public IEnumerator SameSoundWaitsAndMutedSoundIsSilent()
        {
            Write("vClock", 10f);
            Assert.That(Sound("Tap"), Is.True);
            Assert.That(Sound("Tap"), Is.False, "같은 음의 최소 간격");
            Assert.That(Sound("Swap"), Is.True, "다른 음");
            Write("vClock", 11f);
            Sounds.Muted = true;
            Assert.That(Sound("Tap"), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EventSoundsAreDistinctAndOutcomeIsNotRepeated()
        {
            MethodInfo method = typeof(TurnVoyage).GetMethod("EventSound", BindingFlags.Static | BindingFlags.NonPublic);
            string Of(TurnEventKind kind, int value = 0) =>
                method.Invoke(null, new object[] { new TurnEvent { Kind = kind, Value = value } })?.ToString();

            Assert.That(Of(TurnEventKind.Win), Is.Null);
            Assert.That(Of(TurnEventKind.Lose), Is.Null);
            Assert.That(Of(TurnEventKind.FeverEnd), Is.Not.EqualTo("Lose"));
            Assert.That(Of(TurnEventKind.FeverStart), Is.Not.EqualTo(Of(TurnEventKind.Revive)));
            Assert.That(Of(TurnEventKind.Match, 1), Is.Not.EqualTo(Of(TurnEventKind.Match)));
            foreach (TurnEventKind kind in new[] { TurnEventKind.FeverFull, TurnEventKind.Phase, TurnEventKind.Wave,
                TurnEventKind.Cancel, TurnEventKind.Invalid, TurnEventKind.Potion, TurnEventKind.Heal,
                TurnEventKind.Shuffle })
            {
                Assert.That(Of(kind), Is.Not.Null, kind.ToString());
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator FirstMapTipIsMarkedByNextInput()
        {
            Voyage voyage = UseVoyage(false);
            Show("Main");
            MethodInfo tip = typeof(TurnVoyage).GetMethod("VTip", Hidden);
            Assert.That(tip.Invoke(runner, null), Is.EqualTo(StoryTip.Map));
            Invoke("VNoteTip");
            Assert.That(voyage.Seen(StoryTip.Map), Is.True);
            Assert.That(tip.Invoke(runner, null), Is.Null);
            yield return null;
        }

        private Voyage Defeated(int code)
        {
            Voyage voyage = UseVoyage(false);
            voyage.Registered[code * 5 + (int)Subcom.Realtime.Element.Fire] = true;
            voyage.LastLoadout = code * 5 + (int)Subcom.Realtime.Element.Fire + 1;
            Assert.That(voyage.Settle(false), Is.True);
            Show("Main");
            return voyage;
        }

        [UnityTest]
        public IEnumerator RetrySailsSameLoadoutOnce()
        {
            Voyage voyage = Defeated(2);
            yield return Click("같은 조합으로 다시 출항");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Map));
            Assert.That(voyage.Weapons.Count, Is.EqualTo(1));
            Assert.That(voyage.Weapons[0].Code, Is.EqualTo(2));
            Assert.That(LockLeft, Is.GreaterThan(0));
        }

        [UnityTest]
        public IEnumerator GemRetryAsksBeforeSpending()
        {
            Voyage voyage = Defeated(14);
            voyage.Coins = 50;
            yield return Click("같은 조합으로 다시 출항  ·  보석 20");
            Assert.That(Leaf, Is.EqualTo("ConfirmSail"));
            Assert.That(voyage.Coins, Is.EqualTo(50), "확인 전에는 쓰지 않는다");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Result));
            yield return CheckTouch("ConfirmSail", "취소");
            yield return Shoot("sky_confirm");
            yield return Click("취소");
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(voyage.Coins, Is.EqualTo(50));

            yield return Click("같은 조합으로 다시 출항  ·  보석 20");
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Main"), "뒤로 가기는 취소와 같다");
            yield return Click("같은 조합으로 다시 출항  ·  보석 20");
            yield return Click("출항  ·  보석 20");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Map));
            Assert.That(voyage.Coins, Is.EqualTo(30));
            Assert.That(voyage.Weapons[0].Code, Is.EqualTo(14));
        }

        [UnityTest]
        public IEnumerator NewRelicsReachTheFight()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Fever = 10;
            for (int id = 16; id < 24; id++)
            {
                voyage.Relics.Add(id);
                voyage.RelicHistory.Add(id);
            }
            Show("Relics");
            yield return CheckTouch("Relics", "‹");
            Assert.That(voyage.Enter(0), Is.True);
            Invoke("BeginBattle");
            Assert.That(Battle.Fever, Is.EqualTo(40), "부싯깃 통");
            Assert.That(Battle.Bonuses.AttackPercent, Is.EqualTo(25));
            Assert.That(Battle.WaterArmor, Is.EqualTo(3));
            Assert.That(Battle.FireDamage, Is.EqualTo(8));
            Assert.That(Battle.LightningDamage, Is.EqualTo(4));
            Assert.That(Battle.FeverLength, Is.EqualTo(15));
            Assert.That(Battle.Bonuses.ChainDouble, Is.True);
            var saved = JsonUtility.FromJson<TurnBattle>(JsonUtility.ToJson(Battle));
            Assert.That(saved.IsValid() && saved.FeverLength == 15 && saved.Bonuses.ChainDouble, Is.True);

            voyage = UseVoyage(false);
            voyage.Relics.Add(16);
            voyage.RelicHistory.Add(16);
            voyage.Hp = 50;
            voyage.Routes = new[] { StopKind.Rest };
            Assert.That(voyage.Enter(0), Is.True);
            Assert.That(voyage.Hp, Is.EqualTo(80), "낡은 해먹");
        }

        [UnityTest]
        public IEnumerator RetryWithoutGemsOpensCollection()
        {
            Voyage voyage = Defeated(14);
            voyage.Coins = 0;
            yield return Click("보석 20 부족  ·  컬렉션에서 고르기");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Port));
            Assert.That(Leaf, Is.EqualTo("Collection"));
        }
    }
}
