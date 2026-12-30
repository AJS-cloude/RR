using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom.Turns
{
    /// <summary>표지와 메인의 설정 창에서 여는 데이터 관리. 로그인, 서버 백업·복원, 기록·계정 삭제를 맡는다.</summary>
    public sealed partial class TurnVoyage
    {
        private enum AccountPage { Cover, Menu, Compare, Confirm }
        private enum AccountAct { ApplyServer, KeepPhone, DeleteRecord, DeleteAccount }
        private enum SyncReason { SignIn, Backup, Restore }

        // 정상 기록은 수십 KB다. 서버에서 온 지나치게 긴 문자열은 해석하지 않는다.
        private const int MaxRecordLength = 1_000_000;
        private const string NotLinked = "아직 연결되지 않았습니다";

        private AccountPage vAccount;
        // 메인의 설정에서 열었으면 뒤로 갈 때 표지가 아니라 메인으로 돌아간다.
        private bool vFromSettings;
        private AccountPage vCompareFrom;
        private AccountPage vConfirmFrom;
        private AccountAct vAct;
        private int vStep;
        private int vRequest;
        // 0이 아니면 응답을 기다리는 요청 번호다. 화면을 옮기면 버려 늦은 응답을 무시한다.
        private int vPending;
        private string vServerRecord = "";
        private string[] vPhoneSummary;
        private string[] vServerSummary;
        private bool vPhoneUsable;
        private bool vServerUsable;
        // 이 휴대폰에서 처음 로그인할 때만 빈 서버에 바로 올린다. 다음부터는 다른 계정일 수 있어 묻는다.
        private bool vFirstLink;
        // 저장을 바꾸고 씬을 다시 여는 동안 이전 상태가 새 기록을 덮어쓰지 않게 한다.
        private bool vFrozen;

        private static bool SignedIn => AccountServices.Provider?.SignedIn == true;

        private void VOpen(AccountPage page)
        {
            vAccount = page;
            vPending = 0;
            toastUntil = 0;
            vActions.Clear();
            vHeld = false;
            vTapLock = vClock + VTapGuard;
        }

        private void VOpenSettings()
        {
            vFromSettings = true;
            vCover = true;
            VOpen(AccountPage.Menu);
        }

        private void VAccountBack()
        {
            switch (vAccount)
            {
                case AccountPage.Menu:
                    if (vFromSettings)
                    {
                        VDismissCover();
                    }
                    else
                    {
                        VOpen(AccountPage.Cover);
                    }
                    break;
                case AccountPage.Compare:
                    VOpen(vCompareFrom);
                    break;
                case AccountPage.Confirm:
                    if (vStep > 1)
                    {
                        vStep = 1;
                        VOpen(AccountPage.Confirm);
                    }
                    else
                    {
                        VOpen(vConfirmFrom);
                    }
                    break;
            }
        }

        // 한 번에 한 요청만 보낸다. 공급자의 예외는 실패 응답과 같이 처리한다.
        private void VSend(Action<IAccountServices, int> send)
        {
            IAccountServices provider = AccountServices.Provider;
            if (provider == null)
            {
                Tell(NotLinked);
                return;
            }
            if (vPending != 0)
            {
                return;
            }
            int id = ++vRequest;
            vPending = id;
            try
            {
                send(provider, id);
            }
            catch (Exception ex)
            {
                // SDK 예외 문구에는 계정 정보가 섞일 수 있어 종류만 남긴다.
                Debug.LogWarning("계정 요청 실패 " + ex.GetType().Name);
                if (VTakeReply(id))
                {
                    Tell("요청에 실패했습니다");
                }
            }
        }

        // 중복되거나 늦게 온 응답, 화면이 없어진 뒤의 응답은 받지 않는다.
        private bool VTakeReply(int id)
        {
            if (this == null || id != vPending)
            {
                return false;
            }
            vPending = 0;
            return true;
        }

        private void VSignIn()
        {
            VSend((provider, id) => provider.SignIn(ok =>
            {
                if (!VTakeReply(id))
                {
                    return;
                }
                if (!ok)
                {
                    Tell("로그인하지 못했습니다");
                    return;
                }
                // 표시는 동기화가 끝난 뒤에 남긴다. 도중에 시작하면 다음 로그인도 첫 연결이다.
                vFirstLink = !PlayerPrefs.HasKey(VKey + "Linked");
                VSync(SyncReason.SignIn);
            }));
        }

        // 계정 식별값 없이 '서버 기록을 확인한 적이 있다'는 표시만 남긴다.
        private static void VMarkLinked()
        {
            PlayerPrefs.SetString(VKey + "Linked", "1");
            PlayerPrefs.Save();
        }

        private void VSignOut()
        {
            VSend((provider, id) => provider.SignOut(ok =>
            {
                if (VTakeReply(id))
                {
                    Tell(ok ? "로그아웃했습니다" : "로그아웃하지 못했습니다");
                }
            }));
        }

        // 백업·복원·로그인 모두 서버 기록을 먼저 확인해 다른 기록을 묻지 않고 덮지 않는다.
        private void VSync(SyncReason reason)
        {
            if (!SignedIn)
            {
                Tell("로그인해 주세요");
                return;
            }
            VSend((provider, id) => provider.Fetch((ok, record) =>
            {
                if (!VTakeReply(id))
                {
                    return;
                }
                if (!ok)
                {
                    Tell("서버 기록을 확인하지 못했습니다");
                    return;
                }
                VReview(reason, record ?? "");
            }));
        }

        private void VReview(SyncReason reason, string server)
        {
            if (VFromNewerApp(server))
            {
                Tell("새 버전의 기록입니다 · 앱을 업데이트해 주세요");
                return;
            }
            SaveGame();
            string phone = VLocalRecord();
            if (server.Length == 0)
            {
                if (reason == SyncReason.Restore)
                {
                    Tell("서버에 백업이 없습니다");
                }
                else if (reason == SyncReason.Backup || vFirstLink || vReadOnly)
                {
                    VUpload(phone);
                }
                else
                {
                    VShowCompare(phone, server);
                }
                return;
            }
            if (VSameRecord(phone, server))
            {
                VMarkLinked();
                Tell("휴대폰과 서버의 기록이 같습니다");
                return;
            }
            VShowCompare(phone, server);
        }

        private void VShowCompare(string phone, string server)
        {
            // 사용자에게 고르게 한 시점부터는 다른 계정의 빈 서버에 묻지 않고 올리지 않는다.
            VMarkLinked();
            vServerRecord = server;
            vPhoneUsable = !vReadOnly && phone.Length > 0;
            vServerUsable = VTryAccept(server, out _);
            vPhoneSummary = VSummary(phone);
            vServerSummary = server.Length == 0 ? new[] { "백업이 없습니다" } : VSummary(server);
            vCompareFrom = vAccount;
            VOpen(AccountPage.Compare);
        }

        // 확인하는 사이에 다른 기기가 서버를 바꿨으면 덮지 않고 다시 고르게 한다.
        private void VKeepPhone()
        {
            VSend((provider, id) => provider.Fetch((ok, record) =>
            {
                if (!VTakeReply(id))
                {
                    return;
                }
                if (!ok)
                {
                    Tell("서버 기록을 확인하지 못했습니다");
                }
                else if ((record ?? "") != vServerRecord)
                {
                    VReview(SyncReason.Backup, record ?? "");
                }
                else
                {
                    SaveGame();
                    VUpload(VLocalRecord());
                }
            }));
        }

        private void VUpload(string record)
        {
            // 손상된 저장을 보존하는 동안에는 서버에도 올리지 않는다.
            if (vReadOnly || record.Length == 0)
            {
                Tell("이 휴대폰의 기록을 백업할 수 없습니다");
                return;
            }
            VSend((provider, id) => provider.Backup(record, ok =>
            {
                if (!VTakeReply(id))
                {
                    return;
                }
                if (ok)
                {
                    VMarkLinked();
                }
                Tell(ok ? "서버에 백업했습니다" : "백업하지 못했습니다");
            }));
        }

        private void VAsk(AccountAct act)
        {
            vAct = act;
            vStep = 1;
            vConfirmFrom = vAccount;
            VOpen(AccountPage.Confirm);
        }

        private void VConfirm()
        {
            if (vStep < 2)
            {
                vStep = 2;
                VOpen(AccountPage.Confirm);
                return;
            }
            switch (vAct)
            {
                case AccountAct.ApplyServer:
                    VApplyServer();
                    break;
                case AccountAct.KeepPhone:
                    VOpen(AccountPage.Menu);
                    VKeepPhone();
                    break;
                case AccountAct.DeleteRecord:
                    VDeleteRecord();
                    break;
                case AccountAct.DeleteAccount:
                    VOpen(AccountPage.Menu);
                    VSend((provider, id) => provider.DeleteAccount(ok =>
                    {
                        if (VTakeReply(id))
                        {
                            Tell(ok ? "계정을 삭제했습니다" : "계정을 삭제하지 못했습니다");
                        }
                    }));
                    break;
            }
        }

        // 검증을 통과한 서버 기록만 새 저장 번호로 쓴다. 쓰기 전의 두 저장 칸은 한 부 남긴다.
        private void VApplyServer()
        {
            if (!SignedIn || !VTryAccept(vServerRecord, out Logbook log))
            {
                VOpen(AccountPage.Menu);
                Tell("서버 기록을 적용할 수 없습니다");
                return;
            }
            SaveGame();
            try
            {
                PlayerPrefs.SetString(VKey + "Before0", PlayerPrefs.GetString(VKey + "0"));
                PlayerPrefs.SetString(VKey + "Before1", PlayerPrefs.GetString(VKey + "1"));
                PlayerPrefs.Save();
                log.revision = generation + 1;
                PlayerPrefs.SetString(VKey + (log.revision % 2), JsonUtility.ToJson(log));
                PlayerPrefs.Save();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("서버 기록 적용 실패 " + ex.Message);
                VOpen(AccountPage.Menu);
                Tell("저장 실패 · 저장 공간을 확인해 주세요");
                return;
            }
            VReload();
        }

        private void VDeleteRecord()
        {
            // 삭제 도중 실패해도 재시도가 지운 기록을 다시 쓰지 않게 한다.
            vSavePending = false;
            foreach (string slot in new[] { "0", "1", "Before0", "Before1", "Rejected", "Format1", "Format2", "Linked" })
            {
                PlayerPrefs.DeleteKey(VKey + slot);
            }
            PlayerPrefs.Save();
            vCoverSeen = false;
            VReload();
        }

        // 앱을 다시 켠 것과 같은 경로로 읽어 진행 중인 항해와 전투를 맞춘다.
        private void VReload()
        {
            vFrozen = true;
            vPending = 0;
            vActions.Clear();
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private static string VLocalRecord()
        {
            string first = PlayerPrefs.GetString(VKey + "0");
            string second = PlayerPrefs.GetString(VKey + "1");
            bool a = VTryRead(first, out Logbook x, out _);
            bool b = VTryRead(second, out Logbook y, out _);
            if (a && (!b || x.revision > y.revision))
            {
                return first;
            }
            return b ? second : "";
        }

        // 저장 번호·시각·설정과 업데이트 안내 확인 여부를 뺀 항해와 전투가 같으면 같은 기록이다.
        private static bool VSameRecord(string left, string right) =>
            VTryRead(left, out Logbook x, out Voyage vx) && VTryRead(right, out Logbook y, out Voyage vy) &&
            // 저장 형식이 다르거나 안내를 확인한 쪽이 있으면 원문이 달라 바꾼 뒤의 항해를 비교한다.
            (x.format == y.format && x.route == y.route || VComparable(vx) == VComparable(vy)) &&
            (x.action ?? "") == (y.action ?? "");

        private static string VComparable(Voyage route)
        {
            route.UpdateNotice = false;
            route.UpdateRefund = 0;
            return JsonUtility.ToJson(route);
        }

        // 이 앱이 모르는 새 형식의 백업은 읽지도 덮지도 않는다.
        private static bool VFromNewerApp(string record)
        {
            if (record.Length == 0 || record.Length > MaxRecordLength)
            {
                return false;
            }
            try
            {
                return JsonUtility.FromJson<Logbook>(record)?.format > RecordFormat;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // 외부에서 온 기록은 저장 검증에 더해 전투 중이면 전투까지 맞아야 받는다.
        private static bool VTryAccept(string value, out Logbook log)
        {
            log = null;
            if (value.Length > MaxRecordLength || !VTryRead(value, out log, out Voyage route))
            {
                return false;
            }
            if (route.Phase != VoyagePhase.Fight)
            {
                return true;
            }
            try
            {
                return VBattleFits(JsonUtility.FromJson<TurnBattle>(log.action), route);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string[] VSummary(string record)
        {
            if (!VTryRead(record, out Logbook log, out Voyage route))
            {
                return new[] { "읽을 수 없는 기록입니다" };
            }
            string time = "저장 시각 없음";
            // 범위를 벗어난 값은 날짜로 바꿀 수 없다.
            if (log.savedAt > 0 && log.savedAt < 4102444800L)
            {
                time = DateTimeOffset.FromUnixTimeSeconds(log.savedAt).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
            string progress = route.TutorialDone ? "항구에서 대기" : "첫 항해 전";
            if (route.Active)
            {
                progress = $"항해 중 · {route.Floor}층";
            }
            int weapons = 0;
            for (int code = 0; code < 36; code++)
            {
                weapons += route.Owns(code) ? 1 : 0;
            }
            return new[]
            {
                time,
                progress,
                $"보석 {route.Coins}  ·  해금 난이도 {VDiff[Mathf.Clamp(route.UnlockedDifficulty, 0, 3)]}",
                $"등록 무기 {weapons}  ·  장비 {route.Inventory.Count}"
            };
        }
    }
}
