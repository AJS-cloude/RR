namespace Subcom
{
    public enum MatchShape
    {
        Group,
        Line,
        Square
    }

    /// <summary>실시간 보상은 한 수 안에서도 제거마다 독립된 ID를 가집니다. 첫 제거는 Cascade 0입니다.</summary>
    public readonly struct TileClear
    {
        public readonly int Color, Count;
        public readonly MatchShape Shape;
        public readonly long MoveId;
        public readonly int Cascade;
        public readonly long RewardId;
        public bool Direct => MoveId > 0 && Cascade == 0;

        public TileClear(int color, int count) : this(color, count, MatchShape.Group, 0)
        {
        }

        public TileClear(int color, int count, MatchShape shape, long moveId, int cascade = 0, long rewardId = 0)
        {
            Color = color;
            Count = count;
            Shape = shape;
            MoveId = moveId;
            Cascade = cascade;
            RewardId = rewardId;
        }
    }
}
