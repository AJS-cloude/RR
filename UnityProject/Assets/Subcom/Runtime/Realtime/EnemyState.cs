namespace Subcom.Realtime
{
    public sealed class EnemyState
    {
        public int SpawnId { get; }
        public EnemyDefinition Definition { get; }
        public float Hp { get; internal set; }
        public float Distance { get; internal set; }
        internal float Cooldown { get; set; }

        internal EnemyState(int spawnId, EnemySpawn spawn)
        {
            SpawnId = spawnId;
            Definition = spawn.Enemy;
            Hp = Definition.MaxHp;
            Distance = spawn.Distance;
            Cooldown = Definition.Interval;
        }
    }
}
