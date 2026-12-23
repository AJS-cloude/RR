using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private enum FightPopup
        {
            None, Pause, Weapon, Enemy, Status, End, Fever, Potion
        }

        // 상태 띠. 탭과 호버 판정이 함께 쓴다.
        private static readonly Rect FightStatusRect = new(0, 304, 600, 54);

        private FightPopup fightPopup;
        private int fightDetail;
        private int fightChosen = -1;
        private int fightPressed = -1;
        private bool fightTracking;
        private Vector2 fightOrigin;
        private float fightIdle;
        private float fightClock;
        private bool fightCalm;
        private float fightInputSeconds;
        private float fightWeaponSeconds;
        private float fightEnemySeconds;
        private float fightFeverInputSeconds;
        private int fightInitialSpeed;
        private bool fightMixedSpeed;
        private bool fightRestored;

        private bool FightReady => !FightAnimating && !paused && !battle.Finished && fightPopup == FightPopup.None;
        // 무기·적 정보 창은 전투 시간을 멈추지 않는다. 창 아래의 교환·선택 잠금은 FightReady가 맡는다.
        private bool FightInfoOpen => fightPopup == FightPopup.Weapon || fightPopup == FightPopup.Enemy;
        private FightPopup FightOverlay
        {
            get
            {
                if (paused)
                {
                    return FightPopup.Pause;
                }
                if (battle.FeverPrompt && !FightAnimating)
                {
                    return FightPopup.Fever;
                }
                return fightPopup;
            }
        }

        private void ResetFightView()
        {
            ReleaseFightView();
            LoadFightArt();
            ResetFightMotion();
            fightClock = 0;
            fightIdle = 0;
            fightInputSeconds = 0;
            fightWeaponSeconds = 0;
            fightEnemySeconds = 0;
            fightFeverInputSeconds = 0;
            fightInitialSpeed = speed;
            fightMixedSpeed = false;
            fightRestored = false;
            fightPopup = FightPopup.None;
            fightDetail = 0;
            paused = false;
            ClearFightTouch();
        }

        private void ClearFightTouch()
        {
            fightTracking = false;
            fightPressed = -1;
            fightChosen = -1;
        }

        private void TickFight(float unscaledDt)
        {
            if (paused)
            {
                fightPressed = -1;
                fightChosen = -1;
            }
            if (!paused && (fightPopup == FightPopup.None || FightInfoOpen))
            {
                fightClock += unscaledDt;
                fightMixedSpeed |= speed != fightInitialSpeed;
                if (FightAnimating)
                {
                    AdvanceFightMotion(unscaledDt);
                }
                else if ((FightReady || (FightInfoOpen && !battle.Finished)) && !battle.FeverPrompt)
                {
                    // 정보를 읽는 시간은 힌트 대기로 세지 않는다.
                    if (!FightInfoOpen)
                    {
                        fightIdle += unscaledDt;
                    }
                    fightPoseClock += unscaledDt;
                    fightInputSeconds += unscaledDt;
                    if (battle.InFever)
                    {
                        fightFeverInputSeconds += Mathf.Min(battle.FeverSeconds, unscaledDt);
                    }
                    // FEVER의 실제 조작 시간에는 퍼즐 가속과 배속을 적용하지 않는다.
                    if (battle.InFever && battle.Tick(unscaledDt))
                    {
                        // 창이 남으면 이어지는 연출이 멈추므로 먼저 닫는다.
                        fightPopup = FightPopup.None;
                        CommitFightAction();
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Chime(Sfx.Back);
                if (FightOverlay == FightPopup.Fever)
                {
                    paused = true;
                    ClearFightTouch();
                }
                else
                {
                    paused = FightOverlay == FightPopup.None;
                    fightPopup = FightPopup.None;
                    ClearFightTouch();
                }
                return;
            }
            FightPointer(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Point());
        }

        private void FightPointer(bool down, bool up, Vector2 point)
        {
            // 재개 직후의 연타가 FEVER 확인창의 발동·턴 종료를 누르지 않게 누름 시작에서 버린다.
            if (down && !paused && battle.FeverPrompt && !FightPauseHit.Contains(point) &&
                !FightSpeedHit.Contains(point) && VTapLocked(true))
            {
                fightTracking = false;
                fightPressed = -1;
                return;
            }
            if (down)
            {
                fightIdle = 0;
                fightOrigin = point;
                fightTracking = FightOverlay != FightPopup.None || FightReady || fightOrigin.y < 56;
                fightPressed = FightReady && !battle.FeverPrompt ? FightCell(fightOrigin) : -1;
            }
            if (fightTracking && up)
            {
                fightTracking = false;
                int from = fightPressed;
                fightPressed = -1;
                fightIdle = 0;
                VNoteTip();
                if (from >= 0 && FightReady && !battle.FeverPrompt)
                {
                    FinishFightDrag(from, point);
                }
                else if ((point - fightOrigin).sqrMagnitude < 22 * 22)
                {
                    HandleFightTap(point);
                }
            }
        }

        private int FightCell(Vector2 point)
        {
            if (!FightBoardRect.Contains(point))
            {
                return -1;
            }
            Vector2 local = (point - FightBoardRect.position) * (battle.Size / 560f);
            // 오른쪽·아래 경계의 부동소수 오차가 다음 줄의 칸으로 넘어가지 않게 한다.
            int last = battle.Size - 1;
            return Mathf.Min(last, Mathf.FloorToInt(local.y)) * battle.Size + Mathf.Min(last, Mathf.FloorToInt(local.x));
        }

        private bool FightAdjacent(int a, int b)
        {
            int n = battle.Size;
            return a >= 0 && b >= 0 && b < n * n && Mathf.Abs(a % n - b % n) + Mathf.Abs(a / n - b / n) == 1;
        }

        private int DragDestination(int from, Vector2 point)
        {
            Vector2 delta = point - fightOrigin;
            if (from < 0 || delta.sqrMagnitude < 18 * 18)
            {
                return -1;
            }
            int to = from + (delta.y > 0 ? battle.Size : -battle.Size);
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                to = from + (delta.x > 0 ? 1 : -1);
            }
            return FightAdjacent(from, to) ? to : -1;
        }

        private void FinishFightDrag(int from, Vector2 point)
        {
            int to = DragDestination(from, point);
            if (to >= 0)
            {
                FightSwap(from, to);
            }
            else if (from == FightCell(point))
            {
                if (FightAdjacent(fightChosen, from))
                {
                    FightSwap(fightChosen, from);
                }
                else
                {
                    fightChosen = fightChosen == from ? -1 : from;
                    Chime(Sfx.Tap);
                }
            }
        }

        private void HandleFightTap(Vector2 point)
        {
            if (FightOverlay == FightPopup.Fever && FightPauseHit.Contains(point))
            {
                paused = true;
                ClearFightTouch();
                Chime(Sfx.Tap);
                return;
            }
            if (FightOverlay != FightPopup.None)
            {
                HandleFightDialog(point);
                return;
            }
            if (FightPauseHit.Contains(point))
            {
                paused = true;
                ClearFightTouch();
                Chime(Sfx.Tap);
                return;
            }
            if (FightSpeedHit.Contains(point))
            {
                SetFightSpeed(speed >= (tripleUnlocked ? 3 : 2) ? 1 : speed + 1);
                return;
            }
            if (!FightReady)
            {
                return;
            }
            for (int i = 0; i < battle.Enemies.Length; i++)
            {
                if (!battle.Enemies[i].Alive || !EnemyTouchRect(i).Contains(point))
                {
                    continue;
                }
                if (battle.Target == i || (EnemyTraitRect(i).Contains(point) && FightTrait(battle.Enemies[i]) != ""))
                {
                    ShowFightDetails(FightPopup.Enemy, i);
                }
                else
                {
                    FightSelect(i);
                }
                return;
            }
            point.y -= FightExtraHeight;
            if (FightStatusRect.Contains(point))
            {
                ShowFightDetails(FightPopup.Status);
            }
            else if (point.y >= 358 && point.y < 458)
            {
                int slot = Mathf.FloorToInt((point.x - 12) / 96);
                if (slot >= 0 && slot < battle.Weapons.Length)
                {
                    ShowFightDetails(FightPopup.Weapon, slot);
                }
            }
            else if (FightFeverRect.Contains(point) && battle.CanFever)
            {
                FightStartFever();
            }
            else if (FightShuffleRect.Contains(point) && battle.Shuffles > 0)
            {
                FightShuffle();
            }
            else if (FightEndRect.Contains(point) && battle.CanEnd)
            {
                ShowFightDetails(FightPopup.End);
            }
            else
            {
                for (int i = 0; i < battle.Potions.Length; i++)
                {
                    if (FightPotionRect(i).Contains(point) && battle.Potions[i] >= 0 && !battle.InFever)
                    {
                        ShowFightDetails(FightPopup.Potion, i);
                        return;
                    }
                }
            }
        }

        // 지금 누를 수 있는 영역. HandleFightTap·HandleFightDialog의 판정과 함께 바꾼다.
        private Rect? FightHoverArea(Vector2 point)
        {
            if (FightOverlay != FightPopup.None)
            {
                return FightDialogHover(point);
            }
            if (FightPauseHit.Contains(point))
            {
                return FightPauseHit;
            }
            if (FightSpeedHit.Contains(point))
            {
                return FightSpeedHit;
            }
            if (!FightReady)
            {
                return null;
            }
            if (!battle.FeverPrompt && FightBoardRect.Contains(point))
            {
                Rect cell = FightCellRect(FightCell(point));
                cell.position += FightBoardRect.position;
                return cell;
            }
            for (int i = 0; i < battle.Enemies.Length; i++)
            {
                if (battle.Enemies[i].Alive && EnemyTouchRect(i).Contains(point))
                {
                    return EnemyTouchRect(i);
                }
            }
            Rect? area = null;
            Vector2 local = point - new Vector2(0, FightExtraHeight);
            if (FightStatusRect.Contains(local))
            {
                area = FightStatusRect;
            }
            for (int i = 0; i < battle.Weapons.Length; i++)
            {
                var slot = new Rect(12 + i * 96, 358, 96, 100);
                if (slot.Contains(local))
                {
                    area = slot;
                }
            }
            if (FightFeverRect.Contains(local) && battle.CanFever)
            {
                area = FightFeverRect;
            }
            if (FightShuffleRect.Contains(local) && battle.Shuffles > 0)
            {
                area = FightShuffleRect;
            }
            if (FightEndRect.Contains(local) && battle.CanEnd)
            {
                area = FightEndRect;
            }
            for (int i = 0; i < battle.Potions.Length; i++)
            {
                if (FightPotionRect(i).Contains(local) && battle.Potions[i] >= 0 && !battle.InFever)
                {
                    area = FightPotionRect(i);
                }
            }
            if (area.HasValue)
            {
                Rect moved = area.Value;
                moved.y += FightExtraHeight;
                return moved;
            }
            return null;
        }

        private Rect? FightDialogHover(Vector2 point)
        {
            FightPopup popup = FightOverlay;
            if (popup == FightPopup.Pause)
            {
                for (int i = 1; i <= (tripleUnlocked ? 3 : 2); i++)
                {
                    if (FightRateRect(i).Contains(point))
                    {
                        return FightRateRect(i);
                    }
                }
                if (FightCalmRect.Contains(point))
                {
                    return FightCalmRect;
                }
                if (FightSuspendRect.Contains(point) && !battle.Finished)
                {
                    return FightSuspendRect;
                }
                if (FightDialogRight.Contains(point) && battle.Finished)
                {
                    return null;
                }
            }
            if (popup == FightPopup.Fever && FightPauseHit.Contains(point))
            {
                return FightPauseHit;
            }
            if (popup == FightPopup.Pause || popup == FightPopup.Fever || popup == FightPopup.End ||
                popup == FightPopup.Potion)
            {
                if (FightDialogLeft.Contains(point))
                {
                    return FightDialogLeft;
                }
                bool usable = popup != FightPopup.Potion || battle.CanUsePotion(fightDetail);
                return FightDialogRight.Contains(point) && usable ? FightDialogRight : (Rect?)null;
            }
            return FightDialogClose.Contains(point) ? FightDialogClose : (Rect?)null;
        }

        private void SetFightSpeed(int value)
        {
            if (value == 3 && !tripleUnlocked)
            {
                return;
            }
            speed = value;
            Chime(Sfx.Tap);
            SaveGame();
        }

        private void ShowFightDetails(FightPopup popup, int index = 0)
        {
            Chime(Sfx.Tap);
            fightPopup = popup;
            fightDetail = index;
            ClearFightTouch();
        }

        private void FightSelect(int i)
        {
            if (FightReady && battle.Select(i))
            {
                Chime(Sfx.Tap);
                SaveGame();
                fightIdle = 0;
            }
        }

        private void FightSwap(int a, int b)
        {
            if (!FightReady || battle.FeverPrompt || !FightAdjacent(a, b))
            {
                return;
            }
            if (battle.Swap(a, b))
            {
                CommitFightAction();
            }
            else
            {
                ClearFightTouch();
                ShowInvalidSwap();
            }
        }

        private void FightEndTurn()
        {
            if (FightReady && battle.EndTurn())
            {
                CommitFightAction();
            }
        }

        private void FightStartFever()
        {
            if (FightReady && battle.StartFever())
            {
                CommitFightAction();
            }
        }

        private void FightUsePotion(int i)
        {
            if (FightReady && battle.UsePotion(i))
            {
                CommitFightAction();
            }
        }

        private void FightShuffle()
        {
            if (FightReady && battle.Shuffle())
            {
                CommitFightAction();
            }
        }

        private void CommitFightAction()
        {
            ClearFightTouch();
            fightIdle = 0;
            SaveGame();
            PlayFightEvents();
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        [System.Diagnostics.Conditional("TURN_FLOW_REVIEW")]
        private void ReportFightTime()
        {
            string rate = fightMixedSpeed ? "mixed" : fightInitialSpeed.ToString();
            Debug.Log($"[TurnFight] floor={battle.Floor} kind={battle.Kind} speed={rate} slots={battle.Weapons.Length} " +
                $"active={fightClock:F3} input={fightInputSeconds:F3} weapons={fightWeaponSeconds:F3} " +
                $"enemy={fightEnemySeconds:F3} feverInput={fightFeverInputSeconds:F3} won={battle.Won} " +
                $"restored={(fightRestored ? 1 : 0)}");
        }
    }
}
