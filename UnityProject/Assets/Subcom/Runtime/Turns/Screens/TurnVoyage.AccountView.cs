using UnityEngine;

namespace Subcom.Turns
{
    // 데이터 관리 화면 그리기. 로그인과 백업 절차는 TurnVoyage.Account.cs에 있다.
    public sealed partial class TurnVoyage
    {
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
                VT(20, 1030, 560, 50, "처리 중입니다", 22, VMint);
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
            VB(24, 470, 552, 84, "휴대폰 기록 남기기", () => VAsk(AccountAct.KeepPhone), false,
                vPhoneUsable && SignedIn && vPending == 0);
            VRecordPanel(580, "서버 백업", vServerSummary);
            VB(24, 840, 552, 84, "서버 기록 적용", () => VAsk(AccountAct.ApplyServer), false,
                vServerUsable && SignedIn && vPending == 0);
            VB(24, 940, 552, 84, "나중에 선택", VAccountBack, false, true, VMute);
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
    }
}
