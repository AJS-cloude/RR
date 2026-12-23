using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 무기별 공격 모션 검사다. 갱신을 멈추고 시간을 직접 넣어 창의 프레임 속도와 무관하게 본다.
        private void ArmFight(int code, Element element, int slot = 0)
        {
            EnterFight();
            Write("vFrozen", true);
            var weapons = new List<TurnWeapon>(Battle.Weapons);
            while (weapons.Count <= slot)
            {
                weapons.Add(new TurnWeapon(2, Element.Fire));
            }
            weapons[slot] = new TurnWeapon(code, element);
            Battle.Weapons = weapons.ToArray();
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = enemy.MaxHp = 900;
            }
            Battle.Target = 0;
            Invoke("ResetFightView");
        }

        // 사건을 차례로 재생하며 타격마다 확인한다. 같은 타격을 두 번 부르지 않는다.
        private void PlayHits(System.Action<TurnEvent> hit)
        {
            TurnEvent seen = null;
            for (int i = 0; i < 6000 && Animating; i++)
            {
                Send("AdvanceFightMotion", 0.01f);
                var now = (TurnEvent)Read("fightEvent");
                if (now != null && now != seen && now.Kind == TurnEventKind.Hit && now.Slot >= 0)
                {
                    seen = now;
                    hit(now);
                }
            }
            Assert.That(Animating, Is.False, "재생이 끝난다");
        }

        // FightShot은 비공개라 값을 이름으로 읽는다.
        private List<(float due, int enemy)> Shots()
        {
            var result = new List<(float, int)>();
            foreach (object shot in (IEnumerable)Read("fightShots"))
            {
                System.Type type = shot.GetType();
                result.Add(((float)type.GetField("Due").GetValue(shot), (int)type.GetField("Enemy").GetValue(shot)));
            }
            return result;
        }

        private void SwapHint() => Call("FightSwap", Battle.HintA, Battle.HintB);

        [UnityTest]
        public IEnumerator BurstFiresOnceForEveryHit([Values(1, 3, 5, 6)] int kind, [Values(0, 1)] int slot)
        {
            ArmFight(kind, Element.Fire, slot);
            SwapHint();
            string settled = JsonUtility.ToJson(Battle);
            int hits = 0;
            PlayHits(hit =>
            {
                if (hit.Slot != slot)
                {
                    return;
                }
                hits++;
                float now = (float)Read("fightImpactTime");
                Assert.That(Shots().Exists(s => s.enemy == hit.Enemy && Mathf.Abs(s.due - now) < 0.002f), Is.True,
                    $"{hits}번째 타격과 같은 순간에 같은 적에게 도착한다");
            });
            Assert.That(hits, Is.GreaterThanOrEqualTo(2));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(settled), "연출은 전투 결과를 바꾸지 않는다");
            yield return null;
        }

        [UnityTest]
        public IEnumerator LastRoundFiresOneShot()
        {
            ArmFight((int)WeaponKind.SubmachineGun, Element.Fire);
            // 바람 룬이 먼저 장전하지 않게 번개만 맞춰지는 판을 쓴다.
            LethalRuneBoard();
            foreach (TurnEnemy enemy in Battle.Enemies)
            {
                enemy.Hp = 900;
                enemy.Explosion = 0;
            }
            Battle.Weapons[0].Ammo = 1;
            SwapHint();
            int first = Battle.Events.FindIndex(e => e.Kind == TurnEventKind.Basic && e.Slot == 0);
            Assert.That(Battle.Events[first].Value, Is.EqualTo(1));
            int most = 0;
            PlayHits(hit => most = Mathf.Max(most, Shots().Count));
            Assert.That(most, Is.EqualTo(1), "탄약이 한 발이면 한 번만 쏜다");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BurstFollowsNewTargetWithoutRestarting()
        {
            ArmFight((int)WeaponKind.AssaultRifle, Element.Fire);
            Assert.That(Battle.Enemies.Length, Is.GreaterThan(1));
            // 룬 피해와 관계없이 첫 발에 쓰러지게 연출 사건을 직접 넣는다.
            var events = (Queue<TurnEvent>)Read("fightSequence");
            TurnEnemy[] enemies = Battle.Enemies;
            events.Enqueue(new TurnEvent { Kind = TurnEventKind.Hit, Slot = 0, Enemy = 0, Enemies = enemies });
            events.Enqueue(new TurnEvent { Kind = TurnEventKind.Death, Slot = -1, Enemy = 0, Enemies = enemies });
            events.Enqueue(new TurnEvent { Kind = TurnEventKind.Hit, Slot = 0, Enemy = 1, Enemies = enemies });
            Send("BeginFightEvent", new TurnEvent { Kind = TurnEventKind.Basic, Slot = 0, Enemy = 0, Enemies = enemies });
            var targets = new List<int>();
            int frame = 0;
            PlayHits(hit =>
            {
                float now = (float)Read("fightImpactTime");
                targets.Add(Shots().Find(s => Mathf.Abs(s.due - now) < 0.002f).enemy);
                int current = (int)typeof(TurnVoyage).GetMethod("HeroActionFrame", Hidden).Invoke(runner, null);
                Assert.That(current, Is.GreaterThan(frame), "동작이 처음으로 돌아가지 않는다");
                frame = current;
            });
            Assert.That(targets, Is.EqualTo(new[] { 0, 1 }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator CarbineShieldDoesNotShoot([Values(0, 1)] int slot)
        {
            ArmFight(12 + (int)WeaponKind.Carbine, Element.Water, slot);
            float shot = Sounds.PlayedAt(Sfx.Shot);
            Send("BeginFightEvent", new TurnEvent
            {
                Kind = TurnEventKind.Skill, Slot = slot, Enemy = -1, Value = 10, Text = "보호막", Enemies = Battle.Enemies
            });
            Assert.That(Shots(), Is.Empty);
            Assert.That(Read("fightAttack"), Is.Null, "쏘는 자세를 하지 않는다");
            Assert.That(Read("fightShieldTime"), Is.EqualTo(Read("fightPoseClock")));
            Send("AdvanceFightMotion", 0.1f);
            yield return Shoot("Shield" + slot);
            PlayHits(_ => { });
            Assert.That(Sounds.PlayedAt(Sfx.Shot), Is.EqualTo(shot), "총성이 나지 않는다");
        }

        // 모든 계열을 대표 무기와 보조 무기로 끝까지 재생한다. RR_SHOT_DIR을 주면 타격 순간을 남긴다.
        [UnityTest]
        public IEnumerator EveryWeaponPlaysToTheEnd([NUnit.Framework.Range(0, 11)] int kind)
        {
            for (int slot = 0; slot < 2; slot++)
            {
                ArmFight(kind, Element.Fire, slot);
                SwapHint();
                bool found = false;
                for (int i = 0; i < 6000 && Animating && !found; i++)
                {
                    Send("AdvanceFightMotion", 0.01f);
                    found = ((TurnEvent)Read("fightAttack"))?.Slot == slot;
                }
                Assert.That(found, Is.True, "공격이 재생된다");
                float reach = (float)Read("fightDuration") - 0.02f;
                Send("AdvanceFightMotion", reach);
                yield return Shoot($"Motion{kind:00}_{slot}a");
                Send("AdvanceFightMotion", 0.04f);
                yield return Shoot($"Motion{kind:00}_{slot}m");
                Send("AdvanceFightMotion", 0.12f);
                yield return Shoot($"Motion{kind:00}_{slot}b");
                PlayHits(_ => { });
            }
            yield return null;
        }
    }
}
