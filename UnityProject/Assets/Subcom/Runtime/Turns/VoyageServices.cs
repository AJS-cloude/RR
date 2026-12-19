using System;

namespace Subcom.Turns
{
    // 광고와 상점 SDK의 Unity 메인 스레드 콜백 경계. 구매 가격과 상품 식별자는 공급자가 관리한다.
    public interface IVoyageServices
    {
        bool HasTripleSpeed { get; }
        bool CanShowReward { get; }
        void RequestReward(int request, Action<int, bool> completed);
    }

    public static class VoyageServices
    {
        public static IVoyageServices Provider { get; set; }
    }
}
