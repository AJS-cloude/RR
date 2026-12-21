using System;

namespace Subcom.Realtime
{
    public static class Encounters
    {
        public static WaveDefinition[] Create(RunProgress run)
        {
            if (run.IsFirstBattle)
            {
                var scout = new EnemyDefinition("돌격병", Element.Wind, 100, 2, .5f, 1, 1.5f);
                return new[]
                {
                    new WaveDefinition(new EnemySpawn(scout, 4.5f, 0),
                        new EnemySpawn(scout, 7, 8), new EnemySpawn(scout, 7, 17))
                };
            }

            if (run.IsComparisonBattle)
            {
                var scout = new EnemyDefinition("돌격병", Element.Wind, 122, 2.04f, .5f, 1, 1.5f);
                return new[]
                {
                    new WaveDefinition(new EnemySpawn(scout, 1.75f, 0), new EnemySpawn(scout, 4, 0),
                        new EnemySpawn(scout, 4, 12), new EnemySpawn(scout, 5, 12))
                };
            }

            int step = run.Stage - 1;
            float hp = (1 + Math.Min(step, 7) * .22f + Math.Max(0, step - 7) * .03f) * (1 + .2f * run.Difficulty);
            float damage = (1 + .02f * step) * (1 + .1f * run.Difficulty);
            if (run.Node == NodeKind.Boss)
            {
                // 보스 패턴 확정 전 단일 표적으로 HP·회차 전환을 시험합니다.
                bool major = run.Stage % 50 == 0;
                var boss = new EnemyDefinition(major ? "대왕보스" : "중간보스", run.Element,
                    hp * (major ? 3500 : 2000), damage * 2, .4f, 1, 2);
                return new[] { new WaveDefinition(new EnemySpawn(boss, 10, 0)) };
            }

            int count = Math.Min(12, 8 + step / 3);
            int elite = run.Node == NodeKind.Elite ? 1 : 0;
            if (run.Stage >= 5)
            {
                elite++;
            }

            if (run.Stage >= 10)
            {
                elite++;
            }

            if (run.Stage >= 25)
            {
                elite++;
            }

            var random = new Random(run.Seed + run.Stage * 113 + run.Path[run.Floor]);
            int others = random.Next(3);
            float spacing = Math.Max(12, 24 - .8f * step);
            var waves = new WaveDefinition[3];
            for (int w = 0; w < 3; w++)
            {
                var spawns = new EnemySpawn[(count + 2 - w) / 3];
                for (int i = 0; i < spawns.Length; i++)
                {
                    int fromEnd = spawns.Length - 1 - i;
                    bool strong = fromEnd * 3 + 2 - w < elite;
                    bool ranged = random.Next(4) == 0;
                    Element element = run.Element;
                    if (others > 0 && !strong && random.Next(3) == 0)
                    {
                        element = (Element)(((int)element + random.Next(1, 5)) % 5);
                        others--;
                    }

                    string name = (strong ? "강화 " : "") + (ranged ? "사수" : "돌격병");
                    var enemy = new EnemyDefinition(name, element, hp * (ranged ? 70 : 100) * (strong ? 3 : 1),
                        damage * (ranged ? 1.6f : 2) * (strong ? 1.5f : 1), strong ? .4f : .5f,
                        ranged ? 3 : 1, ranged ? 2 : 1.5f);
                    spawns[i] = new EnemySpawn(enemy, 10, i * spacing * (.8f + .4f * (float)random.NextDouble()));
                }

                waves[w] = new WaveDefinition(spawns);
            }

            return waves;
        }
    }
}
