using System;
using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        private Voyage AtEvent(StopEvent kind)
        {
            Voyage voyage = AtStop(StopKind.Event);
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
            while (voyage.Happening != kind)
            {
                voyage.Seed++;
            }
            voyage.Gold = 100;
            voyage.Hp = 60;
            voyage.Fever = 75;
            voyage.Potions[0] = 0;
            voyage.Registered[13 * 5] = voyage.Direct[13] = true;
            voyage.Weapons.Add(new VoyageWeapon { Code = 13 });
            return voyage;
        }

        [UnityTest]
        public IEnumerator EveryEventScreenShowsItsTerms()
        {
            foreach (StopEvent kind in Enum.GetValues(typeof(StopEvent)))
            {
                Assert.That(Call("VEventArt", kind) as UnityEngine.Object, Is.Not.Null, kind + " 그림");
                Voyage voyage = AtEvent(kind);
                yield return CheckTouch("Event" + kind, "지나치기");
                if (kind == StopEvent.Smith)
                {
                    Assert.That(Has("정비0"), Is.False, "T1은 맡길 수 없다");
                    yield return Click("정비1");
                    yield return Shoot("event-smith-picked");
                }
                yield return Click(StoryBook.Line("event.action", (int)kind));
                Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Map), kind.ToString());
                Assert.That(voyage.IsValid(), Is.True, kind.ToString());
            }
        }

        [UnityTest]
        public IEnumerator EventEffectsReachTheNextFight()
        {
            Voyage voyage = AtEvent(StopEvent.Smith);
            yield return Click("정비1");
            yield return Click(StoryBook.Line("event.action", (int)StopEvent.Smith));
            voyage.NextMoveLoss = 1;
            voyage.NextEnemyHp = 20;
            voyage.ShopDeal = 20;
            voyage.Routes = new[] { StopKind.Normal };
            Show("Main");
            yield return WaitForButton(t => t == "일반 전투 진입");
            yield return Shoot("event-pending");
            yield return Click("일반 전투 진입");
            Assert.That(Battle, Is.Not.Null);
            Assert.That(Battle.Moves, Is.EqualTo(2));
            Assert.That(Battle.Bonuses.EnemyHp, Is.EqualTo(20));
            Assert.That(Battle.Weapons[1].Required, Is.EqualTo(new TurnWeapon(13, Subcom.Realtime.Element.Wind).Required - 1));
            Call("SaveGame");
            Call("Restore");
            Assert.That(Battle, Is.Not.Null, "정비한 무기로 저장한 전투를 이어 한다");
            Assert.That(Battle.Weapons[1].Tuned && Run.Weapons[1].Tuned, Is.True);
        }

        [UnityTest]
        public IEnumerator SpecialEntryChangesNothingUntilFightStarts()
        {
            Voyage voyage = UseVoyage(false);
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
            voyage.Routes = new[] { StopKind.Special };
            Show("Main");
            yield return WaitForButton(t => t.EndsWith(" 진입"));
            string model = JsonUtility.ToJson(voyage);
            string stored = Stored();

            Write("vTapLock", 0f);
            Press(t => t.EndsWith(" 진입"));
            Assert.That(Leaf, Is.EqualTo("SpecialEntry"));
            AssertJustLocked();
            yield return CheckTouch("SpecialEntry", "전투 시작");
            Write("vTapLock", 0f);
            Press(t => t == "지도로");
            Assert.That(Leaf, Is.EqualTo("Main"));
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            Assert.That(Stored(), Is.EqualTo(stored));
            Assert.That(Battle, Is.Null);

            yield return WaitForButton(t => t.EndsWith(" 진입"));
            Write("vTapLock", 0f);
            Press(t => t.EndsWith(" 진입"));
            BackUnlocked();
            Assert.That(Leaf, Is.EqualTo("Main"), "뒤로 가기는 지도로");
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));

            yield return WaitForButton(t => t.EndsWith(" 진입"));
            Write("vTapLock", 0f);
            Press(t => t.EndsWith(" 진입"));
            yield return WaitForButton(t => t == "전투 시작");
            Write("vTapLock", 0f);
            Press(t => t == "전투 시작");
            Assert.That(voyage.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(Battle, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator TreasureKindsShowBeforeEntryAndThreeItemsFit()
        {
            Voyage voyage = UseVoyage(false);
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
            voyage.Routes = new[] { StopKind.Special };
            foreach (string name in new[] { "보물선", "유물 창고", "보석 광맥" })
            {
                var kind = (TreasureKind)(Array.IndexOf(new[] { "보물선", "유물 창고", "보석 광맥" }, name) + 1);
                while (voyage.TreasureAt(voyage.NextFloor, voyage.NodeOf(0)) != kind)
                {
                    voyage.Seed++;
                    voyage.Routes = new[] { StopKind.Special };
                }
                Show("Main");
                yield return WaitForButton(t => t == name + " 진입");
                yield return Shoot("treasure-" + kind);
            }
            var pack = new RewardPack { Gold = 60, Coins = 40 };
            for (int slot = 0; slot < 2; slot++)
            {
                pack.Items.Add(new Product
                {
                    Kind = ProductKind.Equipment, Code = slot,
                    Gear = new Outfit { Slot = slot, Options = new[] { 0 }, Locked = new bool[1] }
                });
            }
            pack.Items.Add(new Product { Kind = ProductKind.Potion, Code = 0 });
            pack.Relics.AddRange(new[] { 1, 6, 9 });
            voyage.Packs.Add(pack);
            voyage.Phase = VoyagePhase.Reward;
            Show("Main");
            yield return CheckTouch("RewardThree", "묶음0");
        }
    }
}
