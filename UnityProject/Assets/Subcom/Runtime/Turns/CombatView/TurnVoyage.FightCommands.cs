using UnityEngine;

namespace Subcom.Turns
{
    // 전투 모델에 보내는 명령과 전투 시간 기록.
    public sealed partial class TurnVoyage
    {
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
            if (battle.Sealed[a] || battle.Sealed[b])
            {
                RefuseSealed();
                return;
            }
            if (battle.Swap(a, b))
            {
                fightSwaps++;
                CommitFightAction();
            }
            else
            {
                ClearFightTouch();
                ShowInvalidSwap();
            }
        }

        private void RefuseSealed()
        {
            ClearFightTouch();
            Chime(Sfx.Invalid);
            FightMessage("봉인된 칸의 타일은 움직일 수 없습니다");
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
            CountFightEvents();
            SaveGame();
            PlayFightEvents();
        }

        private void CountFightEvents()
        {
            foreach (TurnEvent step in battle.Events)
            {
                fightCancels += step.Kind == TurnEventKind.Cancel ? 1 : 0;
                fightFevers += step.Kind == TurnEventKind.FeverStart ? 1 : 0;
                // 사건의 피해량은 남은 HP를 넘을 수 있어 실제로 줄어든 양을 센다.
                fightLostHp += Mathf.Max(0, fightSeenHp - step.PlayerHp);
                fightSeenHp = step.PlayerHp;
            }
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
                $"difficulty={run.Difficulty} swaps={fightSwaps} enemyTurns={battle.EnemyTurns} lostHp={fightLostHp} maxHp={battle.MaxHp} fevers={fightFevers} " +
                $"cancels={fightCancels} relics={string.Join("/", run.Relics)} " +
                $"restored={(fightRestored ? 1 : 0)}");
        }
    }
}
