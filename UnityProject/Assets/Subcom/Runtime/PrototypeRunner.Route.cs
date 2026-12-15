using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private static readonly string[] Nodes = { "일반", "특수", "상점", "휴식", "보너스", "보스" };

        private void DrawWheel()
        {
            bool spinning = page == Page.Spin;
            if (!spinning)
            {
                BackHeader("속성 룰렛", Page.Home);
            }
            else
            {
                Center(22, "속성 룰렛", 32);
            }

            Center(118, "이번 회차의 난이도", 33, Gold);
            for (int i = 0; i < 3; i++)
            {
                int n = RunProgress.Sizes[i];
                if (Button(17 + 190 * i, 206, 184, 88, $"{Modes[i]}  {n}×{n}", i == difficulty ? Aqua : null, !spinning, 24))
                {
                    difficulty = i;
                }
            }

            Center(311, $"적 체력 ×{1 + .2f * difficulty:0.0}    공격 ×{1 + .1f * difficulty:0.0}    골드 ×{1 + .3f * difficulty:0.0}", 24, Faint);
            float remaining = Mathf.Clamp01((spinEnd - Time.unscaledTime) / 3.5f);
            float angle = spinning ? (1440 - (int)enemyElement * 72) * (1 - remaining * remaining * remaining) : 0;
            Matrix4x4 matrix = GUI.matrix;
            // 원판과 다섯 아이콘을 같은 중심으로 회전하고 글자는 정방향으로 둡니다.
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(300, 672), Quaternion.Euler(0, 0, angle), Vector3.one);
            Picture(art?.Dial, -281, -281, 562, 562);
            GUI.matrix = matrix;
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72 + angle) * Mathf.Deg2Rad;
                float x = 300 + 161 * Mathf.Sin(a);
                float y = 672 - 161 * Mathf.Cos(a);
                Rune((Element)i, x - 43, y - 52, 86);
                Text(x - 43, y + 29, 86, 36, Elements[i], 26, null, true);
            }
            Center(371, "▼", 38, Gold);
            Center(937, "당첨 속성은 이번 회차의 몬스터와 보스에 적용됩니다", 21, Faint);
            if (Button(30, 1020, 540, 99, spinning ? "돌리는 중" : "룰렛 돌리기", Gold, !spinning, 32))
            {
                BeginSpin();
            }
            Center(1122, "한 번 돌리면 취소할 수 없습니다", 21, Faint);
        }

        private void DrawDeparture()
        {
            Center(45, "이번 회차의 속성", 33);
            Rune(enemyElement, 200, 127, 200);
            Center(338, ElementName(enemyElement) + " 속성", 42, ElementColors[(int)enemyElement]);
            Center(410, $"{Modes[difficulty]}   ·   시작 골드 50 G", 25, Faint);
            Box(22, 495, 556, 222, Panel);
            DrawLoadoutItem(equipmentArt?.WeaponIcon(starter), 511, 54, "기본 무기",
                $"T{starter / 12 + 1}   {Gear.Names[starter]}", 24, 32, Faint, Gold);
            if (Button(97, 630, 406, 68, switched ? "교체 완료" : "기본 무기 교체  ·  1회", null, !switched, 24))
            {
                tier = starter / 12;
                shelf = starter % 12 / 6;
                selecting = true;
                notice = "";
                page = Page.Collection;
            }

            Center(747, "무기 속성 선택", 28);
            for (int i = 0; i < 5; i++)
            {
                int x = 20 + 114 * i;
                Element e = (Element)i;
                if (Button(x, 822, 104, 134, "", selectedElement == e ? Aqua : null))
                {
                    selectedElement = e;
                }
                Rune(e, x + 18, 829, 68);
                string caption = Elements[i] + (ElementRules.IsCounter(e, enemyElement) ? " ★" : "");
                Text(x, 893, 104, 48, caption, 24, selectedElement == e ? Ink : Color.white, true);
            }
            Center(957, "★ 상성 우위   ·   해당 속성에 피해 1.6배", 22, Gold);
            if (Button(25, 1040, 550, 103, "출발", Gold, true, 34))
            {
                Depart();
            }
        }

        private void RunHeader(string caption, bool menu = true)
        {
            Box(0, 0, 600, 103, Ink, 0);
            Text(8, 15, 312, 70, caption, 29, null, true);
            Icon(0, 326, 28, 45);
            Text(366, 16, 137, 69, run.Gold.ToString("N0"), 26, Gold, true);
            if (menu)
            {
                if (Button(503, 14, 80, 74, ""))
                {
                    previous = page;
                    page = Page.Menu;
                }
                Icon(6, 519, 24, 48);
            }
        }

        private Vector2 Point(int index)
        {
            int row = index / 3;
            int lane = index % 3;
            float x = 300;
            if (row < 9)
            {
                int offset = run.Map.Columns[index] - lane * 2 - (lane == 2 ? 1 : 0);
                x = 104 + lane * 196 + (offset == 0 ? -25 : 25);
            }

            return new Vector2(x, 990 - row * 83);
        }

        private void DrawMap()
        {
            Picture(art?.Map, 0, 102, 600, 1098, ScaleMode.ScaleAndCrop);
            Box(0, 100, 600, 1100, new Color(.03f, .075f, .14f, .65f), 0);
            RunHeader($"{run.Region + 1}구간   ·   {Modes[run.Difficulty]}");
            Center(104, $"{run.Stage}단계     체력 {run.Hp:0.#}/{run.MaxHp:0.#}     장착 {run.Equipped}/6", 24);
            string boss = run.Region % 5 == 4 ? "대왕보스" : "중간보스";
            Center(156, $"{ElementName(run.Element)} 속성   ·   {boss}", 26, ElementColors[(int)run.Element]);

            for (int row = 0; row < 9; row++)
            {
                int mask = run.Map.Reachable(run.Path, run.Floor, row);
                int next = run.Map.Reachable(run.Path, run.Floor, row + 1);
                for (int lane = 0; lane < 3; lane++)
                {
                    if ((mask & (1 << lane)) == 0)
                    {
                        continue;
                    }
                    int id = row * 3 + lane;
                    for (int dest = 0; dest < 3; dest++)
                    {
                        if ((next & run.Map.Links[id] & (1 << dest)) != 0)
                        {
                            Vector2 end = Point((row + 1) * 3 + dest);
                            bool traveled = row + 1 < run.Floor;
                            Color path = row + 1 == run.Floor ? Gold : new Color(.78f, .88f, 1, .52f);
                            Line(Point(id), end, traveled ? 6 : 4, traveled ? Aqua : path);
                        }
                    }
                }
            }

            for (int row = 0; row < 10; row++)
            {
                int mask = run.Map.Reachable(run.Path, run.Floor, row);
                for (int lane = 0; lane < 3; lane++)
                {
                    if ((mask & (1 << lane)) != 0 && DrawNode(row, lane))
                    {
                        EnterNode(lane);
                        return;
                    }
                }
            }

            Box(0, 1047, 600, 153, Ink, 0);
            for (int i = 0; i < 6; i++)
            {
                int symbol = i == 5 && run.Region % 5 == 4 ? 6 : i;
                Picture(art?.Nodes[symbol], i * 100 + 28, 1052, 44, 44);
                Text(i * 100, 1095, 100, 40, Nodes[i], 21);
            }
            Center(1134, run.Floor == 0 ? "출발 지점을 선택하세요" : "다음 경로를 선택하세요", 24, Aqua);
        }

        private bool DrawNode(int row, int lane)
        {
            int index = row * 3 + lane;
            Vector2 p = Point(index);
            int icon = (int)run.Map.Nodes[index];
            bool current = row == run.Floor;
            bool cleared = row < run.Floor;
            if (row == 9 && run.Region % 5 == 4)
            {
                icon = 6;
            }
            float size = current ? 72 + Mathf.Sin(Time.unscaledTime * 4) * 4 : 62;
            Color border = current || cleared ? Aqua : Slate;
            if (row == 9 && !current)
            {
                border = ElementColors[(int)run.Element];
            }
            if (current)
            {
                Box(p.x - 40, p.y - 40, 80, 80, new Color(.3f, .95f, .8f, .27f), 40);
            }
            Box(p.x - size / 2, p.y - size / 2, size, size, border, 30);
            Box(p.x - size / 2 + 4, p.y - size / 2 + 4, size - 8, size - 8, Ink, 27);
            if (cleared)
            {
                Icon(7, p.x - 21, p.y - 21, 42);
            }
            else
            {
                Picture(art?.Nodes[icon], p.x - 24, p.y - 24, 48, 48);
            }
            return current && GUI.Button(new Rect(p.x - 39, p.y - 39, 78, 78), GUIContent.none, GUIStyle.none);
        }
    }
}
