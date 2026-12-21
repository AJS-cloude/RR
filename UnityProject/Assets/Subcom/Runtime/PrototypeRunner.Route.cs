using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private static readonly string[] Nodes = { "일반", "특수", "상점", "휴식", "보너스", "보스" };

        private void Medallion(float centerX, float centerY, float size, Color fill, Color border)
        {
            float x = centerX - size / 2;
            float y = centerY - size / 2;
            TintedPicture(uiArt.Disc, x, y, size, size, fill);
            TintedPicture(uiArt.Orbit, x, y, size, size, border);
        }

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
                if (Button(17 + 190 * i, 206, 184, 88, $"{Modes[i]}  {n}×{n}", i == difficulty ? Gold : null, !spinning, 24))
                {
                    difficulty = i;
                }
            }

            TintedPicture(battleArt.Compass, 0, 372, 600, 600, new Color32(63, 100, 139, 150));
            Center(302, $"적 체력 ×{1 + .2f * difficulty:0.0}    공격 ×{1 + .1f * difficulty:0.0}    골드 ×{1 + .3f * difficulty:0.0}", 24, Faint);
            float remaining = Mathf.Clamp01((spinEnd - Time.unscaledTime) / 3.5f);
            float angle = spinning ? (1440 - (int)enemyElement * 72) * (1 - remaining * remaining * remaining) : 0;
            DrawDial(angle);
            Center(950, "당첨 속성은 이번 회차의 몬스터와 보스에 적용됩니다", 21, Faint);
            if (Button(30, 1020, 540, 99, spinning ? "돌리는 중" : "룰렛 돌리기", Gold, !spinning, 32))
            {
                BeginSpin();
            }
            Center(1122, "한 번 돌리면 취소할 수 없습니다", 21, Faint);
        }

        private void DrawDial(float angle)
        {
            Matrix4x4 matrix = GUI.matrix;
            // 12시에서 시계 방향으로 풍·수·지·화·뇌입니다. 바늘은 원판과 함께 회전하지 않습니다.
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(300, 672), Quaternion.Euler(0, 0, angle), Vector3.one);
            Picture(art?.Dial, -281, -281, 562, 562);
            GUI.matrix = matrix;
            Picture(uiArt.Needle, 275, 368, 50, 58);
            for (int i = 0; i < 5; i++)
            {
                float a = (i * 72 + angle) * Mathf.Deg2Rad;
                float x = 300 + 161 * Mathf.Sin(a);
                float y = 672 - 161 * Mathf.Cos(a);
                Picture(uiArt.Jewels[i], x - 42, y - 53, 84, 84);
                Text(x - 42, y + 27, 84, 32, Elements[i], 23, null, true);
            }
        }

        private void DrawDeparture()
        {
            // 원화 상단의 달과 별자리를 보존합니다.
            float ratio = 390f * uiArt.Temple.width / (600 * uiArt.Temple.height);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, 600, 390), uiArt.Temple, new Rect(0, 1 - ratio, 1, ratio));
            Box(0, 0, 600, 390, new Color32(6, 21, 38, 118), 0);
            TintedPicture(uiArt.Veil, 0, 182, 600, 208, Ink, ScaleMode.StretchToFill);
            Center(18, "이번 회차의 속성", 30);
            Medallion(300, 173, 184, new Color32(11, 32, 58, 239), Gold);
            Picture(uiArt.Jewels[(int)enemyElement], 234, 107, 132, 132);
            Center(272, ElementName(enemyElement) + " 속성", 38, ElementColors[(int)enemyElement]);
            Center(323, $"{Modes[difficulty]}   ·   시작 골드 50 G", 24, Faint);

            ArtPanel(22, 390, 556, 86);
            Picture(equipmentArt.ArmorIcon(profile.Armor) ?? battleArt.Shield, 44, 398, 70, 70);
            Text(120, 400, 428, 66, $"방어구   ·   {ArmorNames[profile.Armor]}", 25, null, true);
            ArtPanel(22, 495, 556, 222);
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
                Picture(uiArt.Jewels[i], x + 16, 832, 72, 72);
                if (ElementRules.IsCounter(e, enemyElement))
                {
                    Icon(8, x + 72, 814, 36);
                }
                Text(x, 901, 104, 44, Elements[i], 24, Color.white, true);
            }
            Icon(8, 84, 970, 32);
            Text(115, 957, 405, 56, "상성 우위   ·   해당 속성에 피해 1.6배", 22, Gold, true);
            if (Button(25, 1040, 550, 103, "출발", Gold, true, 34))
            {
                Depart();
            }
            Center(1143, notice, 20, Coral);
        }

        private void RunHeader(string caption, bool menu = true)
        {
            ArtPanel(0, 0, 600, 103, Ink);
            Text(8, 15, 312, 70, caption, 29, null, true);
            Icon(0, 326, 28, 45);
            Text(366, 16, 137, 69, run.Gold.ToString("N0"), 26, Gold, true);
            if (menu && RoundButton(art.Icons[6], 506, 14, 74, Gold))
            {
                previous = page;
                page = Page.Menu;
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
            Picture(art.Map, 0, 102, 600, 952, ScaleMode.ScaleAndCrop);
            Box(0, 102, 600, 952, new Color32(4, 24, 38, 150), 0);
            TintedPicture(uiArt.Veil, 0, 764, 600, 290, Ink, ScaleMode.StretchToFill);
            RunHeader($"{run.Region + 1}구간   ·   {Modes[run.Difficulty]}");
            ArtPanel(16, 109, 568, 88, new Color32(11, 30, 51, 235));
            Picture(uiArt.Jewels[(int)run.Element], 37, 122, 62, 62);
            Text(104, 111, 465, 42, $"{run.Stage}단계     체력 {run.Hp:0.#}/{run.MaxHp:0.#}     장착 {run.Equipped}/6", 23, null, true);
            string boss = run.Region % 5 == 4 ? "대왕보스" : "중간보스";
            Text(104, 151, 465, 42, $"{ElementName(run.Element)} 속성   ·   {boss}", 23, ElementColors[(int)run.Element], true);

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
                Text(0, Point(row * 3).y - 18, 39, 36, (row + 1).ToString("00"), 16, row == run.Floor ? Gold : Faint, true);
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

            Divider(100, 1033, 400);
            for (int i = 0; i < 6; i++)
            {
                DrawNodeIcon((NodeKind)i, i * 100 + 28, 1052, 44);
                Text(i * 100, 1095, 100, 40, Nodes[i], 21);
            }
            string prompt = run.Floor == 0 ? "출발 지점을 선택하세요" : "다음 경로를 선택하세요";
            if (run.IsComparisonBattle)
            {
                prompt = $"{Gear.Names[(int)run.ChosenWeapon]} 장착 완료   ·   2층 전투를 선택하세요";
            }
            else if (run.FirstVoyage && run.Stage == 10)
            {
                prompt = "강타 예고 중 직선 4개로 취소하거나 2×2로 막으세요";
            }
            Center(1134, notice.Length > 0 ? notice : prompt, 24, Gold);
        }

        private void DrawNodeIcon(NodeKind kind, float x, float y, float size)
        {
            switch (kind)
            {
                case NodeKind.Shop:
                    TintedPicture(uiArt.ShopIcon, x, y, size, size, Aqua);
                    break;
                case NodeKind.Rest:
                    Picture(art.Campfire[0], x, y, size, size);
                    break;
                case NodeKind.Bonus:
                    Picture(art.Icons[4], x, y, size, size);
                    break;
                default:
                    Picture(art.Nodes[(int)kind], x, y, size, size);
                    if (kind == NodeKind.Boss && run.Region % 5 == 4)
                    {
                        Icon(8, x + size * .58f, y - size * .12f, size * .55f);
                    }
                    break;
            }
        }

        private bool DrawNode(int row, int lane)
        {
            int index = row * 3 + lane;
            Vector2 p = Point(index);
            bool current = row == run.Floor;
            bool cleared = row < run.Floor;
            float size = current ? 72 + Mathf.Sin(Time.unscaledTime * 4) * 4 : 62;
            Color border = row == 9 ? ElementColors[(int)run.Element] : Slate;
            if (current)
            {
                TintedPicture(uiArt.Disc, p.x - 40, p.y - 40, 80, 80, new Color32(255, 204, 94, 75));
                border = Gold;
            }
            Medallion(p.x, p.y, size, current ? new Color32(101, 68, 45, 255) : Ink, cleared ? Aqua : border);
            if (cleared)
            {
                TintedPicture(art.Icons[7], p.x - 21, p.y - 21, 42, 42, Aqua);
            }
            else
            {
                DrawNodeIcon(run.Map.Nodes[index], p.x - 24, p.y - 24, 48);
            }
            return current && GUI.Button(new Rect(p.x - 39, p.y - 39, 78, 78), GUIContent.none, GUIStyle.none);
        }
    }
}
