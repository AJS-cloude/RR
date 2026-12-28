using Subcom.Realtime;

namespace Subcom.Turns
{
    // 첫 항해 전의 훈련 섬 전투. 저장하지 않고 결과를 항해에 옮기지 않는다.
    // 안내 전투와 같은 판과 적을 쓰되, 지지 않고 마지막에 FEVER를 한 번 체험한다.
    public sealed partial class TurnBattle
    {
        public bool Training;

        public static TurnBattle CreateTraining(Element element, int maxHp)
        {
            TurnBattle b = Create(1, 0, 1, TurnFight.Normal, maxHp, maxHp,
                new[] { new TurnWeapon(2, element, 0, false) }, new[] { -1, -1, -1 }, 0, true);
            b.Training = true;
            return b;
        }

        // 조작 안내가 끝난 뒤 내 차례에 게이지를 채워 준다. 시간은 버튼을 눌러야 흐른다.
        private void ArmTrainingFever()
        {
            if (Training && TutorialStep == 3 && !InFever && Fever < 150)
            {
                Fever = 150;
                Emit(TurnEventKind.FeverFull, "FEVER 충전", 150);
            }
        }

        // 쌓은 공격이 있는 일괄 공격에서 남은 적을 모두 쓰러뜨려 체험이 여기서 끝나게 한다.
        private void FinishTraining()
        {
            for (int i = 0; Training && i < Enemies.Length; i++)
            {
                if (Enemies[i].Alive)
                {
                    HitEnemy(i, Enemies[i].Hp + Enemies[i].Shield);
                }
            }
        }
    }
}
