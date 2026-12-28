using Subcom.Realtime;

namespace Subcom.Turns
{
    public enum TurnEventKind
    {
        Invalid, Swap, Match, Fall, Shuffle, Rune, Basic, Skill, Hit, Death,
        Counter, Thorns, Blast, Fixed, Damage, Absorb, Revive, Heal, Intent,
        EnemyAction, EnemyEnd, Phase, Cancel, Weaken, Wave, FeverStart, FeverEnd,
        FeverFull, Potion, Win, Lose, Status,
        // FEVER 동안 쌓은 공격을 모두 처리한 뒤의 상태. 화면은 그 사이의 사건을 합쳐 한 번에 보인다.
        Release
    }

    /// <summary>이미 확정한 결과의 재생용 사본. 이어하기 때 재실행하지 않는다.</summary>
    public sealed class TurnEvent
    {
        public TurnEventKind Kind;
        public int Enemy;
        public int Slot;
        public int Value;
        public int Hits;
        public int TotalDamage;
        public int Hp;
        public int Armor;
        public string Text;
        public Element Element;
        public int[] Cells;
        public int[] Ammo;
        public int[] Charge;
        public int Turn;
        public int Moves;
        public int Wave;
        public int Target;
        public int Fever;
        public float FeverSeconds;
        public TurnEnemy[] Enemies;
        public bool[] Sealed;
        public int PlayerHp;
        public int Earth;
        public int ExpectedDamage => TurnBattle.Forecast(Enemies, Armor, Earth);
        public int Order(int i) => TurnBattle.Rank(Enemies, i);
        public Element[] Board;
    }
}
