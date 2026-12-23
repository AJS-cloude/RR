using System.Collections.Generic;
using System.Collections;
using System.Reflection;
using System;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 아래는 계정·데이터 관리 검사다. 실제 SDK 대신 가짜 공급자를 쓴다.
        private sealed class FakeAccount : IAccountServices
        {
            public bool SignedIn { get; set; }
            public bool Succeed = true;
            public bool Hold;
            public bool HoldFetch;
            public bool Twice;
            public bool Throw;
            public string Server = "";
            public int Backups;
            public int Deletes;
            public readonly List<Action> Held = new();

            private void Reply(Action reply)
            {
                if (Throw)
                {
                    throw new InvalidOperationException("user@example.com token-1234");
                }
                if (Hold)
                {
                    Held.Add(reply);
                    return;
                }
                reply();
                if (Twice)
                {
                    reply();
                }
            }

            public void SignIn(Action<bool> completed) => Reply(() =>
            {
                SignedIn = Succeed;
                completed(Succeed);
            });

            public void SignOut(Action<bool> completed) => Reply(() =>
            {
                SignedIn = !Succeed;
                completed(Succeed);
            });

            public void Backup(string record, Action<bool> completed)
            {
                Backups++;
                if (Succeed)
                {
                    Server = record;
                }
                Reply(() => completed(Succeed));
            }

            public void Fetch(Action<bool, string> completed)
            {
                if (HoldFetch)
                {
                    Held.Add(() => completed(Succeed, Server));
                    return;
                }
                Reply(() => completed(Succeed, Server));
            }

            public void DeleteAccount(Action<bool> completed)
            {
                Deletes++;
                Reply(() => completed(Succeed));
            }
        }

        private static FakeAccount UseAccount(bool signedIn)
        {
            var account = new FakeAccount { SignedIn = signedIn };
            AccountServices.Provider = account;
            return account;
        }

        private static string LocalRecord() =>
            (string)typeof(TurnVoyage).GetMethod("VLocalRecord", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, null);

        private IEnumerator OpenCover()
        {
            SetCoverSeen(false);
            yield return LoadScene();
            Assert.That(Read("vCover"), Is.True);
        }

        private IEnumerator Click(string title)
        {
            yield return WaitForButton(t => t == title);
            Press(t => t == title);
        }

        private bool Has(string title) => Actions.Exists(a => a.title == title);

        private IEnumerator WaitForReload(TurnVoyage old)
        {
            float limit = Time.realtimeSinceStartup + 20;
            while (old != null)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(limit), "씬을 다시 열지 않음");
                yield return null;
            }
            runner = UnityEngine.Object.FindAnyObjectByType<TurnVoyage>();
            Assert.That(runner, Is.Not.Null);
        }

        // 서버에는 보석 500, 휴대폰에는 0인 서로 다른 기록을 만든다.
        private string SplitRecords()
        {
            Run.Coins = 500;
            Invoke("SaveGame");
            string server = LocalRecord();
            Run.Coins = 0;
            Invoke("SaveGame");
            return server;
        }

        [UnityTest]
        public IEnumerator CoverWithoutProviderKeepsServerFeaturesOff()
        {
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That((string)Read("toast"), Does.Contain("연결되지 않았습니다"));
            Assert.That(Read("vCover"), Is.True);
            Assert.That(Has("안내카드"), Is.False, "화면 전체 탭으로 시작하지 않는다");

            yield return Click("데이터 관리");
            yield return WaitForButton(t => t == "이 휴대폰 기록 삭제");
            Assert.That(Has("서버에 백업") || Has("서버에서 복원") || Has("계정 삭제"), Is.False);
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Read("vAccount").ToString(), Is.EqualTo("Cover"));
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(Read("vCover"), Is.True, "표지에서는 뒤로 가기에 반응하지 않는다");

            yield return Click("게스트로 시작");
            Assert.That(Read("vCover"), Is.False);
        }

        [UnityTest]
        public IEnumerator SignInBacksUpOnceWhenServerIsEmpty()
        {
            FakeAccount account = UseAccount(false);
            account.Twice = true;
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That(account.Backups, Is.EqualTo(1), "중복 응답은 한 번만 처리한다");
            Assert.That(account.Server, Is.EqualTo(LocalRecord()));
            yield return WaitForButton(t => t == "시작");
            Assert.That(Has("게스트로 시작"), Is.False);
        }

        [UnityTest]
        public IEnumerator LateReplyAfterStartingAsGuestIsIgnored()
        {
            FakeAccount account = UseAccount(false);
            account.Hold = true;
            yield return OpenCover();
            yield return Click("Google로 로그인");
            yield return Click("게스트로 시작");
            account.Hold = false;
            string stored = Stored();
            account.Held.ForEach(reply => reply());
            Assert.That(account.Backups, Is.EqualTo(0));
            Assert.That(Read("vAccount").ToString(), Is.EqualTo("Cover"));
            Assert.That(Read("vCover"), Is.False);
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator ServerRecordIsAppliedOnlyAfterTwoConfirmations()
        {
            FakeAccount account = UseAccount(true);
            account.Server = SplitRecords();
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return Click("서버 기록 적용");
            string stored = Stored();
            yield return Click("계속");
            Assert.That(Stored(), Is.EqualTo(stored), "첫 확인만으로는 바꾸지 않는다");
            Assert.That(account.Backups, Is.EqualTo(0));

            TurnVoyage old = runner;
            yield return Click("서버 기록 적용 확정");
            yield return WaitForReload(old);
            Assert.That(Run.Coins, Is.EqualTo(500));
            string kept = PlayerPrefs.GetString(testKey + "Before0") + PlayerPrefs.GetString(testKey + "Before1");
            Assert.That(kept, Does.Contain("\\\"Coins\\\":0,"), "덮기 전 기록을 남긴다");
        }

        [UnityTest]
        public IEnumerator InvalidServerRecordLeavesLocalRecord()
        {
            FakeAccount account = UseAccount(true);
            account.Server = "{broken";
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return WaitForButton(t => t == "휴대폰 기록 남기기");
            Assert.That(Has("서버 기록 적용"), Is.False);
            string stored = Stored();
            Invoke("VApplyServer");
            Assert.That(Stored(), Is.EqualTo(stored));
            Assert.That(PlayerPrefs.GetString(testKey + "Before0"), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ServerFightRecordRestoresTheSameBattle()
        {
            yield return SailAndSettle();
            Invoke("SaveGame");
            string server = LocalRecord();
            string fight = JsonUtility.ToJson(Battle);
            Call("FightSelect", 0);
            Invoke("SaveGame");

            FakeAccount account = UseAccount(true);
            account.Server = server;
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에서 복원");
            yield return Click("서버 기록 적용");
            yield return Click("계속");
            TurnVoyage old = runner;
            yield return Click("서버 기록 적용 확정");
            yield return WaitForReload(old);
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(Leaf, Is.EqualTo("Continue"));
            Assert.That(JsonUtility.ToJson(Battle), Is.EqualTo(fight));
        }

        [UnityTest]
        public IEnumerator DeletingRecordNeedsTwoStepsAndStartsFresh()
        {
            Run.Coins = 500;
            Invoke("SaveGame");
            PlayerPrefs.SetString(testKey + "Rejected", "damaged");
            yield return OpenCover();
            string stored = Stored();
            yield return Click("데이터 관리");
            yield return Click("이 휴대폰 기록 삭제");
            yield return Click("계속");
            yield return WaitForButton(t => t == "기록 삭제 확정");
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            yield return WaitForButton(t => t == "계속");
            Assert.That(Stored(), Is.EqualTo(stored), "뒤로 가면 한 단계 위이고 지우지 않는다");

            yield return Click("계속");
            TurnVoyage old = runner;
            yield return Click("기록 삭제 확정");
            yield return WaitForReload(old);
            Assert.That(Run.Coins, Is.EqualTo(0));
            Assert.That(Run.StarterRoll, Is.InRange(1, 5));
            Assert.That(Read("vCover"), Is.True);
            Assert.That(PlayerPrefs.HasKey(testKey + "Rejected"), Is.False);
        }

        [UnityTest]
        public IEnumerator DeletingAccountKeepsLocalRecord()
        {
            FakeAccount account = UseAccount(true);
            yield return OpenCover();
            string stored = Stored();
            yield return Click("데이터 관리");
            yield return Click("계정 삭제");
            yield return Click("계속");
            Assert.That(account.Deletes, Is.EqualTo(0));
            yield return Click("계정 삭제 확정");
            Assert.That(account.Deletes, Is.EqualTo(1));
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator DamagedRecordIsNeverBackedUp()
        {
            PlayerPrefs.SetString(testKey + "0", "damaged-0");
            PlayerPrefs.SetString(testKey + "1", "damaged-1");
            FakeAccount account = UseAccount(false);
            yield return OpenCover();
            string stored = Stored();
            yield return Click("Google로 로그인");
            yield return Click("데이터 관리");
            yield return WaitForButton(t => t == "로그아웃");
            Assert.That(Has("서버에 백업"), Is.False);
            Assert.That(account.Backups, Is.EqualTo(0));
            Assert.That(Stored(), Is.EqualTo(stored));
        }

        [UnityTest]
        public IEnumerator SigningInAgainAsksBeforeUploading()
        {
            FakeAccount account = UseAccount(false);
            yield return OpenCover();
            yield return Click("Google로 로그인");
            Assert.That(account.Backups, Is.EqualTo(1));
            yield return Click("데이터 관리");
            yield return Click("로그아웃");
            // 다른 계정은 서버가 비어 있다.
            account.Server = "";
            yield return Click("Google로 로그인");
            yield return WaitForButton(t => t == "휴대폰 기록 남기기");
            Assert.That(account.Backups, Is.EqualTo(1), "묻기 전에는 올리지 않는다");
            Assert.That(Has("서버 기록 적용"), Is.False);
        }

        [UnityTest]
        public IEnumerator ServerChangedDuringConfirmIsNotOverwritten()
        {
            FakeAccount account = UseAccount(true);
            account.Server = SplitRecords();
            yield return OpenCover();
            yield return Click("데이터 관리");
            yield return Click("서버에 백업");
            yield return Click("휴대폰 기록 남기기");
            yield return Click("계속");
            account.Server = "changed";
            yield return Click("서버에 올리기 확정");
            Assert.That(account.Backups, Is.EqualTo(0));
            Assert.That(account.Server, Is.EqualTo("changed"));
        }

        [UnityTest]
        public IEnumerator ProviderFailureLogsNoAccountText()
        {
            FakeAccount account = UseAccount(false);
            account.Throw = true;
            yield return OpenCover();
            string stored = Stored();
            LogAssert.Expect(LogType.Warning, "계정 요청 실패 InvalidOperationException");
            yield return Click("Google로 로그인");
            Assert.That((string)Read("toast"), Does.Contain("실패"));
            Assert.That(Read("vPending"), Is.EqualTo(0));
            Assert.That(Stored(), Is.EqualTo(stored));
        }
    }
}
