namespace Subcom
{
    /// <summary>타일 제거 수와 장착 속성 일치 여부를 보상 수치로 변환합니다.</summary>
    public static class PuzzleRewardPolicy
    {
        // 5매치 특별 효과는 미정이므로 기본 충전만 적용합니다.
        public static int AmmoFor(TileClear clear, bool matchesEquipped) => IsValid(clear) ? (matchesEquipped ? 3 : 1) : 0;
        public static int DamagePercentFor(TileClear clear) => IsValid(clear) && clear.Count == 4 ? 1 : 0;
        public static bool IsValid(TileClear clear) => clear.Color >= 0 && clear.Color < PuzzleBoard.ColorCount && clear.Count >= 3 && clear.Count <= PuzzleBoard.Size * PuzzleBoard.Height;
    }
}
