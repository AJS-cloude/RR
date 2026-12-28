using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        private static string RoleLabel(string method, TurnEnemy enemy) =>
            (string)typeof(TurnVoyage).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { enemy });

        // 두 번째 자리에 원하는 역할이 선 25층 전투로 바꾸고 화면을 다시 만든다.
        private void RoleFight(TurnRole role, int difficulty)
        {
            for (int seed = 1; seed <= 500; seed++)
            {
                TurnBattle found = TurnBattle.Create(seed, difficulty, 25, TurnFight.Normal, 10000, 10000,
                    Battle.Weapons, Battle.Potions, 0);
                if (found.Enemies[1].Role == role && found.Enemies[0].Role == TurnRole.None)
                {
                    Write("battle", found);
                    Invoke("ResetFightView");
                    return;
                }
            }
            Assert.Fail("역할이 선 시드가 없음 " + role);
        }

        [UnityTest]
        public IEnumerator NewEnemiesShowRoleIntentAndTrait()
        {
            EnterFight();
            var roles = new[] { TurnRole.ShieldKeeper, TurnRole.Drummer, TurnRole.MirrorJelly, TurnRole.SparkSac };
            for (int difficulty = 0; difficulty < 4; difficulty++)
            {
                foreach (TurnRole role in roles)
                {
                    RoleFight(role, difficulty);
                    TurnEnemy enemy = Battle.Enemies[1];
                    string intent = RoleLabel("FightIntentValue", enemy);
                    string trait = RoleLabel("FightTrait", enemy);
                    string label = $"{role}, 난이도 {difficulty}";
                    switch (role)
                    {
                        case TurnRole.ShieldKeeper:
                            Assert.That(intent, Is.EqualTo("전원"), label);
                            Assert.That(trait, Is.EqualTo("Defend"), label);
                            break;
                        case TurnRole.Drummer:
                            Assert.That(intent, Is.EqualTo("+" + enemy.Attack / 2), label);
                            Assert.That(trait, Is.EqualTo("Buff"), label);
                            break;
                        case TurnRole.MirrorJelly:
                            Assert.That(trait, Is.EqualTo("Counter"), label);
                            Assert.That(enemy.Details, Does.Contain("반사 20%"), label);
                            break;
                        default:
                            Assert.That(intent, Is.EqualTo(enemy.Damage.ToString()), label);
                            Assert.That(enemy.Intent, Does.StartWith("폭발"), label);
                            Assert.That(trait, Is.EqualTo("Skull"), label);
                            break;
                    }
                    // 그리기 중 예외와 오류 로그는 검사를 실패시킨다.
                    yield return null;
                    yield return null;
                }
            }
            var sheets = (System.Array)Read("fightWait");
            Assert.That(sheets.GetValue(3), Is.Not.Null, "폭뢰낭의 임시 그림");
        }

        [UnityTest]
        public IEnumerator SemiEliteEliteAndBossDraw()
        {
            EnterFight();
            var foes = new[]
            {
                (TurnFight.Normal, TurnRole.Lancer), (TurnFight.Normal, TurnRole.Captain),
                (TurnFight.Elite, TurnRole.ThunderArcher), (TurnFight.Elite, TurnRole.Lighthouse),
                (TurnFight.Elite, TurnRole.DrumMerchant), (TurnFight.Elite, TurnRole.MossTree),
                (TurnFight.Elite, TurnRole.Jailer), (TurnFight.Boss, TurnRole.StormShield),
                (TurnFight.Elite, TurnRole.LightningKnight), (TurnFight.Elite, TurnRole.AshGiant),
                (TurnFight.Elite, TurnRole.RageGeneral)
            };
            foreach ((TurnFight kind, TurnRole role) in foes)
            {
                Write("battle", TurnBattle.Create(1228, 0, 20, kind, 10000, 10000, Battle.Weapons, Battle.Potions, 0,
                    false, null, TurnBattle.NewTraits, role));
                Invoke("ResetFightView");
                Assert.That(Battle.Enemies[0].Role, Is.EqualTo(role));
                Assert.That(Battle.IsValid(), Is.True, role.ToString());
                Assert.That(Battle.Enemies[0].Details, Is.Not.Empty);
                Assert.That(RoleLabel("FightIntentValue", Battle.Enemies[0]), Is.Not.Empty, role.ToString());
                // 그리기 중 예외와 오류 로그는 검사를 실패시킨다.
                yield return null;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ImmuneEnemyShowsWardTipAndZeroHit()
        {
            EnterFight();
            Write("battle", TurnBattle.Create(1229, 0, 5, TurnFight.Elite, 10000, 10000, Battle.Weapons, Battle.Potions, 0,
                false, null, TurnBattle.NewTraits, TurnRole.AshGiant));
            Invoke("ResetFightView");
            TurnEnemy giant = Battle.Enemies[0];
            Assert.That(giant.Ward, Is.EqualTo("화염 면역"));
            Assert.That(giant.Details, Does.Contain("화염 피해 면역"));
            Assert.That(TipNow, Is.EqualTo(StoryTip.Immune));
            Invoke("VNoteTip");
            Assert.That(Run.Seen(StoryTip.Immune), Is.True);
            Assert.That(TipNow, Is.Not.EqualTo(StoryTip.Immune), "한 번만 보인다");

            int hp = giant.Hp;
            typeof(TurnBattle).GetMethod("HitElement", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Battle, new object[] { 0, 30, Subcom.Realtime.Element.Fire, -1, false });
            Assert.That(giant.Hp, Is.EqualTo(hp));
            Assert.That(Battle.Events[Battle.Events.Count - 1].Text, Is.EqualTo("면역"));
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator StormShieldBreaksIntoGroggy()
        {
            EnterFight();
            Write("battle", TurnBattle.Create(1229, 0, 10, TurnFight.Boss, 10000, 10000, Battle.Weapons, Battle.Potions, 0,
                false, null, TurnBattle.NewTraits, TurnRole.StormShield));
            Invoke("ResetFightView");
            TurnEnemy boss = Battle.Enemies[0];
            Assert.That(boss.Ward, Does.StartWith("번개 0/10"));
            // 첫 예고가 강타라 그 안내가 앞선다.
            Run.MarkSeen(StoryTip.Heavy);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Storm));
            yield return null;

            var hit = typeof(TurnBattle).GetMethod("HitElement", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int n = 0; n < 10; n++)
            {
                hit.Invoke(Battle, new object[] { 0, 10, Subcom.Realtime.Element.Lightning, -1, false });
            }
            Invoke("ResetFightView");
            Assert.That(boss.Ward, Does.StartWith("그로기 2턴"));
            Assert.That(boss.Details, Does.Contain("번개 면역 해제"));
            Assert.That(RoleLabel("FightIntentValue", boss), Is.EqualTo("그로기"));
            Assert.That(Battle.ExpectedDamage, Is.Zero);
            Assert.That(Battle.IsValid(), Is.True);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SparkSacTipShowsOnce()
        {
            EnterFight();
            RoleFight(TurnRole.Drummer, 0);
            Assert.That(TipNow, Is.Not.EqualTo(StoryTip.Bomb), "폭뢰낭이 없는 전투");

            RoleFight(TurnRole.SparkSac, 0);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Bomb));
            Battle.Enemies[1].Hp = 0;
            Assert.That(TipNow, Is.Not.EqualTo(StoryTip.Bomb), "이미 처치한 폭뢰낭");

            RoleFight(TurnRole.SparkSac, 0);
            Invoke("VNoteTip");
            Assert.That(Run.Seen(StoryTip.Bomb), Is.True);
            Assert.That(TipNow, Is.Not.EqualTo(StoryTip.Bomb), "한 번만 보인다");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SparkSacBurstPlaysOnceAndLeaves()
        {
            EnterFight();
            RoleFight(TurnRole.SparkSac, 0);
            runner.enabled = false;
            Write("paused", false);
            // 다른 적이 남아야 승리 정산 없이 폭발 뒤의 전장을 볼 수 있다.
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Ready = 9;
            }
            Battle.Enemies[1].Ready = 1;
            int expected = Battle.ExpectedDamage;
            int hp = Battle.Hp;

            Call("FightEndTurn");
            SpeedPlay();

            Assert.That(hp - Battle.Hp, Is.EqualTo(expected));
            Assert.That(Battle.Enemies[1].Alive, Is.False);
            Assert.That(SpeedCountEvents(TurnEventKind.Death), Is.EqualTo(1));
            Assert.That(Battle.IsValid(), Is.True);
            yield return null;
        }
    }
}
