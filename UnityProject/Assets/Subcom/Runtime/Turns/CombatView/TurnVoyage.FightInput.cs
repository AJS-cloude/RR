using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private enum FightPopup
        {
            None, Pause, Weapon, Enemy, Status, End, Fever, Potion, Help
        }

        // 상태 띠. 탭과 호버 판정이 함께 쓴다.
        private static readonly Rect FightStatusRect = new(0, 316, 248, 92);
        // 마지막으로 그린 1회 안내 띠. 화면 좌표이며 안내가 없으면 null이다.
        private Rect? fightTipStrip;

        // 띠가 가린 무기·버튼은 눌리지 않는다. 띠를 누르면 읽은 것으로만 친다.
        private bool FightTipCovers(Vector2 point) => fightTipStrip is Rect strip && strip.Contains(point) &&
            FightOverlay == FightPopup.None && FightTip().HasValue;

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
        // 밸런스 기록용. 이어한 전투는 다시 연 뒤의 값만 센다(restored=1).
        private int fightSwaps;
        private int fightCancels;
        private int fightLostHp;
        private int fightSeenHp;
        private int fightFevers;

        private bool FightReady => !FightAnimating && !paused && !battle.Finished && fightPopup == FightPopup.None;
        // 무기·적·룬 도움말 창은 전투 시간을 멈추지 않는다. 창 아래의 교환·선택 잠금은 FightReady가 맡는다.
        private bool FightInfoOpen => fightPopup == FightPopup.Weapon || fightPopup == FightPopup.Enemy ||
            fightPopup == FightPopup.Help;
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
            fightTipStrip = null;
            fightInitialSpeed = speed;
            fightMixedSpeed = false;
            fightRestored = false;
            fightPopup = FightPopup.None;
            fightDetail = 0;
            ResetFightLessons();
            fightAutoShuffled = false;
            fightSwaps = 0;
            fightCancels = 0;
            fightLostHp = 0;
            fightSeenHp = battle?.Hp ?? 0;
            fightFevers = 0;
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
            if (Input.GetMouseButton(0))
            {
                TickFightHold(unscaledDt, Point());
            }
            FightPointer(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Point());
        }

        private void FightPointer(bool down, bool up, Vector2 point)
        {
            // 재개 직후의 연타가 FEVER 확인창의 발동·턴 종료나, 일시정지로 연 훈련의 건너뛰기를
            // 누르지 않게 누름 시작에서 버린다.
            if (down && (paused ? battle.Training : battle.FeverPrompt) && !FightPauseHit.Contains(point) &&
                !FightSpeedHit.Contains(point) && VTapLocked(true))
            {
                fightTracking = false;
                fightPressed = -1;
                return;
            }
            if (down && FightLessonBlocks(point))
            {
                ClearFightTouch();
                return;
            }
            if (down)
            {
                fightIdle = 0;
                fightOrigin = point;
                fightHold = 0;
                fightTracking = FightOverlay != FightPopup.None || FightReady || fightOrigin.y < 56;
                fightPressed = FightReady && !battle.FeverPrompt ? FightCell(fightOrigin) : -1;
            }
            if (fightTracking && up)
            {
                fightTracking = false;
                int from = fightPressed;
                fightPressed = -1;
                fightIdle = 0;
                // 본 것으로 저장하면 판정이 바뀌므로 먼저 확인한다.
                bool onTip = FightTipCovers(fightOrigin);
                VNoteTip();
                if (onTip)
                {
                    return;
                }
                if (from >= 0 && FightReady && !battle.FeverPrompt)
                {
                    FinishFightDrag(from, point);
                }
                else if ((point - fightOrigin).sqrMagnitude < 22 * 22 && !HandleFightLesson(point))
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
            Vector2 local = (point - FightBoardRect.position) * (battle.Size / FightBoardSize);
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
            if (to >= 0 && FightLessonBlocksSwap(from, to))
            {
                return;
            }
            if (to >= 0)
            {
                FightSwap(from, to);
            }
            else if (from == FightCell(point))
            {
                if (battle.Sealed[from])
                {
                    RefuseSealed();
                }
                else if (FightAdjacent(fightChosen, from))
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
            if (FightHelpHit.Contains(point))
            {
                ShowFightDetails(FightPopup.Help);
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
            Vector2 upper = point - new Vector2(0, FightUpperShift);
            point.y -= FightExtraHeight;
            if (FightStatusRect.Contains(upper))
            {
                ShowFightDetails(FightPopup.Status);
                return;
            }
            for (int i = 0; i < battle.Weapons.Length; i++)
            {
                if (FightWeaponRect(i).Contains(upper))
                {
                    ShowFightDetails(FightPopup.Weapon, i);
                    return;
                }
            }
            if (FightFeverRect.Contains(upper) && battle.CanFever)
            {
                FightStartFever();
            }
            else if (FightShuffleRect.Contains(upper) && battle.Shuffles > 0)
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
    }
}
