using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 교환마다 무작위 조준과 그 안내의 검사다. 캡처는 RR_SHOT_DIR을 준 실행에서만 남는다.
        private const string AimText = "교환마다 무작위 조준  ·  적을 눌러 지정";

        // 720×1440과 720×1600에서 한 장씩 남기고 원래 크기로 돌린다. 파일 이름에 실제 화면 크기를 함께 적는다.
        private IEnumerator ShootSizes(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("RR_SHOT_DIR");
            if (string.IsNullOrEmpty(folder))
            {
                yield break;
            }
            System.IO.Directory.CreateDirectory(folder);
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.GetRenderingResolution(out uint width, out uint height);
#else
            int width = Screen.width;
            int height = Screen.height;
#endif
            foreach (int tall in new[] { 1440, 1600 })
            {
                SetScreen(720, tall);
                yield return null;
                yield return null;
                Write("paused", false);
                yield return Shoot($"{name}-720x{tall}-actual{Screen.width}x{Screen.height}");
            }
            SetScreen((int)width, (int)height);
            yield return null;
            yield return null;
            Write("paused", false);
        }

        private static void SetScreen(int width, int height)
        {
#if UNITY_EDITOR
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, $"RR {width}x{height}");
#else
            Screen.SetResolution(width, height, false);
