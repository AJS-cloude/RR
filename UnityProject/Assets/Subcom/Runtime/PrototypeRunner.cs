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
        private long rewardSequence;
        private Guid resolvingBattleId;
        private float animationProgress;
        private float shotEffectEndTime;
        private float hitEffectEndTime;
        private float shotTargetDistance;
        private float speedMultiplier = 1;
        private Element shotElement;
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

            if (page == Page.Battle && run != null && battleModel.CanMatch)
            {
                run.Seconds += Time.deltaTime * speedMultiplier;
            }

            battleModel?.Tick(Time.deltaTime * speedMultiplier);
        }

        private void UnsubscribeFromModels()
        {
            if (puzzleBoard != null)
            {
                puzzleBoard.LineCleared -= HandleTilesCleared;
            }

            if (battleModel != null)
            {
                battleModel.ShotFired -= HandleShotFired;
                battleModel.PlayerHit -= HandlePlayerHit;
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
            battleModel.ShotFired += HandleShotFired;
            battleModel.PlayerHit += HandlePlayerHit;
            battleModel.Ended += HandleBattleEnded;
            ResetBoardAnimation();
            rewardSequence = 0;
            resolvingBattleId = Guid.Empty;
            confirmAbandon = false;
            speedMultiplier = 1;
            shotEffectEndTime = hitEffectEndTime = 0;
            statusMessage = "Ready - press Start Battle";
        }

        public bool StartBattle()
        {
            selectedTileIndex = pressedTileIndex = -1;
            bool started = battleModel.Start();
            if (started)
            {
                page = Page.Battle;
                statusMessage = "Match tiles to reload and strengthen your weapon";
            }

            return started;
        }

        public void SetPaused(bool paused)
        {
            battleModel?.SetPaused(paused);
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

        private void HandleTilesCleared(TileClear clear)
        {
            if (battleModel.ApplyMatch(resolvingBattleId, rewardSequence++, clear.Color, clear.Count, out int ammoAdded))
            {
                statusMessage = $"총알 +{ammoAdded}   ·   {clear.Count}개 매치";
            }
            else
            {
                statusMessage = "보상 미적용 · 6개 이상 또는 종료된 전투";
            }
        }

        private void HandleShotFired(EnemyState target, Element element, float damage)
        {
            shotElement = element;
            shotTargetDistance = target.Distance;
            shotEffectEndTime = Time.time + CombatEffectDuration;
        }

        private void HandlePlayerHit()
        {
            hitEffectEndTime = Time.time + CombatEffectDuration;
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
            }

            swapFromIndex = swapToIndex = -1;
            animationPhase = BoardAnimationPhase.Idle;
            isResolvingBoard = false;
        }
    }
}
