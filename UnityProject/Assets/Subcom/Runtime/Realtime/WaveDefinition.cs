using System;
using System.Collections.Generic;

namespace Subcom.Realtime
{
    public sealed class WaveDefinition
    {
        public IReadOnlyList<EnemySpawn> Spawns { get; }

        public WaveDefinition(params EnemySpawn[] spawns)
        {
            if (spawns == null || spawns.Length == 0 || Array.Exists(spawns, spawn => spawn == null))
            {
                throw new ArgumentException("A wave needs at least one spawn", nameof(spawns));
            }

            var ordered = (EnemySpawn[])spawns.Clone();
            Array.Sort(ordered, (left, right) => left.Delay.CompareTo(right.Delay));
            Spawns = Array.AsReadOnly(ordered);
        }
    }
}
