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

        public bool CanAd => PendingAd == 0 && AdFits;

        // 요청이 남은 저장을 검사할 때도 같은 조건을 쓴다. 항구 상점의 횟수는 날마다, 나머지는 항해마다 채운다.
        private bool AdFits => Phase == VoyagePhase.Port ? CanPortAd : Ads[AdGroup] > 0 &&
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
                if (Phase == VoyagePhase.Port)
                {
                    // 장비만 바꾼다. 재료 한도까지 채우면 광고로 성장을 계속 살 수 있다.
                    PortAdsUsed++;
                    DrawPortGear();
                }
                else if (Phase == VoyagePhase.Shop)
                {
                    Ads[AdGroup]--;
                    RefreshStock();
                }
                else
                {
                    Ads[AdGroup]--;
                    DrawPack();
                }
            }
            return Commit();
        }
    }
}
