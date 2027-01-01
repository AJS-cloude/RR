using UnityEngine;

namespace Subcom.Turns
{
    // 전투 밖 화면의 누르기, 뒤로 가기, 화면 전환 직후의 잠금.
    public sealed partial class TurnVoyage
    {
        private Vector2 vPressed;
        private float vScrollStart;
        private bool vHeld;

        // 뒤 화면을 가리는 창이 떠 있다. 창을 더하면 VBack의 닫기도 함께 더한다.
        private bool VPopupOpen => vInfo != null || vAskResume || vSwapAsk.HasValue ||
            vRuneAsk != RuneAsk.None || VNoticeOpen;

        private void VHandle()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                VPressBack();
                return;
            }
            VPointer(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Point());
        }

        private void VPointer(bool down, bool up, Vector2 p)
        {
            if (VTapLocked(down))
            {
                return;
            }
            // 표지나 정보 팝업, 첫 항해 안내가 덮은 동안에는 아래 화면의 지도·스크롤·무기 순서를 건드리지 않는다.
            bool covered = vCover || VPopupOpen || VGuideNow() is { Locks: true };
            bool map = !covered && leaf == Leaf.Main && run.Phase == VoyagePhase.Map;
            if (map && VMapGesture(p))
            {
                return;
            }
            bool scroll = !covered && (leaf == Leaf.Relics || leaf == Leaf.Locker || leaf == Leaf.Runes);
            if (scroll)
            {
                vScroll = Mathf.Max(0, vScroll - Input.mouseScrollDelta.y * 85);
            }
            if (down)
            {
                vPressed = p;
                vHeld = true;
                vScrollStart = vScroll;
                vMapDragCenter = vMapCenter;
                VBeginSlide();
            }
            if (!vHeld)
            {
                return;
            }
            if (VSlide(p, up))
            {
                return;
            }
            if (scroll && vPressed.y > 160 && vPressed.y < 1070)
            {
                vScroll = Mathf.Max(0, vScrollStart + vPressed.y - p.y);
            }
            if (map && VMapRect.Contains(vPressed) && (p - vPressed).sqrMagnitude > 30 * 30)
            {
                vMapCenter = vMapDragCenter - (p - vPressed) / vMapZoom;
                ClampMap();
            }
            if (!up)
            {
                return;
            }
            vHeld = false;
            VNoteTip();
            int src = VWeaponAt(vPressed);
            if (map && !vMapPreview &&
                src >= 0 && VWeaponAt(p) >= 0 && src != VWeaponAt(p))
            {
                VSwapWeapons(src, VWeaponAt(p));
                return;
            }
            if ((p - vPressed).sqrMagnitude > 30 * 30)
            {
                return;
            }
            for (int i = vActions.Count - 1; i >= 0; i--)
            {
                var item = vActions[i];
                if (item.area.Contains(p) && item.area.Contains(vPressed))
                {
                    Chime(Sfx.Tap);
                    item.invoke();
                    return;
                }
            }
        }

        // 터치와 같은 전환 직후 잠금을 적용한다. 연타는 한 단계만 이동한다.
        private void VPressBack()
        {
            // 표지 첫 화면은 뒤로 가기에 반응하지 않고, 데이터 관리에서는 한 단계 올라간다.
            if (vCover && vAccount == AccountPage.Cover)
            {
                return;
            }
            if (VTapLocked(true))
            {
                return;
            }
            Chime(Sfx.Back);
            if (vCover)
            {
                VAccountBack();
                return;
            }
            VNoteTip();
            VBack();
        }

        // 전투 밖 뒤로 가기는 화면의 뒤로·취소와 같은 동작만 한다. 확정·포기·분해·정산은 부르지 않는다.
        // 진행 버튼만 있는 화면(메인, 지급 결과, 정산 결과)은 반응하지 않는다.
        private void VBack()
        {
            // 확인밖에 없는 안내라 닫기가 곧 확인이다.
            if (VNoticeOpen)
            {
                VCloseNotice();
                return;
            }
            if (vInfo != null)
            {
                VCloseInfo();
                return;
            }
            if (vAskResume)
            {
                CloseResumeAsk();
                return;
            }
            if (vSwapAsk.HasValue)
            {
                VCloseSwapAsk();
                return;
            }
            if (vRuneAsk != RuneAsk.None)
            {
                VCloseRuneAsk();
                return;
            }
            switch (leaf)
            {
                case Leaf.Main:
                    if (run.Phase == VoyagePhase.Claim && run.Buying >= 0)
                    {
                        VDecline();
                    }
                    else if (run.Active)
                    {
                        Go(Leaf.Continue);
                    }
                    break;
                case Leaf.AfterFirst:
                case Leaf.ConfirmExit:
                    Go(Leaf.Continue);
                    break;
                case Leaf.Collection:
                case Leaf.Tutorial:
                case Leaf.Outfit:
                case Leaf.Relics:
                case Leaf.Supplies:
                case Leaf.ConfirmSail:
                case Leaf.SpecialEntry:
                case Leaf.PortShop:
                    Go();
                    break;
                case Leaf.ConfirmBuy:
                    Go(Leaf.PortShop);
                    break;
                case Leaf.Runes:
                    Go(vRuneFrom);
                    break;
                case Leaf.Settings:
                    Go(vSettingsFrom);
                    break;
                case Leaf.Difficulty:
                    Go(Leaf.Collection);
                    break;
                case Leaf.ConfirmGear:
                case Leaf.Locker:
                    Go(Leaf.Outfit);
                    break;
                case Leaf.Recycle:
                    Go(Leaf.Locker);
                    break;
                case Leaf.Ad:
                    VCompleteAd(run.PendingAd, false);
                    break;
                case Leaf.Continue:
                    // 중단한 전투는 버튼으로만 재개한다. 뒤로 연타가 FEVER 시간을 흘리지 않게 한다.
                    if (battle == null)
                    {
                        paused = false;
                        Go();
                    }
                    break;
            }
        }

        // 잠금 중에는 누르고 있던 입력을 버린다. pressed는 이번 프레임에 새로 눌렀는지를 받는다.
        // 새 누름은 다시 잠가 빠른 연타가 잠금이 풀리자마자 버튼을 누르지 않게 한다.
        private bool VTapLocked(bool pressed)
        {
            if (vClock >= vTapLock)
            {
                return false;
            }
            if (pressed)
            {
                vTapLock = vClock + VTapGuard;
            }
            vHeld = false;
            return true;
        }
    }
}
