using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        [UnityTest]
        public IEnumerator VolumeSliderFollowsDragAndSavesOnRelease()
        {
            UseVoyage(false);
            Call("VShowSettings");
            Rect bar = StaticRect("VVolumeArea");
            Write("vTapLock", 0f);

            Pointer2(true, false, bar.center);
            Assert.That(Sounds.Volume, Is.EqualTo(50));
            Pointer2(false, false, new Vector2(900, 40));
            Assert.That(Sounds.Volume, Is.EqualTo(100), "막대를 벗어나도 따라간다");
            Assert.That(PlayerPrefs.GetInt(testKey + "Volume", -1), Is.EqualTo(-1), "떼기 전에는 저장하지 않는다");
            Pointer2(false, true, new Vector2(-50, 900));
            Assert.That(Sounds.Volume, Is.EqualTo(0));
            Assert.That(PlayerPrefs.GetInt(testKey + "Volume", -1), Is.EqualTo(0));

            yield return LoadScene();
            Assert.That(Sounds.Volume, Is.EqualTo(0));

            Call("VShowSettings");
            Sounds.Muted = true;
            Write("vTapLock", 0f);
            Pointer2(true, false, bar.center);
            Pointer2(false, true, bar.center);
            Assert.That(Sounds.Volume, Is.EqualTo(0), "효과음이 꺼지면 움직이지 않는다");
        }

        [UnityTest]
        public IEnumerator SettingsHaveNoFightSpeed()
        {
            UseVoyage(false);
            Call("VShowSettings");
            yield return WaitForButton(t => t.StartsWith("진동"));
            Assert.That(Actions.Exists(a => a.title.StartsWith("×")), Is.False);
        }

        [UnityTest]
        public IEnumerator VibrationFollowsOnlyRealPlayerDamage()
        {
            EnterFight();
            int Buzzes() => Vibration.Count;
            void Play(TurnEventKind kind, int value)
            {
                Later(1);
                Send("BeginFightEvent", new TurnEvent { Kind = kind, Value = value, Text = "" });
            }
            foreach (TurnEventKind kind in new[] { TurnEventKind.Damage, TurnEventKind.Counter, TurnEventKind.Thorns,
                TurnEventKind.Blast, TurnEventKind.Fixed })
            {
                int before = Buzzes();
                Play(kind, 3);
                Assert.That(Buzzes(), Is.EqualTo(before + 1), kind.ToString());
                Play(kind, 0);
                Assert.That(Buzzes(), Is.EqualTo(before + 1), "방어도로 막음");
            }
            int count = Buzzes();
            Play(TurnEventKind.Absorb, 4);
            Assert.That(Buzzes(), Is.EqualTo(count));

            Play(TurnEventKind.Damage, 3);
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.Damage, Value = 3, Text = "" });
            Assert.That(Buzzes(), Is.EqualTo(count + 1), "최소 간격");

            Vibration.SetEnabled(false);
            Play(TurnEventKind.Damage, 3);
            Assert.That(Buzzes(), Is.EqualTo(count + 1));
            // 적 정보가 없는 시험용 사건이 다음 프레임에 그려지지 않게 치운다.
            Write("fightEvent", null);
            yield return LoadScene();
            Assert.That(Vibration.Enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator VibrationFollowsEnemyAttack()
        {
            EnterFight();
            bool hit = false;
            for (int turn = 0; turn < 8 && !hit; turn++)
            {
                Battle.Armor = 0;
                int hp = Battle.Hp;
                int before = Vibration.Count;
                Call("FightEndTurn");
                yield return WaitForPlayback();
                hit = Battle.Hp < hp;
                Assert.That(Vibration.Count > before, Is.EqualTo(hit), $"{turn + 1}번째 적 차례");
            }
            Assert.That(hit, Is.True, "적의 공격이 한 번은 닿아야 한다");
        }
    }
}
