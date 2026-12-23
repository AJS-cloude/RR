using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // (x+y)%4 배경에는 매치와 번개(4)가 없다. Swap(2,3)이 번개 L 5칸을 만들고 룬 처치 자폭으로 사망한다.
        private void LethalRuneBoard()
        {
            TurnBattle battle = Battle;
            for (int i = 0; i < battle.Board.Length; i++)
            {
                battle.Board[i] = (Subcom.Realtime.Element)((i % battle.Size + i / battle.Size) % 4);
                battle.Sealed[i] = false;
            }
            foreach (int i in new[] { 0, 1, 3, 2 + battle.Size, 2 + 2 * battle.Size })
            {
                battle.Board[i] = Subcom.Realtime.Element.Lightning;
            }
            battle.HintA = 2;
            battle.HintB = 3;
            battle.Armor = 0;
            foreach (TurnEnemy enemy in battle.Enemies)
            {
                enemy.Shield = 0;
                enemy.Reflection = 0;
                enemy.Thorns = 0;
                enemy.Counter = 0;
                enemy.Explosion = 200;
                enemy.Hp = 1;
            }
        }

        [UnityTest]
        public IEnumerator DefeatWithLeftoverChargeSettlesOnce([Values(false, true)] bool oldRecord,
            [Values(false, true)] bool revived)
        {
            EnterFight();
            Voyage voyage = Run;
            var lightning = Subcom.Realtime.Element.Lightning;
            voyage.Gold = 100;
            voyage.Registered[19 * 5 + (int)lightning] = true;
            voyage.Weapons[0].Code = 19;
            voyage.Weapons[0].Element = lightning;
            Battle.Weapons[0] = new TurnWeapon(19, lightning, 2);
            Battle.Bonuses.SkillKeep = 3;
            Battle.Bonuses.ConsumableRevives = 0;
            Battle.Bonuses.PermanentRevives = 0;
            voyage.Potions[0] = 0;
            Battle.Potions[0] = 0;
            // 10층 첫 도달 보석이 아직 지급되지 않은 항해로 만든다.
            voyage.Reached = 10;
            runner.enabled = false;
            if (revived)
            {
                // 한 적의 공격으로 부활을 쓴 뒤 다음 행동에서 사망한다.
                voyage.Relics.Add(2);
                voyage.RelicHistory.Add(2);
                Battle.Bonuses.ConsumableRevives = 1;
                Battle.Armor = 0;
                for (int i = 0; i < Battle.Enemies.Length; i++)
                {
                    Battle.Enemies[i].Ready = i == 0 ? 1 : 9;
                }
                Battle.Enemies[0].Action = TurnAction.Attack;
                Battle.Enemies[0].Amount = 200;
                Assert.That(Battle.EndTurn(), Is.True);
                Assert.That(Battle.Hp, Is.EqualTo(1));
                Assert.That(Battle.Bonuses.ConsumableRevives, Is.EqualTo(0));
            }
            LethalRuneBoard();
            Assert.That(Battle.IsValid(), Is.True, "교환 전");
            Assert.That(voyage.PendingMilestoneGems, Is.GreaterThan(0));
            int expected = voyage.Coins + voyage.Conversion(true) + voyage.Performance + voyage.PendingMilestoneGems;
            int voyageId = voyage.RunId;
            // 다른 칸에는 정상인 이전 기록을 남긴다.
            Invoke("SaveGame");
            if (oldRecord)
            {
                Assert.That(Battle.Swap(2, 3), Is.True);
                Battle.Weapons[0].Charge = 3;
                Invoke("SaveGame");
            }
            else
            {
                Call("FightSwap", 2, 3);
            }
            Assert.That(Battle.Lost, Is.True);

            object[] args = { PlayerPrefs.GetString(testKey + ((long)Read("generation") % 2)), null };
            MethodInfo accept = typeof(TurnVoyage).GetMethod("VTryAccept", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(accept.Invoke(null, args), Is.True, "서버 기록 적용 판정");

            // 첫 실행에서 정산하고, 그 뒤 두 번 더 실행해도 그대로다.
            for (int launch = 0; launch < 3; launch++)
            {
                yield return LoadScene();
                Assert.That(Battle, Is.Null);
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result), "이전 칸이나 지도로 물러나지 않는다");
                Assert.That(Run.Defeated, Is.True);
                Assert.That(Run.Coins, Is.EqualTo(expected), "보석 1회");
                Assert.That(Run.RunId, Is.EqualTo(voyageId));
                Assert.That(Run.SettlementId, Is.EqualTo(voyageId));
                Assert.That(Run.Potions, Is.All.EqualTo(-1));
                Assert.That(Run.Relics, Is.Empty);
            }
        }
    }
}
