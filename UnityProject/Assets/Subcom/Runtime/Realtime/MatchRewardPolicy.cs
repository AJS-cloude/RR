namespace Subcom.Realtime
{
    /// <summary>RR–1217 R5 시험값. 긴 직선도 최대 직선 한 개당 5개 보상을 한 번 지급합니다.</summary>
    public static class MatchRewardPolicy
    {
        public static bool TryGet(int count, out int ammo, out int damagePercent)
        {
            if (count < 3)
            {
                ammo = 0;
                damagePercent = 0;
                return false;
            }

            ammo = count >= 5 ? 15 : (count == 4 ? 10 : 6);
            damagePercent = count >= 5 ? 9 : (count == 4 ? 6 : 3);
            return true;
        }
    }
}
