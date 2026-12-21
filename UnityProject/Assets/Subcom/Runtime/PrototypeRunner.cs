using System;
using System.Collections;
using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    /// <summary>Unity 수명과 실시간 퍼즐·전투 모델을 연결하는 씬 진입점입니다.</summary>
    public sealed partial class PrototypeRunner : MonoBehaviour
    {
        private const int MaxCascadeCount = 32;
        private const float SwapDuration = 0.16f;
        private const float ClearDuration = 0.14f;
        private const float FallDuration = 0.24f;
        private const float CombatEffectDuration = 0.18f;
        private PuzzleBoard puzzleBoard;
        private BattleModel battleModel;
        private bool isResolvingBoard;
        private bool confirmAbandon;
        private int selectedTileIndex = -1;
        private int pressedTileIndex = -1;
        private int swapFromIndex = -1;
        private int swapToIndex = -1;
        private int cascadeCount;
        private int hintFromIndex;
        private int hintToIndex;
        private int lastMatchIndex;
        private int lastAmmoAdded;
        private int lastBuffAdded;
        private Element lastBuffElement;
        private float lastMatchTime;
        private float lastPierceTime;
        private float lastGuardTime;
        private float lastStrikeTime;
        private string lastStrikeMessage;
        private bool firstCharge;
        private bool firstReshot;
        private bool lineAvailable;
        private bool squareAvailable;
        private Guid resolvingBattleId;
        private float animationProgress;
        private float hitEffectEndTime;
        private float speedMultiplier = 1;
        private Vector2 pointerDownPosition;
        private string statusMessage;
        private BoardAnimationPhase animationPhase;
        private readonly List<int> matchedTileIndices = new List<int>();
        private List<TileFall> tileFalls;

        public BattleModel Battle => battleModel;
        public PuzzleBoard Board => puzzleBoard;
        public bool IsResolvingBoard => isResolvingBoard;

        private enum BoardAnimationPhase
        {
            Idle,
            Swap,
            Return,
            Clear,
            Fall
        }

        private void OnEnable()
        {
            RestartGame();
        }

        private void OnApplicationQuit()
        {
            if (run != null && !run.Settled && !profile.CanResume)
            {
                profile.Settle(run);
                SaveProfile();
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            UnsubscribeFromModels();
            ResetBoardAnimation();
            ReleasePixel84Artwork();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                SetPaused(true);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SetPaused(true);
            }
        }

        private void Update()
        {
            if (page == Page.Spin && Time.unscaledTime >= spinEnd)
            {
                page = Page.Departure;
            }

            if (battleModel == null)
            {
                return;
            }

            float elapsed = Time.deltaTime;
            if (battleModel.Phase == BattlePhase.Countdown)
            {
                // 준비 시간에는 배속을 적용하지 않고 전투 시간과 연출도 진행하지 않습니다.
                float countdown = Mathf.Min(elapsed, battleModel.CountdownRemaining);
                battleModel.Tick(countdown);
                elapsed -= countdown;
                if (!battleModel.CanMatch || elapsed <= 0)
                {
                    return;
                }
            }

            elapsed *= speedMultiplier;
            if (page == Page.Battle && run != null && battleModel.CanMatch)
            {
                run.Seconds += elapsed;
                if (run.IsFirstBattle && !isResolvingBoard && motionTime >= 5f &&
                    hintFromIndex < 0 && battleModel.AcceptedMatches == 0 &&
                    puzzleBoard.TryFindMove(out hintFromIndex, out hintToIndex))
                {
                    ObserveVoyage("hint_auto");
                }
            }

            if (battleModel.CanMatch || ShowingFinalImpact)
            {
                AdvanceMotion(Mathf.Min(elapsed, .25f));
            }
            battleModel.Tick(elapsed);
        }

        private void UnsubscribeFromModels()
        {
            if (puzzleBoard != null)
            {
                puzzleBoard.LineCleared -= HandleTilesCleared;
            }

            if (battleModel != null)
            {
                battleModel.SlotFired -= HandleSlotFired;
                battleModel.SlotFired -= ObserveReshot;
                battleModel.PlayerHit -= HandlePlayerHit;
                battleModel.TraitUsed -= HandleTraitUsed;
                battleModel.StrikeResolved -= HandleStrikeResolved;
                battleModel.Ended -= HandleBattleEnded;
            }
        }

        public void RestartGame()
        {
            OpenHome();
            BindBattle(new PuzzleBoard(Environment.TickCount, 4, 4), TrialBattleFactory.Create());
        }

        private void BindBattle(PuzzleBoard board, BattleModel battle)
        {
            StopAllCoroutines();
            UnsubscribeFromModels();
            puzzleBoard = board;
            battleModel = battle;
            puzzleBoard.LineCleared += HandleTilesCleared;
            battleModel.SlotFired += HandleSlotFired;
            battleModel.SlotFired += ObserveReshot;
            battleModel.PlayerHit += HandlePlayerHit;
            battleModel.TraitUsed += HandleTraitUsed;
            battleModel.StrikeResolved += HandleStrikeResolved;
            battleModel.Ended += HandleBattleEnded;
            ResetBoardAnimation();
            hintFromIndex = hintToIndex = lastMatchIndex = -1;
            lastMatchTime = lastPierceTime = lastGuardTime = lastStrikeTime = -100;
            lastStrikeMessage = "";
            firstCharge = firstReshot = false;
            RefreshAvailableShapes();
            resolvingBattleId = Guid.Empty;
            confirmAbandon = false;
            speedMultiplier = 1;
            hitEffectEndTime = 0;
            ResetMotion();
            statusMessage = "Ready - press Start Battle";
        }

        public bool StartBattle()
        {
            selectedTileIndex = pressedTileIndex = -1;
            bool started = battleModel.StartWithCountdown();
            if (started)
            {
                page = Page.Battle;
                statusMessage = "Match tiles to reload and strengthen your weapon";
            }

            return started;
        }

        public void SetPaused(bool paused)
        {
            if (battleModel != null && battleModel.IsPaused != paused && !battleModel.IsFinished)
            {
                battleModel.SetPaused(paused);
                ObserveVoyage(paused ? "pause" : "unpause");
            }
            selectedTileIndex = pressedTileIndex = -1;
            confirmAbandon = false;
        }

        public bool TrySwapTiles(int sourceIndex, int targetIndex)
        {
            int width = puzzleBoard.Width;
            if (isResolvingBoard || !battleModel.CanMatch || sourceIndex < 0 || targetIndex < 0 || sourceIndex >= width * puzzleBoard.Rows || targetIndex >= width * puzzleBoard.Rows || Mathf.Abs(sourceIndex % width - targetIndex % width) + Mathf.Abs(sourceIndex / width - targetIndex / width) != 1)
            {
                return false;
            }

            StartCoroutine(SwapTilesAndResolve(sourceIndex, targetIndex));
            return true;
        }

        private void ResetBoardAnimation()
        {
            isResolvingBoard = false;
            animationPhase = BoardAnimationPhase.Idle;
            selectedTileIndex = pressedTileIndex = swapFromIndex = swapToIndex = -1;
            matchedTileIndices.Clear();
            tileFalls = null;
            cascadeCount = 0;
        }

        private void RefreshAvailableShapes()
        {
            puzzleBoard.FindAvailableShapes(out lineAvailable, out squareAvailable);
            if (battleModel.FirstBoss)
            {
                battleModel.SetStrikeShapeAvailable(lineAvailable || squareAvailable);
            }
        }

        private void HandleTilesCleared(TileClear clear)
        {
            Element element = ElementRules.FromTileColor(clear.Color);
            int before = battleModel.GetBuffPercent(element);
            int charges = battleModel.PierceCharges + battleModel.GuardCharges;
            if (!battleModel.ApplyMatch(resolvingBattleId, clear, out int ammoAdded))
            {
                return;
            }

            lastMatchTime = motionTime;
            lastAmmoAdded += ammoAdded;
            int buffAdded = battleModel.GetBuffPercent(element) - before;
            if (buffAdded > 0)
            {
                lastBuffAdded = lastBuffElement == element ? lastBuffAdded + buffAdded : buffAdded;
                lastBuffElement = element;
            }

            statusMessage = lastAmmoAdded > 0 ? $"총알 +{lastAmmoAdded}   ·   {clear.Count}개 매치" : "탄창 가득 참";
            if (!firstCharge && ammoAdded > 0)
            {
                firstCharge = true;
                ObserveVoyage($"first_charge added={ammoAdded}");
            }

            if (charges == 0 && battleModel.PierceCharges + battleModel.GuardCharges > 0)
            {
                ObserveVoyage($"first_trait shape={clear.Shape}");
            }
        }

        private void ObserveReshot(int slot, EnemyState target)
        {
            if (firstCharge && !firstReshot)
            {
                firstReshot = true;
                ObserveVoyage("first_shot_after_charge");
            }
        }

        private void HandleTraitUsed(WeaponKind kind)
        {
            if (kind == WeaponKind.Bow)
            {
                lastPierceTime = motionTime;
            }
            else
            {
                lastGuardTime = motionTime;
            }

            if (battleModel.PierceUses + battleModel.GuardUses == 1)
            {
                ObserveVoyage($"first_use weapon={kind}");
            }
        }

        private void HandleStrikeResolved(bool cancelled, bool blocked)
        {
            lastStrikeTime = motionTime;
            lastStrikeMessage = cancelled ? "강타 취소" : (blocked ? "강타 방어" : "강타 적중 · 피해 2배");
        }

        private void HandlePlayerHit()
        {
            hitEffectEndTime = motionTime + CombatEffectDuration;
        }

        private void HandleBattleEnded(BattlePhase result)
        {
            StopAllCoroutines();
            ResetBoardAnimation();
            puzzleBoard.Shuffle();
            if (run != null)
            {
                EndEncounter(result);
                return;
            }

            statusMessage = result == BattlePhase.Won ? "VICTORY - trial complete" : result.ToString().ToUpperInvariant() + " - press Restart";
        }

        private IEnumerator AnimateBoard(BoardAnimationPhase value, float seconds)
        {
            animationPhase = value;
            animationProgress = 0;
            while (animationProgress < 1 || battleModel.IsPaused)
            {
                if (!battleModel.IsPaused)
                {
                    animationProgress = Mathf.Min(1, animationProgress + Time.deltaTime * speedMultiplier / seconds);
                }

                yield return null;
            }
        }

        private IEnumerator SwapTilesAndResolve(int sourceIndex, int targetIndex)
        {
            isResolvingBoard = true;
            resolvingBattleId = battleModel.BattleId;
            selectedTileIndex = -1;
            swapFromIndex = sourceIndex;
            swapToIndex = targetIndex;
            yield return AnimateBoard(BoardAnimationPhase.Swap, SwapDuration);
            if (!puzzleBoard.TrySwap(sourceIndex % puzzleBoard.Width, sourceIndex / puzzleBoard.Width, targetIndex % puzzleBoard.Width, targetIndex / puzzleBoard.Width))
            {
                statusMessage = "같은 속성 3개를 잇거나 2×2로 모으세요";
                yield return AnimateBoard(BoardAnimationPhase.Return, SwapDuration);
            }
            else
            {
                if (battleModel.AcceptedMatches == 0)
                {
                    ObserveVoyage($"first_swap line={lineAvailable} square={squareAvailable}");
                }

                hintFromIndex = hintToIndex = -1;
                swapFromIndex = swapToIndex = -1;
                cascadeCount = 0;
                List<int> matches;
                while ((matches = puzzleBoard.FindMatches()).Count > 0 && cascadeCount < MaxCascadeCount)
                {
                    matchedTileIndices.Clear();
                    matchedTileIndices.AddRange(matches);
                    cascadeCount++;
                    yield return AnimateBoard(BoardAnimationPhase.Clear, ClearDuration);
                    if (battleModel.BattleId != resolvingBattleId || !battleModel.CanMatch)
                    {
                        yield break;
                    }

                    lastMatchIndex = matches[matches.Count / 2];
                    lastAmmoAdded = lastBuffAdded = 0;
                    puzzleBoard.ClearMatchLines();
                    tileFalls = puzzleBoard.CollapseAndRefill();
                    matchedTileIndices.Clear();
                    yield return AnimateBoard(BoardAnimationPhase.Fall, FallDuration);
                    tileFalls = null;
                }

                if (puzzleBoard.FindMatches().Count > 0 || !puzzleBoard.HasMove())
                {
                    puzzleBoard.Shuffle();
                    statusMessage = "보드를 다시 배치했습니다";
                }

                RefreshAvailableShapes();
            }

            swapFromIndex = swapToIndex = -1;
            animationPhase = BoardAnimationPhase.Idle;
            isResolvingBoard = false;
        }
    }
}
