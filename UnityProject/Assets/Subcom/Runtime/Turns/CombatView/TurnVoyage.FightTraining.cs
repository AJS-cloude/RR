using System;
using UnityEngine;

namespace Subcom.Turns
{
    // 훈련 섬: 첫 항해 전의 연습 전투. 정산·기록을 하지 않고, 끝내거나 건너뛰면 출항 준비로 간다.
    // 도중의 상태는 항해의 전투와 다른 칸에 저장해 이어 한다.
    public sealed partial class TurnVoyage
    {
        // 판과 함께, 화면에서만 기억하는 확인 단계도 남긴다.
        [Serializable]
        private sealed class DrillRecord
        {
            public string fight;
            public bool intentSeen;
            public bool runesSeen;
            public bool endSeen;
        }

        // 이어 할 훈련. 없으면 빈 문자열이며 SaveGame이 그대로 옮겨 쓴다.
        private string vDrill = "";

        private bool TrainingSaved => run.NeedsTraining && vDrill.Length > 0;

        // 이어 할지 묻는 창. 화면을 옮기면 닫힌다.
        private bool vAskResume;

        private void StartFirstVoyage()
        {
            if (!run.NeedsTraining)
            {
                Go(Leaf.Tutorial);
                return;
            }
            if (TrainingSaved)
            {
                vAskResume = true;
                VDropInput();
                return;
            }
            BeginTraining();
        }

        private void CloseResumeAsk()
        {
            vAskResume = false;
            VDropInput();
        }

        // 뒤 화면을 그린 다음에 호출한다. 여기서 등록한 동작만 누를 수 있고, 뒤에 등록한 것이 먼저 눌린다.
        private void VDrawResumeAsk()
        {
            if (!vAskResume)
            {
                return;
            }
            VC(0, 0, 600, 1200, new Color(0, 0, 0, .78f));
            vActions.Clear();
            VLink(0, 0, 600, 1200, "창밖", CloseResumeAsk);
            VP(40, 420, 520, 380, VSlate, VGold);
            VLink(40, 420, 520, 380, "창안", () => { });
            VT(60, 444, 480, 60, "하던 훈련이 있어요", 32, VGold);
            VT(60, 510, 480, 50, "건너뛰면 훈련은 다시 나오지 않습니다.", 21, VMute);
            VB(70, 584, 460, 88, "이어하기", BeginTraining, true, true, null, 30);
            VB(70, 688, 460, 84, "건너뛰기", FinishTraining, false, true, null, 26);
        }

        private void BeginTraining()
        {
            Go();
            TurnBattle saved = ReadDrill(out DrillRecord record);
            battle = saved ?? TurnBattle.CreateTraining(run.StarterElement, run.MaxHp);
            carriedRevives = 0;
            ResetFightView();
            if (saved != null)
            {
                fightIntentSeen = record.intentSeen;
                fightRunesSeen = record.runesSeen;
                fightEndSeen = record.endSeen;
                // 남은 FEVER 시간은 '계속하기'를 누른 뒤에 흐른다.
                paused = battle.InFever;
            }
        }

        private void KeepDrill() => vDrill = JsonUtility.ToJson(new DrillRecord
        {
            fight = JsonUtility.ToJson(battle),
            intentSeen = fightIntentSeen,
            runesSeen = fightRunesSeen,
            endSeen = fightEndSeen
        });

        // 손상됐거나 지금의 기록과 맞지 않으면 null이며 훈련을 처음부터 한다.
        private TurnBattle ReadDrill(out DrillRecord record)
        {
            record = null;
            if (vDrill.Length == 0)
            {
                return null;
            }
            try
            {
                record = JsonUtility.FromJson<DrillRecord>(vDrill);
                var fight = JsonUtility.FromJson<TurnBattle>(record.fight);
                bool fits = fight != null && fight.Training && fight.Kind == TurnFight.Normal &&
                    fight.Floor == 1 && fight.Difficulty == 0 && fight.IsValid() && fight.Potions.Length == 3 &&
                    fight.Weapons.Length == 1 && fight.Weapons[0].Code == 2 &&
                    fight.Weapons[0].Element == run.StarterElement;
                return fits ? fight : null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("훈련 기록 생략 " + ex.Message);
                return null;
            }
        }

        private void RestoreDrill(string saved)
        {
            vDrill = run.NeedsTraining ? saved ?? "" : "";
            TurnBattle fight = ReadDrill(out _);
            if (fight == null)
            {
                vDrill = "";
            }
            else if (fight.Won)
            {
                // 승리 연출 중에 닫았다.
                run.Trained = true;
                vDrill = "";
                SaveGame();
            }
        }

        private void FinishTraining()
        {
            battle = null;
            paused = false;
            vDrill = "";
            run.Trained = true;
            Go(Leaf.Tutorial);
            SaveGame();
        }

        // 마치지 않고 항구로 나간다. 다음에 누르면 하던 곳에서 이어 한다.
        private void LeaveTraining()
        {
            KeepDrill();
            battle = null;
            paused = false;
            Go();
            SaveGame();
        }
    }
}
