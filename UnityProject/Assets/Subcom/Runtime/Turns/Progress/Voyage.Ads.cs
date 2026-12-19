namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        public int AdGroup
        {
            get
            {
                if (Stop == StopKind.Shop)
                {
                    return 2;
                }
                return Stop == StopKind.Boss ? 1 : 0;
            }
        }

        public bool CanAd => PendingAd == 0 && Ads[AdGroup] > 0 &&
            ((Phase == VoyagePhase.Reward && Packs.Count < 4) || CanRefresh);

        /// <summary>광고 요청과 지급을 분리한다. 재접속으로 요청이 끊겼으면 실패로 회수한다.</summary>
        public int BeginAd()
        {
            if (!CanAd)
            {
                return 0;
            }
            Commit();
            PendingAd = TransactionId;
            return PendingAd;
        }

        public bool FinishAd(int id, bool success)
        {
            if (id <= 0 || PendingAd != id)
            {
                return false;
            }
            PendingAd = 0;
            if (success && CanAd)
            {
                Ads[AdGroup]--;
                if (Phase == VoyagePhase.Shop)
                {
                    RefreshStock();
                }
                else
                {
                    DrawPack();
                }
            }
            return Commit();
        }
    }
}
