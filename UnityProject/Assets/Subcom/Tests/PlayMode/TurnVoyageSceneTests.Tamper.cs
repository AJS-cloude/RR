using System;
using System.Collections;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // 업데이트로 바뀐 값과 변조한 저장이 정상 기록을 잠그거나 넘침을 일으키지 않는지 본다.
    public sealed partial class TurnVoyageSceneTests
    {
        private void SaveBothSlots()
        {
            Invoke("SaveGame");
            Invoke("SaveGame");
        }

        [UnityTest]
        public IEnumerator LoweredMaxHpDoesNotLockTheRecord()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Coins = 321;
            voyage.Registered[60] = true;
            voyage.Hp = voyage.MaxHp + 40;
            SaveBothSlots();
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(Run.Coins, Is.EqualTo(321));
            Assert.That(Run.Registered[60], Is.True);
            Assert.That(Run.Hp, Is.EqualTo(Run.MaxHp));
        }

        [UnityTest]
        public IEnumerator SocketedRuneReachesTheSavedFight()
        {
            var voyage = new Voyage { TutorialDone = true };
            Rune rune = voyage.Pouch.Gain(Subcom.Realtime.Element.Water, 1, false);
            Assert.That(voyage.SetStartRune(2, 0, rune.Id) && voyage.Start(77), Is.True);
            Write("run", voyage);
            Assert.That(voyage.Enter(0), Is.True);
            Invoke("BeginBattle");
            runner.enabled = false;
            SaveBothSlots();

            yield return LoadScene();

            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(Run.Pouch.Find(rune.Id).Place, Is.EqualTo(RunePlace.Weapon));
            Assert.That(Battle.Weapons[0].Main, Is.EqualTo(Subcom.Realtime.Element.Water));
            Assert.That(Battle.Weapons[0].Extra[(int)Subcom.Realtime.Element.Water], Is.EqualTo(6));
        }

        [UnityTest]
        public IEnumerator HugeWealthIsCappedAndHugeFloorIsRejected()
        {
            Voyage voyage = UseVoyage(false);
            voyage.Coins = int.MaxValue;
            voyage.Gold = int.MaxValue;
            voyage.Materials = int.MaxValue;
            voyage.Shards[0] = int.MaxValue;
            SaveBothSlots();
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(new[] { Run.Coins, Run.Gold, Run.Materials, Run.Shards[0] },
                Is.All.EqualTo(Voyage.WealthLimit));

            Run.Floor = Run.Reached = Run.CompletedFloor = int.MaxValue;
            SaveBothSlots();
            string stored = Stored();
            yield return LoadScene();
            Assert.That(Read("vReadOnly"), Is.True);
            Assert.That(Stored(), Is.EqualTo(stored), "읽지 못한 원문은 덮지 않는다");
        }

        [UnityTest]
        public IEnumerator FightThatDoesNotMatchVoyageReturnsToMap()
        {
            foreach (string part in new[] { "weapon", "potions", "kind" })
            {
                var voyage = new Voyage { TutorialDone = true, Coins = 77 };
                Assert.That(voyage.Start(77), Is.True);
                Write("run", voyage);
                voyage.Routes = new[] { StopKind.Normal };
                Assert.That(voyage.Enter(0), Is.True);
                Call("BeginBattle");
                switch (part)
                {
                    case "weapon": Battle.Weapons[0].Code = 14; break;
                    case "potions": Battle.Potions = new[] { -1, -1, -1, -1 }; break;
                    default: Battle.Kind = TurnFight.Elite; break;
                }
                runner.enabled = false;
                SaveBothSlots();
                yield return LoadScene();
                Assert.That(Battle, Is.Null, part);
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Map), part);
                Assert.That(Run.Coins, Is.EqualTo(77), part);
                Assert.That(Read("vReadOnly"), Is.False, part);
            }
        }

        [UnityTest]
        public IEnumerator BackupFromNewerAppIsNeverOverwritten()
        {
            FakeAccount account = UseAccount(true);
            Invoke("SaveGame");
            account.Server = LocalRecord().Replace("\"format\":3", "\"format\":4");
            Assert.That(account.Server, Does.Contain("\"format\":4"));
            yield return OpenCover();
            yield return Click("데이터 관리");
            foreach (string button in new[] { "서버에 백업", "서버에서 복원" })
            {
                yield return Click(button);
                yield return null;
                Assert.That(account.Backups, Is.Zero, button);
                Assert.That(Has("휴대폰 기록 남기기"), Is.False, button);
                Assert.That(Has("서버 기록 적용"), Is.False, button);
                Assert.That(Read("toast"), Does.Contain("업데이트"), button);
            }
        }

        [UnityTest]
        public IEnumerator OversizedServerRecordIsNotApplied()
        {
            FakeAccount account = UseAccount(true);
            account.Server = SplitRecords() + new string(' ', 1_000_000);
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return WaitForButton(t => t == "휴대폰 기록 남기기");
            Assert.That(Has("서버 기록 적용"), Is.False);
        }
    }
}
