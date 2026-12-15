using System;

namespace Subcom
{
    /// <summary>무기 하나의 탄약 상한·충전·소모를 관리합니다.</summary>
    public sealed class AmmoState
    {
        public const int DefaultCapacity = 12;
        public int Capacity { get; }
        public int Count { get; private set; }

        public AmmoState(int capacity = DefaultCapacity)
        {
            if (capacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            Capacity = capacity;
        }

        public int Add(int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            int accepted = Math.Min(amount, Capacity - Count);
            Count += accepted;
            return accepted;
        }

        public bool TrySpend()
        {
            if (Count == 0)
            {
                return false;
            }

            Count--;
            return true;
        }
    }
}
