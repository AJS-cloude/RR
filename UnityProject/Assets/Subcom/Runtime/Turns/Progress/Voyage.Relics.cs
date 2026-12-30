using System;
using System.Collections.Generic;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        // 시안의 유물에 슬롯 확장·보존·생존·가격 검증용 시험 유물을 추가했다.
        public static readonly string[] RelicNames =
        {
            "잔불", "강철 비늘", "비상 식량", "하늘 나침반", "깃털 장식", "가죽 가방", "푸른 성배", "모래시계",
            "상단 증표", "구름 가방", "화약통", "수호 닻줄", "구명 풍선", "흑요석", "깊은 뿌리", "항해 일지",
            "낡은 해먹", "부싯깃 통", "이슬 병", "불씨 풀무", "천둥 깃털", "별빛 심지", "벼린 숫돌", "회오리 심장"
        };
        public static readonly string[] RelicEffects =
        {
            "FEVER 종료 시 45 유지", "시작 방어도 +8", "치명 피해 방지 후 소멸", "전투당 재배치 1회",
            "시작 방어도 +3", "소모품 칸 +1", "최대 HP +20", "매 턴 행동 +1",
            "상점 할인 +20%", "소모품 칸 +1", "공격력 +10%", "턴 종료 시 방어도 유지",
            "치명 피해 방지 후 소멸", "전투당 생존 1회", "대지 상한 +20%p", "스킬 충전 2 유지",
            "휴식 도착 회복 20% → 30%", "전투 시작 시 FEVER +30", "물 타일 1개당 방어도 +1", "화염 타일 1개당 피해 +4",
            "번개 타일 1개당 전체 피해 +2", "FEVER 지속 5초 → 6초", "공격력 +25%", "연쇄로 깨진 타일의 효과 2배"
        };
        private static readonly int[] RelicGrades =
        {
            3, 2, 1, 4, 0, 1, 2, 4, 1, 2, 0, 4, 2, 3, 1, 3,
            0, 0, 1, 2, 2, 3, 3, 4
        };
        public static int RelicGrade(int id) => RelicGrades[id];
        private int Bonus(int id, int amount) => Relics.Contains(id) ? amount : 0;
        public int MaxHp => (100 + Stat(0) + Bonus(6, 20)) * (100 + WornBonus.HealthPercent) / 100;
        public int StartArmor => Stat(1) + Bonus(1, 8) + Bonus(4, 3) + WornBonus.StartArmor;
        public int AttackPercent => Stat(2) + RestPower + Bonus(10, 10) + Bonus(22, 25) + WornBonus.AttackPercent;
        public int EarthCapBonus => Math.Min(50, Stat(3) + Bonus(14, 20)) + WornBonus.EarthCap;
        public int ExtraMoves => Bonus(7, 1) + (Unique(2, 4) ? 1 : 0);
        public int FeverKeep => Relics.Contains(0) || Unique(1, 4) ? 45 : 0;
        public int SkillKeep => Bonus(15, 2) + (Unique(1, 3) ? 1 : 0);
        public int Shuffles => Bonus(3, 1) + (Unique(2, 3) ? 1 : 0);
        public int ConsumableRevives => Bonus(2, 1) + Bonus(12, 1);
        public int PermanentRevives => Bonus(13, 1) + (Unique(0, 3) ? 1 : 0);
        public int StartFever => Bonus(17, 30) + WornBonus.FeverStart;
        public int WaterBonus => Bonus(18, 1) + WornBonus.TileAdd[(int)Subcom.Realtime.Element.Water];
        public int FireBonus => Bonus(19, 4) + WornBonus.TileAdd[(int)Subcom.Realtime.Element.Fire];
        public int LightningBonus => Bonus(20, 2) + WornBonus.TileAdd[(int)Subcom.Realtime.Element.Lightning];
        public int FeverExtra => Bonus(21, 1);
        public bool ChainDouble => Relics.Contains(23);
        public bool KeepArmor => Relics.Contains(11) || Unique(0, 4);

        public bool ConsumeRevives(int used)
        {
            if (Phase != VoyagePhase.Fight || used <= 0 || used > ConsumableRevives)
            {
                return false;
            }
            while (used-- > 0)
            {
                if (!Relics.Remove(2))
                {
                    Relics.Remove(12);
                }
            }
            return Commit();
        }

        private void AcquireRelic(int id)
        {
            Relics.Add(id);
            RelicHistory.Add(id);
            // 다음 상점에 가기 전에 전투 보상으로 받은 유물은 재판매할 수 없다.
            Carried.RemoveAll(item => item.Kind == ProductKind.Relic && item.Code == id);
            if (id == 5 || id == 9)
            {
                Array.Resize(ref Potions, Potions.Length + 1);
                Potions[Potions.Length - 1] = -1;
            }
        }

        private int GradeWeight(int grade)
        {
            switch (grade)
            {
                case 0: return 600;
                case 1: return 270 + Difficulty * 15;
                case 2: return 100 + Difficulty * 25;
                case 3: return 28 + Difficulty * 12;
                default: return 2 + Difficulty;
            }
        }

        private int DrawGrade()
        {
            int sum = 0;
            for (int i = 0; i < 5; i++)
            {
                sum += GradeWeight(i);
            }
            int weight = Draw(sum);
            for (int i = 0; i < 4; i++)
            {
                weight -= GradeWeight(i);
                if (weight < 0)
                {
                    return i;
                }
            }
            return 4;
        }

        private bool HasRelic(int minGrade, int maxGrade)
        {
            for (int id = 0; id < RelicNames.Length; id++)
            {
                if (RelicGrade(id) >= minGrade && RelicGrade(id) <= maxGrade && !RelicHistory.Contains(id))
                {
                    return true;
                }
            }
            return false;
        }

        private int DrawRelic(int minGrade, int maxGrade, List<int> excluded, List<int> chosen)
        {
            int sum = 0;
            List<int> pool = new List<int>();
            for (int id = 0; id < RelicNames.Length; id++)
            {
                int grade = RelicGrade(id);
                if (grade < minGrade || grade > maxGrade || RelicHistory.Contains(id) ||
                    excluded?.Contains(id) == true || chosen?.Contains(id) == true)
                {
                    continue;
                }
                sum += GradeWeight(grade);
                pool.Add(id);
            }
            if (sum == 0)
            {
                return -1;
            }
            int weight = Draw(sum);
            foreach (int id in pool)
            {
                weight -= GradeWeight(RelicGrade(id));
                if (weight < 0)
                {
                    return id;
                }
            }
            return -1;
        }
    }
}
