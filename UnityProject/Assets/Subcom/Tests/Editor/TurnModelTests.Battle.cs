using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnModelTests
    {
        [Test]
        public void BattleSurvivesSaveAtEveryInput([Values(0, 1, 2, 3)] int difficulty,
            [Values(TurnFight.Normal, TurnFight.Elite, TurnFight.Boss, TurnFight.Special)] TurnFight kind)
        {
            TurnBattle original = NewBattle(1219 + difficulty, difficulty, kind);
            TurnBattle restored = Reload(original);
            for (int input = 0; input < 400 && !original.Finished; input++)
            {
                Act(original);
                Act(restored);
                // 복원한 쪽에서 같은 입력을 이어도 판·난수·예고가 갈라지지 않아야 한다.
                Assert.That(JsonUtility.ToJson(restored), Is.EqualTo(JsonUtility.ToJson(original)), "입력 " + input);
                restored = Reload(original);
            }
            Assert.That(original.Finished, Is.True, "400입력 안에 승패가 나야 한다");
            Assert.That(original.Won, Is.Not.EqualTo(original.Lost));
        }

        [Test]
        public void InvalidSwapKeepsSavedState()
        {
            TurnBattle battle = NewBattle(7, 1);
            string before = JsonUtility.ToJson(battle);
            int size = battle.Size;
            int rejected = 0;
            for (int cell = 0; cell + 1 < size * size; cell++)
            {
                TurnBattle probe = JsonUtility.FromJson<TurnBattle>(before);
                if (cell % size == size - 1 || probe.Swap(cell, cell + 1))
                {
                    continue;
                }
                rejected++;
                Assert.That(JsonUtility.ToJson(probe), Is.EqualTo(before), "칸 " + cell);
            }
            Assert.That(rejected, Is.GreaterThan(0));
        }

        [Test]
        public void TutorialBattleEndsOnceAndStaysRestorable()
        {
            TurnBattle battle = NewBattle(555, 0, TurnFight.Normal, true);
            Assert.That(battle.Swap(battle.HintA, battle.HintB), Is.False, "적 선택 전 교환 금지");
            for (int input = 0; input < 400 && !battle.Finished; input++)
            {
                Act(battle);
            }
            Assert.That(battle.Finished, Is.True);
            TurnBattle finished = Reload(battle);
            Assert.That(finished.Won, Is.EqualTo(battle.Won));
            Assert.That(finished.Swap(finished.HintA, finished.HintB) || finished.EndTurn() || finished.Select(0), Is.False,
                "끝난 전투는 입력을 받지 않는다");
        }

        [Test]
        public void EverySoundHasATone()
        {
            Assert.That(SoundBoard.ToneCount, Is.EqualTo(System.Enum.GetValues(typeof(Sfx)).Length));
        }

        // 저장한 무기 번호가 표의 행을 가리키므로 두 표 모두 WeaponKind 순서여야 한다.
        [Test]
        public void WeaponTablesFollowWeaponKindOrder()
        {
            Assert.That(WeaponSpec.Count, Is.EqualTo(System.Enum.GetValues(typeof(WeaponKind)).Length));
            for (int kind = 0; kind < WeaponSpec.Count; kind++)
            {
                WeaponSpec spec = WeaponSpec.Of(kind);
                AttackMotion motion = AttackMotion.Of(kind);
                Assert.That((int)spec.Kind, Is.EqualTo(kind));
                Assert.That((int)motion.Kind, Is.EqualTo(kind));
                Assert.That(motion.Projectile, Is.EqualTo(spec.Magazine > 0), spec.Kind + " 투사체");
                Assert.That(motion.Lunge, Is.EqualTo(spec.Magazine == 0), spec.Kind + " 접근");
            }
        }
    }
}
