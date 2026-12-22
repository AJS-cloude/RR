using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private enum FightPopup
        {
            None, Pause, Weapon, Enemy, Status, End, Fever, Potion
        }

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
            if (!paused && fightPopup == FightPopup.None)
            {
                fightClock += unscaledDt;
                fightMixedSpeed |= speed != fightInitialSpeed;
                if (FightAnimating)
                {
                    AdvanceFightMotion(unscaledDt);
                }
                else if (FightReady && !battle.FeverPrompt)
                {
                    fightIdle += unscaledDt;
                    fightPoseClock += unscaledDt;
                    fightInputSeconds += unscaledDt;
                    if (battle.InFever)
                    {
                        fightFeverInputSeconds += Mathf.Min(battle.FeverSeconds, unscaledDt);
                    }
                    // FEVER의 실제 조작 시간에는 퍼즐 가속과 배속을 적용하지 않는다.
                    if (battle.InFever && battle.Tick(unscaledDt))
                    {
                        CommitFightAction();
                    }
                }
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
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
            if (Input.GetMouseButtonDown(0))
            {
                fightIdle = 0;
                fightOrigin = Point();
                fightTracking = FightOverlay != FightPopup.None || FightReady || fightOrigin.y < 56;
                fightPressed = FightReady && !battle.FeverPrompt ? FightCell(fightOrigin) : -1;
            }
            if (fightTracking && Input.GetMouseButtonUp(0))
            {
                fightTracking = false;
                int from = fightPressed;
                fightPressed = -1;
                fightIdle = 0;
                Vector2 point = Point();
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
                    Chime(0);
                }
            }
        }

        private void HandleFightTap(Vector2 point)
        {
            if (FightOverlay == FightPopup.Fever && FightPauseRect.Contains(point))
            {
                paused = true;
                ClearFightTouch();
                return;
            }
            if (FightOverlay != FightPopup.None)
            {
                HandleFightDialog(point);
                return;
            }
            if (FightPauseRect.Contains(point))
            {
                paused = true;
                ClearFightTouch();
                Chime(0);
                return;
            }
            if (FightSpeedRect.Contains(point))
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
            if (point.y >= 304 && point.y < 358)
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

        private void SetFightSpeed(int value)
        {
            if (value == 3 && !tripleUnlocked)
            {
                return;
            }
            speed = value;
            Chime(0);
            SaveGame();
        }

        private void ShowFightDetails(FightPopup popup, int index = 0)
        {
            Chime(0);
            fightPopup = popup;
            fightDetail = index;
            ClearFightTouch();
        }

        private void FightSelect(int i)
        {
            if (FightReady && battle.Select(i))
            {
                Chime(0);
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
