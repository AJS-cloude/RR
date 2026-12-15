namespace Subcom
{
    /// <summary>낙하 애니메이션에 필요한 타일의 출발·도착 행입니다.</summary>
    public readonly struct TileFall
    {
        public readonly int X, FromY, ToY, Color;
        public TileFall(int x, int from, int to, int color)
        {
            X = x;
            FromY = from;
            ToY = to;
            Color = color;
        }
    }
}
