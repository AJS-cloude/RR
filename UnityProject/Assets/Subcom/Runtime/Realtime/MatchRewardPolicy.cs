namespace Subcom.Realtime
{
    /// <summary>직선 단위 시험 보상입니다. 미정인 6개 이상을 5개 보상으로 바꾸지 않습니다.</summary>
    public static class MatchRewardPolicy
    {
        public static bool TryGet(int count, out int ammo, out int damagePercent)
        {
            ammo = 0;
            damagePercent = 0;
            switch (count)
            {
                case 3: ammo = 6; damagePercent = 3; return true;
                case 4: ammo = 10; damagePercent = 6; return true;
                case 5: ammo = 15; damagePercent = 9; return true;
                default: return false;
            }
        }
    }
}
