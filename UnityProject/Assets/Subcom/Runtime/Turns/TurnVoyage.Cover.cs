using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 표지는 앱을 켤 때 한 번만 보인다. 무기 체험에서 돌아오거나 씬을 다시 열 때는 건너뛴다.
        // 로그인과 데이터 관리의 진입점이다.
        private static bool vCoverSeen;
        private bool vCover;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCover() => vCoverSeen = false;

        private void VCover()
        {
            if (vAccount != AccountPage.Cover)
            {
                VAccountPages();
                return;
            }
            VPic(vRun.Cover, 0, 0, 600, 1200, ScaleMode.ScaleAndCrop);
            VC(0, 730, 600, 470, new Color(VInk.r, VInk.g, VInk.b, .86f));
            VPic(vRun.CoverCrest, 264, 666, 72, 72, ScaleMode.ScaleToFit, VGold);
            VPic(vRun.CoverTitle, 150, 760, 300, 77, ScaleMode.ScaleToFit, VWhite);
            VPic(vRun.CoverEnglishTitle, 205, 860, 190, 18, ScaleMode.ScaleToFit, VGold);
            VPic(vRun.CoverTagline, 202, 912, 196, 26, ScaleMode.ScaleToFit, VWhite);
            if (SignedIn)
            {
                VB(94, 1000, 412, 96, "시작", VDismissCover, true, true, null, 32);
            }
            else
            {
                VB(94, 962, 412, 76, "Google로 로그인", VSignIn, true, vPending == 0, null, 28);
                VB(94, 1048, 412, 76, "게스트로 시작", VDismissCover, false, true, VWhite, 28);
            }
            VB(174, 1134, 252, 58, "데이터 관리", () => VOpen(AccountPage.Menu), false, true, VMute, 22);
        }

        private Leaf vSettingsFrom;

        private void VShowSettings()
        {
            vSettingsFrom = leaf;
            Go(Leaf.Settings);
        }

        // 메인의 설정 창. 계정과 기록은 데이터 관리에서 다룬다.
        private void VSettings()
        {
            VHeader("설정", () => Go(vSettingsFrom), "");
            VB(60, 150, 480, 80, vSoundOff ? "효과음  꺼짐" : "효과음  켜짐", () => VSetSound(!vSoundOff, vVolume));
            VT(20, 260, 560, 40, "음량", 22, VMute);
            for (int i = 0; i < 4; i++)
            {
                int volume = 25 * (i + 1);
                VB(60 + i * 124, 310, 108, 80, $"{volume}%", () => VSetSound(vSoundOff, volume), vVolume == volume,
                    !vSoundOff);
            }
            VT(20, 420, 560, 40, "전투 배속", 22, VMute);
            for (int i = 1; i <= 3; i++)
            {
                int value = i;
                bool available = i < 3 || tripleUnlocked;
                VB(60 + (i - 1) * 167, 470, 146, 80, available ? $"×{i}" : "×3 잠금", () => SetFightSpeed(value),
                    speed == i, available);
            }
            VB(60, 600, 480, 80, fightCalm ? "동작 줄이기  켜짐" : "동작 줄이기  꺼짐", () =>
            {
                fightCalm = !fightCalm;
                SaveGame();
            });
            VB(60, 710, 480, 80, "안내 다시 보기", () =>
            {
                run.ResetTips();
                SaveGame();
                Tell("처음 안내를 다시 보여 드립니다");
            }, false, !vReadOnly);
            VB(60, 850, 480, 80, "데이터 관리", VOpenSettings);
        }

        private void VDismissCover()
        {
            vCover = false;
            vAccount = AccountPage.Cover;
            vFromSettings = false;
            // 로그인 응답을 기다리다 시작하면 늦은 응답을 버린다.
            vPending = 0;
            vCoverSeen = true;
            // 연타가 아래 화면의 버튼을 바로 누르지 않게 한다.
            vHeld = false;
            vTapLock = vClock + VTapGuard;
        }
    }
}
