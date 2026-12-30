using System.Reflection;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnModelTests
    {
        // (x+y)%4 배경에는 매치와 번개(4)가 없다. Swap(2,3)이 번개 L 5칸을 만든다.
        private static void LethalBoard(TurnBattle battle, string death)
        {
            for (int i = 0; i < battle.Board.Length; i++)
            {
                battle.Board[i] = (Element)((i % battle.Size + i / battle.Size) % 4);
                battle.Sealed[i] = false;
            }
            foreach (int i in new[] { 0, 1, 3, 2 + battle.Size, 2 + 2 * battle.Size })
            {
                battle.Board[i] = Element.Lightning;
            }
            battle.HintA = 2;
            battle.HintB = 3;
            battle.Armor = 0;
            foreach (TurnEnemy enemy in battle.Enemies)
            {
                enemy.Shield = 0;
                enemy.Reflection = 0;
                enemy.Explosion = death == "rune" ? 200 : 0;
                enemy.Thorns = death == "thorns" ? 200 : 0;
                enemy.Counter = death == "counter" ? 200 : 0;
                if (death is "rune" or "win")
                {
                    enemy.Hp = 1;
                }
                else
                {
                    enemy.Hp = enemy.MaxHp = 10000;
                }
            }
        }

        private static TurnBattle SwapLethal(string death, int skillKeep, int charge = 2)
        {
            var charged = new TurnWeapon(19, charge);
            // 가시·반격은 T1 범위 무기(코드 8)가 먼저 때려 L 모양 무기의 충전이 남는다.
            TurnWeapon[] weapons = death is "thorns" or "counter" ?
                new[] { new TurnWeapon(8), charged } : new[] { charged };
            TurnBattle battle = TurnBattle.Create(1, 3, 1, TurnFight.Normal, 100, 100, weapons, new[] { -1, -1, -1 }, 0,
                false, new TurnBonuses { SkillKeep = skillKeep });
            LethalBoard(battle, death);
            Assert.That(battle.IsValid(), Is.True, "교환 전");
            Assert.That(battle.Swap(2, 3), Is.True);
            return battle;
        }

        [TestCase("rune")]
        [TestCase("thorns")]
        [TestCase("counter")]
        public void DeathBeforeSkillKeepsSaveValid(string death)
        {
            TurnBattle battle = SwapLethal(death, 3);
            Assert.That(battle.Lost, Is.True);
            Assert.That(battle.Weapons[battle.Weapons.Length - 1].Charge, Is.EqualTo(2));
            Assert.That(JsonUtility.FromJson<TurnBattle>(JsonUtility.ToJson(battle)).IsValid(), Is.True);
        }

        [TestCase(0)]
        [TestCase(2)]
        public void DeathWithSmallSkillKeepStaysValid(int skillKeep)
        {
            TurnBattle battle = SwapLethal("rune", skillKeep);
            Assert.That(battle.Lost, Is.True);
            Assert.That(battle.Weapons[0].Charge, Is.EqualTo(skillKeep));
            Assert.That(battle.IsValid(), Is.True);
        }

        // 모양 하나에 충전 1이다. 0에서는 1이 남아 이월되고, 2에서는 요구량 3을 채워 스킬에 모두 쓴다.
        [TestCase(0, 1)]
        [TestCase(2, 0)]
        public void VictoryAfterLethalBoardKeepsCharge(int charge, int left)
        {
            TurnBattle battle = SwapLethal("win", 3, charge);
            Assert.That(battle.Won, Is.True);
            Assert.That(battle.Weapons[0].Charge, Is.EqualTo(left));
            Assert.That(battle.IsValid(), Is.True);
        }

        [Test]
        public void OnlyOldDefeatRecordAcceptsFullCharge()
        {
            TurnBattle battle = SwapLethal("rune", 3);
            battle.Weapons[0].Charge = 3;
            Assert.That(battle.IsValid(), Is.True, "옛 패배 기록");
            battle.Weapons[0].Charge = 4;
            Assert.That(battle.IsValid(), Is.False);
            battle.Weapons[0].Charge = -1;
            Assert.That(battle.IsValid(), Is.False, "음수");
            battle.Weapons[0].Charge = 3;
            battle.Bonuses.SkillKeep = 2;
            Assert.That(battle.IsValid(), Is.False);

            battle.Bonuses.SkillKeep = 3;
            battle.Lost = false;
            battle.Won = true;
            battle.Hp = 1;
            foreach (TurnEnemy enemy in battle.Enemies)
            {
                enemy.Hp = 0;
            }
            battle.Target = -1;
            Assert.That(battle.IsValid(), Is.False, "승리 기록");
            battle.Weapons[0].Charge = 2;
            Assert.That(battle.IsValid(), Is.True, "충전만 판정한 것인지 확인");

            TurnBattle open = NewBattle(1, 3);
            open.Bonuses.SkillKeep = 3;
            open.Weapons[0] = new TurnWeapon(19, 3);
            Assert.That(open.IsValid(), Is.False, "진행 중");

            TurnBattle first = SwapLethal("rune", 3);
            first.Weapons[0] = new TurnWeapon(2, 1);
            Assert.That(first.IsValid(), Is.False, "T1");
        }

        // 요구량 0, 6, 5, 4, 3인 무기. T1(요구량 0)은 충전 0 한 칸을 확인한다.
        [TestCase(2)]
        [TestCase(14)]
        [TestCase(12)]
        [TestCase(13)]
        [TestCase(18)]
        public void VictoryCarryIsUnchanged(int code)
        {
            var resolve = typeof(TurnBattle).GetMethod("ResolveOutcome",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            int limit = System.Math.Max(1, new TurnWeapon(code).Required);
            for (int keep = 0; keep <= 3; keep++)
            {
                for (int charge = 0; charge < limit; charge++)
                {
                    TurnBattle battle = NewBattle(1, 3);
                    battle.Bonuses.SkillKeep = keep;
                    battle.Weapons[0] = new TurnWeapon(code, charge);
                    foreach (TurnEnemy enemy in battle.Enemies)
                    {
                        enemy.Hp = 0;
                    }
                    battle.Target = -1;
                    resolve.Invoke(battle, null);
                    Assert.That(battle.Weapons[0].Charge, Is.EqualTo(System.Math.Min(charge, keep)), $"{keep}/{charge}");
                    Assert.That(battle.IsValid(), Is.True, $"{keep}/{charge}");
                }
            }
        }
    }
}