#endif
        }

        private string Instruction =>
            (string)typeof(TurnVoyage).GetMethod("FightInstruction", Hidden).Invoke(runner, null);

        // 조준 안내만 남도록 포션을 비운 일반 전투를 연다.
        private void EnterAimFight()
        {
            EnterFight();
            for (int i = 0; i < Battle.Potions.Length; i++)
            {
                Battle.Potions[i] = -1;
            }
            Assert.That(Battle.Target, Is.EqualTo(-1));
            Assert.That(System.Array.FindAll(Battle.Enemies, e => e.Alive).Length, Is.GreaterThanOrEqualTo(2));
        }

        private void TapEnemy(int i)
        {
            Write("paused", false);
            Write("vTapLock", 0f);
            Tap(RectOf("EnemyTouchRect", i).center);
        }

        private void Defeat(int i) =>
            typeof(TurnBattle).GetMethod("HitEnemy", Hidden).Invoke(Battle, new object[] { i, 100000, -1, false });

        private void AssertNoAimTip(string label)
        {
            Assert.That(TipNow, Is.Not.EqualTo(StoryTip.Aim), label);
            Invoke("VNoteTip");
            Assert.That(Run.Seen(StoryTip.Aim), Is.False, label);
        }

        [UnityTest]
        public IEnumerator FirstVoyageExplainsAimWithoutTheTip()
        {
            Run.MarkSeen(StoryTip.Port);
            Show("Tutorial");
            yield return WaitForButton(t => t == "권총을 들고 출항");
            Assert.That(StoryBook.Lines("first.shapes").Length, Is.EqualTo(2));
            yield return ShootSizes("aim-AT01");
            // 지정 사격은 출항 화면 전에 거치는 훈련 섬에서 알려 준다.
            Call("StartFirstVoyage");

            yield return PlayLesson("Intent", false);
            Write("paused", false);
            yield return ShootSizes("aim-AT02");
            yield return PlayLesson("Target", false);
            Assert.That(Lesson, Is.EqualTo("Runes"), "3/7으로 넘어간다");
            yield return PlayLesson("Runes", true);
            yield return PlayLesson("Water", false);
            yield return PlayLesson("Wind", false);
            yield return PlayLesson("EndTurn", false);
            yield return PlayLesson("Free", false);
            yield return WaitForPlayback();
            Assert.That(Run.Seen(StoryTip.Aim), Is.False);
            Write("paused", false);
            Battle.Target = -1;
            AssertNoAimTip("첫 항해");
        }

        [UnityTest]
        public IEnumerator AimTipShowsOnceAfterTheOtherTips()
        {
            EnterAimFight();
            Battle.Potions[0] = 0;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Potion), "포션 안내가 먼저다");
            Run.MarkSeen(StoryTip.Potion);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Aim), "포션을 가져도 본 뒤에는 뜬다");

            // 안내 비트가 없는 저장은 그대로 읽힌다.
            Invoke("SaveGame");
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(Run.Seen(StoryTip.Aim), Is.False);
            Show("Main");
            Write("paused", false);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Aim));
            yield return ShootSizes("aim-AT04");

            TapEnemy(0);
            Assert.That(Battle.Target, Is.EqualTo(0), "안내가 입력을 먹지 않는다");
            Assert.That(Run.Seen(StoryTip.Aim), Is.True);
            yield return LoadScene();
            Assert.That(Run.Seen(StoryTip.Aim), Is.True, "재시작해도 다시 뜨지 않는다");
            Show("Main");
            Write("paused", false);
            Battle.Target = -1;
            Assert.That(TipNow, Is.Null);

            Run.ResetTips();
            Run.MarkSeen(StoryTip.Potion);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Aim), "안내 다시 보기 뒤 한 번 더");
        }

        [UnityTest]
        public IEnumerator AimTipStaysHiddenWhenItDoesNotApply()
        {
            EnterAimFight();
            Battle.Target = 0;
            AssertNoAimTip("지정 있음");
            Battle.Target = -1;
            Battle.FeverSeconds = 5;
            AssertNoAimTip("FEVER");
            Battle.FeverSeconds = 0;
            Write("fightEvent", new TurnEvent());
            AssertNoAimTip("연출 중");
            Write("fightEvent", null);
            Write("paused", true);
            AssertNoAimTip("창 열림");
            Write("paused", false);
            for (int i = 1; i < Battle.Enemies.Length; i++)
            {
                Battle.Enemies[i].Hp = 0;
            }
            AssertNoAimTip("적 1명");
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = enemy.MaxHp;
            }
            Battle.Kind = TurnFight.Elite;
            AssertNoAimTip("앞 순위 안내");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AimTextReturnsWhenTheDesignatedEnemyFalls()
        {
            EnterAimFight();
            Run.MarkSeen(StoryTip.Aim);
            Assert.That(Instruction, Is.EqualTo(AimText));
            TapEnemy(0);
            Assert.That(Instruction, Is.Empty);

            Defeat(1);
            Assert.That(Battle.Target, Is.EqualTo(0), "다른 적이 쓰러지면 지정 유지");
            Battle.Enemies[1].Hp = Battle.Enemies[1].MaxHp;
            Defeat(0);
            Assert.That(Battle.Target, Is.EqualTo(-1));
            Assert.That(Instruction, Is.EqualTo(AimText));
            yield return ShootSizes("aim-AT06");
            // 결과 줄 옆의 좁은 칸에서도 문구가 잘리지 않는지 본다.
            Write("fightHits", 2);
            Write("fightDamage", 20);
            yield return ShootSizes("aim-AT10-summary");
            TapEnemy(1);
            Assert.That(Instruction, Is.Empty);
        }

        [UnityTest]
        public IEnumerator UrgentInstructionsCoverTheAimText()
        {
            EnterAimFight();
            Battle.MovePenalty = 1;
            Assert.That(Instruction, Is.EqualTo(Battle.PlayerStatus).And.Not.Empty);
            Battle.MovePenalty = 0;
            Battle.FeverSeconds = 5;
            Assert.That(Instruction, Is.Not.EqualTo(AimText).And.Not.Empty);
            Battle.FeverSeconds = 0;
            Battle.Enemies[0].Boss = true;
            Battle.Enemies[0].Action = TurnAction.Heavy;
            Assert.That(Instruction, Is.EqualTo(Battle.BossHint).And.Not.Empty);
            // 바꾼 적을 그리기 전에 되돌린다.
            Battle.Enemies[0].Boss = false;
            yield return null;
        }
    }
}
