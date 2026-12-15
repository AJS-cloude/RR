namespace Subcom
{
    /// <summary>장착 무기 한 개의 속성과 개별 탄약을 보관합니다.</summary>
    public sealed class WeaponState
    {
        public WeaponElement Element { get; }
        public AmmoState Ammo { get; } = new AmmoState();

        public WeaponState(WeaponElement element)
        {
            Element = element;
        }
    }
}
