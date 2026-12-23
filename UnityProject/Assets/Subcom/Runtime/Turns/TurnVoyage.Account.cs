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
            foreach (string slot in new[] { "0", "1", "Before0", "Before1", "Rejected", "Linked" })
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

        private void VAccountPages()
        {
            VPic(vRun.Lobby, 0, 100, 600, 1100, ScaleMode.ScaleAndCrop);
            VC(0, 100, 600, 1100, new Color(VInk.r, VInk.g, VInk.b, .82f));
            // 빈 note는 항해 중 '메뉴' 버튼이 그려지지 않게 한다.
            string title = vAccount == AccountPage.Compare ? "기록 선택" : "데이터 관리";
            if (vFromSettings && vAccount == AccountPage.Menu)
            {
                title = "설정  ·  데이터 관리";
            }
            VHeader(title, VAccountBack, "");
            switch (vAccount)
            {
                case AccountPage.Menu:
                    VAccountMenu();
                    break;
                case AccountPage.Compare:
                    VAccountCompare();
                    break;
                case AccountPage.Confirm:
                    VAccountConfirm();
                    break;
            }
            if (vPending != 0)
            {
                VT(20, 1020, 560, 50, "처리 중입니다", 22, VMint);
            }
        }

        private void VAccountMenu()
        {
            bool linked = AccountServices.Provider != null;
            bool signed = SignedIn;
            bool idle = vPending == 0;
            string state = !linked ? NotLinked : signed ? "Google 계정으로 로그인했습니다" : "게스트로 이용 중입니다";
            VT(20, 130, 560, 60, state, 25, VGold);
            VT(20, 190, 560, 50, "기록은 이 휴대폰에 저장합니다", 20, VMute);
            if (signed)
            {
                VB(60, 270, 480, 80, "로그아웃", VSignOut, false, idle);
            }
            else
            {
                VB(60, 270, 480, 80, "Google로 로그인", VSignIn, true, idle);
            }
            VB(60, 390, 480, 80, "서버에 백업", () => VSync(SyncReason.Backup), false, signed && idle && !vReadOnly);
            VB(60, 490, 480, 80, "서버에서 복원", () => VSync(SyncReason.Restore), false, signed && idle);
            VB(60, 690, 480, 80, "이 휴대폰 기록 삭제", () => VAsk(AccountAct.DeleteRecord), false, idle, VRed);
            VB(60, 790, 480, 80, "계정 삭제", () => VAsk(AccountAct.DeleteAccount), false, signed && idle, VRed);
        }

        private void VAccountCompare()
        {
            string title = vServerRecord.Length == 0 ? "이 휴대폰 기록을 서버에 올릴까요?" : "휴대폰과 서버의 기록이 다릅니다";
            VT(20, 130, 560, 60, title, 25, VGold);
            VRecordPanel(210, "이 휴대폰", vPhoneSummary);
            VB(60, 470, 480, 75, "휴대폰 기록 남기기", () => VAsk(AccountAct.KeepPhone), false,
                vPhoneUsable && SignedIn && vPending == 0);
            VRecordPanel(580, "서버 백업", vServerSummary);
            VB(60, 840, 480, 75, "서버 기록 적용", () => VAsk(AccountAct.ApplyServer), false,
                vServerUsable && SignedIn && vPending == 0);
            VB(60, 950, 480, 65, "나중에 선택", VAccountBack, false, true, VMute);
        }

        private void VRecordPanel(float y, string title, string[] rows)
        {
            VP(40, y, 520, 245, VInk, VLine);
            VT(55, y + 8, 490, 42, title, 26, VMint);
            for (int i = 0; i < rows.Length; i++)
            {
                VT(55, y + 56 + i * 36, 490, 34, rows[i], 21);
            }
        }

        // 첫 확인과 마지막 확인의 버튼 자리를 겹치지 않게 해 연타로 넘어가지 않게 한다.
        private void VAccountConfirm()
        {
            string[] text = vAct switch
            {
                AccountAct.ApplyServer => new[] { "서버 기록을 이 휴대폰에 적용합니다.", "지금 휴대폰의 기록은 바뀝니다." },
                AccountAct.KeepPhone => new[] { "휴대폰 기록을 서버에 올립니다.", "서버의 이전 백업은 사라집니다." },
                AccountAct.DeleteRecord => new[] { "이 휴대폰의 기록을 지우면 되돌릴 수 없습니다.", "서버 백업은 지우지 않습니다." },
                _ => new[] { "계정과 서버 백업을 삭제합니다.", "이 휴대폰의 기록은 남습니다." }
            };
            string final = vAct switch
            {
                AccountAct.ApplyServer => "서버 기록 적용 확정",
                AccountAct.KeepPhone => "서버에 올리기 확정",
                AccountAct.DeleteRecord => "기록 삭제 확정",
                _ => "계정 삭제 확정"
            };
            VT(20, 260, 560, 60, vStep == 1 ? "확인 1 / 2" : "마지막 확인 2 / 2", 30, VRed);
            VT(20, 370, 560, 50, text[0], 23);
            VT(20, 425, 560, 50, text[1], 23);
            if (vStep == 1)
            {
                VB(60, 610, 480, 80, "계속", VConfirm, false, true, VRed);
            }
            else
            {
                VB(60, 760, 480, 80, final, VConfirm, false, true, VRed);
            }
            VB(60, 910, 480, 80, "취소", () => VOpen(vConfirmFrom), true);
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

        // 저장 번호·시각·설정을 뺀 항해와 전투가 같으면 같은 기록이다.
        private static bool VSameRecord(string left, string right) =>
            VTryRead(left, out Logbook x, out _) && VTryRead(right, out Logbook y, out _) &&
            x.route == y.route && (x.action ?? "") == (y.action ?? "");

        // 외부에서 온 기록은 저장 검증에 더해 전투 중이면 전투까지 맞아야 받는다.
        private static bool VTryAccept(string value, out Logbook log)
        {
            if (!VTryRead(value, out log, out Voyage route))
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
            int weapons = Array.FindAll(route.Registered, known => known).Length;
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
