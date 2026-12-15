namespace Subcom
{
    /// <summary>한 턴의 진행 단계입니다. 적 공격이 끝나야 퍼즐 단계로 돌아갑니다.</summary>
    public enum CombatPhase
    {
        Puzzle,
        PlayerAttack,
        EnemyAttack,
        Defeated
    }
}
