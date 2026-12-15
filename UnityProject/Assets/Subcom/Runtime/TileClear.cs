namespace Subcom
{
    /// <summary>제거 보상 단위입니다. Cleared는 연결 그룹, LineCleared는 최대 직선 한 개입니다.</summary>
    public readonly struct TileClear
    {
        public readonly int Color, Count;
        public TileClear(int color, int count)
        {
            Color = color;
            Count = count;
        }
    }
}
