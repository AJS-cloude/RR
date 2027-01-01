using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 룬 장착 화면(U1). 끼우고 빼기, 저장, 파편 예정 확인 창, 연 곳으로 돌아가기, 열 수 없는 곳을 본다.
    // 수치와 거절 규칙은 tools/TurnChecks의 RuneCases가 맡는다.
    public sealed partial class TurnVoyageSceneTests
    {
        // 2번에 칸이 하나인 보조 무기를 들고 모든 안내를 본 지도.
        private Voyage AtMapWithBag()
        {
            Voyage voyage = UseVoyage(false);
            SeeAllTips(voyage);
            voyage.Registered[5] = true;
            voyage.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
            Assert.That(voyage.IsValid(), Is.True);
            Show("Main");
            return voyage;
        }

        private static void SeeAllTips(Voyage voyage)
        {
            foreach (StoryTip tip in Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
        }

        private static Outfit Worn(Voyage voyage, int slot, int grade, int sockets)
        {
            var gear = new Outfit
            {
                Slot = slot, Grade = grade, Options = new[] { 0, 1, 2 }, Locked = new bool[3],
                Sockets = new RuneSockets(sockets)
            };
            voyage.Inventory.Add(gear);
            voyage.Equipped[slot] = voyage.Inventory.Count - 1;
            return gear;
        }

        // 출항 전부터 갖고 있던 룬이 가방에 있는 상태. Gain은 그런 룬을 보관함에 넣는다.
        private static Rune Mine(Voyage voyage, Element element, int tier)
        {
            Rune rune = voyage.Pouch.Gain(element, tier, true);
            rune.Gained = false;
            return rune;
        }

        private string FootTitle => Actions.Find(a => a.area.y > 1080).title;

        // 창이나 룬 화면에서 안내 문구가 누를 버튼을 가리지 않는다.
        private void AssertToastClearOfButtons()
        {
            var area = (Rect)Call("VToastArea");
            foreach (var action in Actions)
            {
                Assert.That(action.area.Overlaps(area), Is.False, $"안내가 '{action.title}'을 가림");
            }
        }

        [UnityTest]
        public IEnumerator BagSocketsMainWeaponAndNextFightUsesIt()
        {
            Voyage voyage = AtMapWithBag();
            Rune water = voyage.Pouch.Gain(Element.Water, 3, true);
            Rune bolt = voyage.Pouch.Gain(Element.Lightning, 1, true);
            yield return Click("가방");
            Assert.That(Leaf, Is.EqualTo("Runes"));
            yield return CheckTouch("Bag", "룬칸0");
            Assert.That(FootTitle, Is.Not.EqualTo("끼우기"), "룬을 고르기 전");
            yield return Click("룬" + water.Id);
            yield return WaitForButton(t => t == "끼우기");
            yield return ShootSizes("bag-preview");
            yield return Click("끼우기");
            Assert.That(voyage.Weapons[0].Sockets.Ids[0], Is.EqualTo(water.Id));
            Assert.That(Read("toast"), Is.EqualTo("룬을 끼웠습니다"));
            Assert.That(Leaf, Is.EqualTo("Runes"), "이어서 끼울 수 있게 화면에 남는다");
            AssertJustLocked();
            yield return Click("룬" + bolt.Id);
            yield return Click("끼우기");
            Assert.That(voyage.Weapons[0].Sockets.Ids[1], Is.EqualTo(bolt.Id), "다음 빈 칸에 이어서 끼운다");
            yield return WaitForButton(t => t == "룬칸1");
            AssertToastClearOfButtons();
            yield return ShootSizes("bag-socketed");

            yield return ReopenAtSavedScreen();
            Assert.That(Run.Weapons[0].Sockets.Ids[0], Is.EqualTo(water.Id));
            Run.Routes = new[] { StopKind.Normal };
            Assert.That(Run.Enter(0), Is.True);
            Invoke("BeginBattle");
            Assert.That(Battle.Weapons[0].MainRune, Is.EqualTo((int)Element.Water + 1));
            Assert.That(Battle.Weapons[0].Extra[(int)Element.Lightning], Is.GreaterThan(0));
            Show("Main");
            SetPopup("Weapon");
            Write("fightDetail", 0);
            string text = (string)Call("FightRuneText", 0);
            Assert.That(text, Does.Contain("물(주)·번개").And.Contain("전투가 끝난 뒤"));
            Assert.That(Call("FightRuneText", 1), Is.EqualTo(""), "룬이 없는 무기에는 줄이 없다");
            yield return ShootSizes("fight-weapon-rune");
        }

        [UnityTest]
        public IEnumerator FilledHoleRemovesAndSwaps()
        {
            Voyage voyage = AtMapWithMainRunes();
            SeeAllTips(voyage);
            int water = voyage.Weapons[0].Sockets.Ids[0];
            Rune fire = Mine(voyage, Element.Fire, 2);
            yield return Click("가방");
            yield return Click("룬칸0");
            yield return WaitForButton(t => t == "빼기");
            yield return ShootSizes("bag-remove");
            yield return Click("룬" + fire.Id);
            yield return Click("바꿔 끼우기");
            Assert.That(voyage.Weapons[0].Sockets.Ids[0], Is.EqualTo(fire.Id));
            Assert.That(voyage.Pouch.Find(water).Place, Is.EqualTo(RunePlace.Bag));
            yield return Click("룬칸1");
            yield return Click("빼기");
            Assert.That(voyage.Weapons[0].Sockets.Ids[1], Is.Zero);
            Assert.That(voyage.Pouch.Runes.Exists(r => r.Marked), Is.False, "메인에서는 표시가 붙지 않는다");
            Assert.That(voyage.IsValid(), Is.True);
        }

        // R-AC16. 이번 항해의 룬을 보조 무기에 끼울 때는 먼저 묻는다.
        [UnityTest]
        public IEnumerator SubWeaponAsksBeforeMarking()
        {
            Voyage voyage = AtMapWithBag();
            Rune water = voyage.Pouch.Gain(Element.Water, 2, true);
            Rune mine = Mine(voyage, Element.Fire, 2);
            Invoke("SaveGame");
            string stored = Stored();
            yield return Click("가방");
            yield return Click("룬무기1");
            yield return Click("룬" + water.Id);
            string model = JsonUtility.ToJson(voyage);
            yield return WaitForButton(t => t == "끼우기");
            Rect put = Press(t => t == "끼우기");
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model), "묻기만 한다");
            AssertJustLocked();
            yield return CheckTouch("RuneMarkAsk", "파편 예정으로 끼우기");
            yield return ShootSizes("rune-mark-ask");
            Assert.That(Actions.ConvertAll(a => a.title), Is.EquivalentTo(new[] { "취소", "파편 예정으로 끼우기" }));
            Assert.That(Actions.Find(a => a.title == "취소").area.Contains(put.center), Is.True, "연타는 취소다");
            AssertToastClearOfButtons();
            yield return Click("취소");
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            Assert.That(Stored(), Is.EqualTo(stored), "취소는 저장하지 않는다");

            yield return Click("끼우기");
            yield return WaitForButton(t => t == "파편 예정으로 끼우기");
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Runes"), "뒤로 가기는 창만 닫는다");
            yield return Click("끼우기");
            yield return Click("파편 예정으로 끼우기");
            Assert.That(water.Marked && voyage.Weapons[1].Sockets.Ids[0] == water.Id, Is.True);
            yield return WaitForButton(t => t == "룬칸0");
            yield return ShootSizes("bag-marked");

            yield return ReopenAtSavedScreen();
            Assert.That(Run.Pouch.Find(water.Id).Marked, Is.True);
            yield return Click("가방");
            yield return Click("룬무기1");
            yield return Click("룬칸0");
            yield return Click("룬" + mine.Id);
            yield return Click("바꿔 끼우기");
            Assert.That(Run.Weapons[1].Sockets.Ids[0], Is.EqualTo(mine.Id), "원래 갖고 있던 룬은 묻지 않는다");
            Assert.That(Run.Pouch.Find(mine.Id).Marked, Is.False);
            yield return WaitForButton(t => t == "룬" + water.Id);
            yield return ShootSizes("bag-marked-list");
        }

        [UnityTest]
        public IEnumerator GearTakesOnlyOwnedRunesAndShowsAutoPair()
        {
            Voyage voyage = AtMapWithBag();
            Outfit chest = Worn(voyage, RuneRules.ChestSlot, 4, 3);
            Rune gained = voyage.Pouch.Gain(Element.Fire, 1, true);
            Rune water = Mine(voyage, Element.Water, 5);
            Rune bolt = Mine(voyage, Element.Lightning, 4);
            Write("vSlot", 0);
            yield return Click("가방");
            yield return Click("장비");
            yield return Click("룬" + gained.Id);
            yield return null;
            yield return null;
            Assert.That(Has("끼우기"), Is.False, "이번 항해의 룬은 장비에 끼울 수 없다");
            yield return ShootSizes("bag-gear-gained");
            yield return Click("룬" + water.Id);
            yield return Click("끼우기");
            yield return Click("룬" + bolt.Id);
            yield return WaitForButton(t => t == "끼우기");
            RuneSockets sockets = chest.Sockets;
            string change = (string)Call("VRuneChange", sockets, bolt);
            Assert.That(change, Does.Contain("시작 FEVER").Or.Contain("공격력").Or.Contain("스킬 피해"), "자동으로 켜질 짝");
            yield return ShootSizes("bag-gear-preview");
            yield return Click("끼우기");
            Assert.That(voyage.WornBonus.Pairs.Count, Is.EqualTo(1));
            yield return WaitForButton(t => t == "룬칸2");
            yield return ShootSizes("bag-gear-pair");

            yield return ReopenAtSavedScreen();
            Assert.That(Run.Inventory[0].Sockets.Ids[1], Is.EqualTo(bolt.Id));
            Assert.That(Run.WornBonus.Pairs.Count, Is.EqualTo(1));
        }

        // C5-06, C6-06. 가방이 가득 차면 빼지 못하고, 항해 중에는 보관함의 룬이 보이지 않는다.
        [UnityTest]
        public IEnumerator FullBagBlocksRemovalAndStorageStaysHidden()
        {
            Voyage voyage = AtMapWithMainRunes();
            SeeAllTips(voyage);
            for (int i = 0; i < RunePouch.BagSpare; i++)
            {
                voyage.Pouch.Gain((Element)(i % 5), i % 5 + 1, true).Gained = i % 2 == 0;
            }
            Rune stored = voyage.Pouch.Gain(Element.Earth, 5, false);
            Assert.That(stored.Place, Is.EqualTo(RunePlace.Storage));
            Assert.That(voyage.IsValid(), Is.True);
            yield return Click("가방");
            yield return Click("룬칸0");
            yield return null;
            yield return null;
            Assert.That(Has("빼기"), Is.False);
            Assert.That(Has("룬" + stored.Id), Is.False, "보관함의 룬");
            yield return CheckTouch("BagFull", "룬칸0");
            yield return ShootSizes("bag-full");
            string model = JsonUtility.ToJson(voyage);
            Call("VUseRune", false);
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            Assert.That(Read("toast"), Is.EqualTo("지금은 룬을 바꿀 수 없습니다"));
        }

        [UnityTest]
        public IEnumerator BagReturnsToWhereItOpened()
        {
            foreach (StopKind stop in new[] { StopKind.Normal, StopKind.Shop, StopKind.Rest })
            {
                Voyage voyage = stop == StopKind.Normal ? AtMapWithBag() : AtStop(stop);
                SeeAllTips(voyage);
                VoyagePhase phase = voyage.Phase;
                yield return CheckTouch("BagDoor" + stop, "가방");
                yield return ShootSizes("bag-door-" + stop);
                yield return Click("가방");
                yield return WaitForButton(t => t == "‹");
                yield return BackUnlockedFromRunes();
                Assert.That(voyage.Phase, Is.EqualTo(phase));
                yield return Click("가방");
                yield return Click("‹");
                Assert.That(Leaf, Is.EqualTo("Main"));
                Assert.That(voyage.Phase, Is.EqualTo(phase));
            }
        }

        private IEnumerator BackUnlockedFromRunes()
        {
            Assert.That(Leaf, Is.EqualTo("Runes"));
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Leaf, Is.EqualTo("Main"));
            yield return null;
        }

        // 2027-01-02 사용자 확정. 가방은 지도, 상점, 휴식에서만 연다.
        [UnityTest]
        public IEnumerator BagDoesNotOpenInRewardsOrFights()
        {
            int wind = RuneRules.Code(Element.Wind, 2);
            AtRuneReward(new Product { Kind = ProductKind.Rune, Code = wind }, RunePouch.BagSpare);
            yield return WaitForButton(t => t == "묶음0");
            Assert.That(OpensBag(), Is.Empty, "보상 묶음");
            yield return Click("묶음0");
            yield return Click("선택한 묶음 확정");
            yield return WaitForButton(t => t == "획득 포기");
            Assert.That(OpensBag(), Is.Empty, "룬 칸이 가득 찬 보상");
            yield return Click("획득 포기");
            yield return WaitForButton(t => t == "확인하고 항로로");
            Assert.That(OpensBag(), Is.Empty, "지급 결과");

            EnterFight();
            yield return null;
            yield return null;
            Assert.That(OpensBag(), Is.Empty, "전투");
            Show("Continue");
            yield return WaitForButton(t => t == "이어하기");
            Assert.That(OpensBag(), Is.Empty, "전투 중의 항해 일지");
        }

        private List<string> OpensBag() =>
            Actions.FindAll(a => a.title.Contains("가방") || a.title.Contains("룬 장착")).ConvertAll(a => a.title);

        [UnityTest]
        public IEnumerator PreviewMapShowsBagWithoutChanges()
        {
            Voyage voyage = AtMapWithBag();
            Rune water = voyage.Pouch.Gain(Element.Water, 2, true);
            Write("vMapPreview", true);
            yield return Click("가방");
            yield return Click("룬" + water.Id);
            yield return null;
            yield return null;
            Assert.That(Has("끼우기"), Is.False);
            yield return ShootSizes("bag-readonly");
            Call("VUseRune", false);
            Assert.That(voyage.Weapons[0].Sockets.Ids[0], Is.Zero);
            Write("vMapPreview", false);
            voyage.PendingAd = 1;
            Call("VUseRune", false);
            Assert.That(voyage.Weapons[0].Sockets.Ids[0], Is.Zero, "광고를 기다리는 동안");
        }

        [UnityTest]
        public IEnumerator FailedSaveKeepsWarningOffButtons()
        {
            Voyage voyage = AtMapWithMainRunes();
            SeeAllTips(voyage);
            yield return Click("가방");
            yield return Click("룬칸0");
            yield return WaitForButton(t => t == "빼기");
            WatchWrites(true);
            Press(t => t == "빼기");
            AssertSaveFailed();
            yield return WaitForButton(t => t == "룬칸0");
            AssertToastClearOfButtons();
            yield return ShootSizes("bag-save-failed");

            Show("Main");
            AtMapWithMainRunes();
            yield return WaitForButton(t => t == "정렬0");
            DragWeapon(0, 1);
            yield return WaitForButton(t => t == "순서 바꾸기");
            AssertToastClearOfButtons();
            Invoke("SaveGame");
            yield return ShootSizes("swap-ask-save-failed");
            WatchWrites(false);
        }

        // 항구. 착용 장비의 룬과 보관함 40칸.
        [UnityTest]
        public IEnumerator PortSocketsGearFromStorage()
        {
            Voyage voyage = AtPort(500);
            Worn(voyage, RuneRules.ChestSlot, 4, 3);
            Rune water = voyage.Pouch.Gain(Element.Water, 5, false);
            Write("vSlot", 0);
            Show("Outfit");
            yield return CheckTouch("OutfitRunes", "룬 장착");
            yield return ShootSizes("outfit-runes");
            yield return Click("룬 장착");
            yield return CheckTouch("PortRunes", "룬칸0");
            yield return Click("룬" + water.Id);
            yield return Click("끼우기");
            Assert.That(voyage.Inventory[0].Sockets.Ids[0], Is.EqualTo(water.Id));
            while (voyage.Pouch.Count(RunePlace.Storage) < RunePouch.StorageLimit)
            {
                int i = voyage.Pouch.Runes.Count;
                Assert.That(voyage.Pouch.Gain((Element)(i % 5), i % 5 + 1, false), Is.Not.Null);
            }
            yield return Click("룬칸0");
            yield return null;
            yield return null;
            Assert.That(Has("빼기"), Is.False, "보관함이 가득 차면 뺄 수 없다");
            yield return ShootSizes("port-runes-full");
            Write("vScroll", 9999f);
            yield return null;
            yield return null;
            Assert.That(Has("룬" + voyage.Pouch.Runes[^1].Id), Is.True, "끝까지 내린 마지막 룬");
            yield return CheckTouch("PortRunesScrolled", "룬칸0");
            yield return Click("룬장비3");
            yield return null;
            yield return null;
            yield return ShootSizes("port-runes-empty-slot");
            Assert.That(Actions.Exists(a => a.title.StartsWith("룬칸")), Is.False, "착용하지 않은 부위");
            yield return Click("‹");
            Assert.That(Leaf, Is.EqualTo("Outfit"));

            Invoke("SaveGame");
            yield return ReopenAtSavedScreen();
            Assert.That(Run.Inventory[0].Sockets.Ids[0], Is.EqualTo(water.Id));
        }

        // 값이 가장 많이 붙은 착용 효과와 바꿔 끼우기의 미리보기.
        [UnityTest]
        public IEnumerator FullGearEffectsFit()
        {
            Voyage voyage = AtPort(500);
            for (int slot = 0; slot < RuneRules.GearSlots; slot++)
            {
                Worn(voyage, slot, 4, RuneRules.MaxGearSockets(slot));
                for (int i = 0; i < RuneRules.MaxGearSockets(slot); i++)
                {
                    Rune rune = voyage.Pouch.Gain((Element)((slot * 2 + i) % 5), 5, false);
                    Assert.That(voyage.SocketGear(slot, i, rune.Id), Is.EqualTo(RuneResult.Done));
                }
            }
            Rune last = voyage.Pouch.Gain(Element.Earth, 1, false);
            Assert.That(voyage.IsValid(), Is.True);
            Write("vSlot", 0);
            Show("Outfit");
            yield return Click("룬 장착");
            yield return Click("룬칸0");
            yield return Click("룬" + last.Id);
            yield return WaitForButton(t => t == "바꿔 끼우기");
            yield return ShootSizes("port-runes-max");
        }

        // 카빈의 스킬은 보호막이라 주 룬의 상태 이상이 없다.
        [Test]
        public void CarbineSaysShieldHasNoAilment()
        {
            int carbine = 12;
            while (new TurnWeapon(carbine).SkillAim != TurnAim.Support)
            {
                carbine++;
            }
            var bonus = new RuneWeaponBonus { Main = Element.Water };
            string line = (string)typeof(TurnVoyage).GetMethod("VSkillLine", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { carbine, bonus, true });
            Assert.That(line, Is.EqualTo("카빈 스킬은 보호막이라 상태 이상이 붙지 않아요."));
        }

        // 시작 배치. 컬렉션에서 기억한 룬이 출항할 때 1번 무기에 끼워진다.
        [UnityTest]
        public IEnumerator StartRunesAreRememberedAndSail()
        {
            Voyage voyage = AtPort(500);
            voyage.Registered[130] = true;
            Worn(voyage, RuneRules.ChestSlot, 4, 3);
            Rune water = voyage.Pouch.Gain(Element.Water, 3, false);
            Rune bolt = voyage.Pouch.Gain(Element.Lightning, 2, false);
            Write("vWeapon", 26);
            Show("Collection");
            yield return CheckTouch("CollectionRunes", "시작룬1");
            yield return Click("시작룬1");
            Assert.That(Read("vRuneHole"), Is.EqualTo(1), "누른 칸을 고른다");
            yield return Click("룬" + water.Id);
            yield return Click("끼우기");
            Assert.That(voyage.Pouch.Layout(2)[1], Is.EqualTo(water.Id));
            Assert.That(water.Place, Is.EqualTo(RunePlace.Storage), "기억만 하고 옮기지 않는다");
            yield return Click("룬" + water.Id);
            yield return Click("끼우기");
            Assert.That(voyage.Pouch.Layout(2)[0] == water.Id && voyage.Pouch.Layout(2)[1] == 0, Is.True, "쓰던 칸에서 옮긴다");
            yield return Click("룬" + bolt.Id);
            yield return Click("끼우기");
            Assert.That(voyage.Pouch.Layout(2)[1], Is.EqualTo(bolt.Id));
            yield return WaitForButton(t => t == "룬칸0");
            yield return ShootSizes("start-runes");

            Assert.That(voyage.SocketGear(0, 0, bolt.Id), Is.EqualTo(RuneResult.Done));
            yield return null;
            yield return null;
            yield return ShootSizes("start-runes-missing");
            yield return Click("‹");
            Assert.That(Leaf, Is.EqualTo("Collection"));
            yield return WaitForButton(t => t == "시작룬0");
            yield return ShootSizes("collection-runes");

            Invoke("SaveGame");
            yield return ReopenAtSavedScreen();
            Assert.That(Run.Start(77, 0, 26), Is.True);
            Assert.That(Run.Weapons[0].Sockets.Ids[0], Is.EqualTo(water.Id), "출항하면 끼워진다");
            SeeAllTips(Run);
            Assert.That(Run.SocketWeapon(0, 1, Run.Pouch.Gain(Element.Fire, 5, true).Id), Is.EqualTo(RuneResult.Done));
            Assert.That(Run.SocketWeapon(0, 2, Run.Pouch.Gain(Element.Wind, 5, true).Id), Is.EqualTo(RuneResult.Done));
            Run.Routes = new[] { StopKind.Normal };
            Assert.That(Run.Enter(0), Is.True);
            Invoke("BeginBattle");
            Show("Main");
            SetPopup("Weapon");
            Write("fightDetail", 0);
            yield return ShootSizes("fight-weapon-rune-t3");
        }

        // 원래 갖고 있던 룬은 구별되고, 버리기 전에 한 번 더 묻는다.
        [UnityTest]
        public IEnumerator DroppingOwnedRuneAsksFirst()
        {
            int wind = RuneRules.Code(Element.Wind, 2);
            Voyage voyage = AtRuneReward(new Product { Kind = ProductKind.Rune, Code = wind }, RunePouch.BagSpare - 2);
            Rune mine = Mine(voyage, Element.Fire, 5);
            Rune marked = voyage.Pouch.Gain(Element.Water, 4, true);
            marked.Marked = true;
            yield return Click("묶음0");
            yield return ShootSizes("reward-rune-pack");
            yield return Click("선택한 묶음 확정");
            yield return Click(RuneName(RuneRules.Code(Element.Fire, 5)));
            yield return WaitForButton(t => t == "교체 확정");
            yield return ShootSizes("claim-rune-mine");
            string model = JsonUtility.ToJson(voyage);
            Rect confirm = Press(t => t == "교체 확정");
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model), "묻기만 한다");
            yield return CheckTouch("RuneDropAsk", "버리기");
            yield return ShootSizes("rune-drop-ask");
            Assert.That(Actions.Find(a => a.title == "취소").area.Contains(confirm.center), Is.True, "연타는 취소다");
            AssertToastClearOfButtons();
            yield return Click("취소");
            Assert.That(JsonUtility.ToJson(voyage), Is.EqualTo(model));
            yield return Click("교체 확정");
            yield return Click("버리기");
            Assert.That(Run.Pouch.Find(mine.Id), Is.Null);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Map));
            yield return WaitForButton(t => t == "확인하고 항로로");
            yield return ShootSizes("payout-rune");
        }

        // R-AC12와 교체 안내. 새 무기의 칸 수, 바꿀 무기의 룬 수, 이전 장비의 룬.
        [UnityTest]
        public IEnumerator ClaimScreensShowSocketsAndRunes()
        {
            Voyage voyage = UseVoyage(true);
            SeeAllTips(voyage);
            Worn(voyage, RuneRules.ChestSlot, 4, 3);
            voyage.Registered[5] = true;
            while (voyage.Weapons.Count < 6)
            {
                voyage.Weapons.Add(new VoyageWeapon { Code = 1, Sockets = new RuneSockets(1) });
            }
            Rune first = Mine(voyage, Element.Water, 2);
            Rune second = Mine(voyage, Element.Fire, 2);
            Assert.That(voyage.SocketWeapon(0, 0, first.Id), Is.EqualTo(RuneResult.Done));
            Assert.That(voyage.SocketGear(0, 0, second.Id), Is.EqualTo(RuneResult.Done));
            voyage.Stock[0] = new Product { Kind = ProductKind.Weapon, Code = 15, WeaponSockets = 3, BasePrice = 10 };
            voyage.Stock[1] = new Product
            {
                Kind = ProductKind.Equipment, BasePrice = 10, Gear = new Outfit
                {
                    Slot = 0, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3], Sockets = new RuneSockets(3)
                }
            };
            Show("Main");
            yield return WaitForButton(t => t == "상품0");
            Assert.That(Call("VDescription", voyage.Stock[0]), Does.Contain("룬 칸 3"));
            Assert.That(Call("VDescription", voyage.Stock[1]), Does.Contain("룬 칸 3"));
            yield return ShootSizes("market-bag");
            Call("VOpenInfo", voyage.Stock[0], 0);
            yield return WaitForButton(t => t == "×");
            yield return ShootSizes("info-weapon-sockets");
            yield return Click("×");
            yield return Click("상품0");
            yield return WaitForButton(t => t == "교체0");
            yield return ShootSizes("claim-weapon-runes");
            yield return Click("구매 취소");
            yield return Click("상품1");
            yield return WaitForButton(t => t == "즉시 착용");
            yield return ShootSizes("claim-gear-runes");
        }
    }
}
