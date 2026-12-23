using System;
using UnityEngine;

namespace Subcom.Turns
{
    /// <summary>
    /// 현재 10층 구간의 항로 지도. 확대와 이동은 표시 상태이며 저장하지 않는다.
    /// 구간의 칸과 연결은 모두 보여 주고, 누를 수 있는 것은 지금 위치에서 이어진 다음 층의 칸뿐이다.
    /// </summary>
    public sealed partial class TurnVoyage
    {
        private const float MapStep = 170;
        private const float MapWidth = 600;
        // 칸은 가운데에서 좌우로 MapHalfSpan 안에 놓는다. 왼쪽 여백은 층 번호, 오른쪽 여백은 확대 버튼 자리다.
        private const float MapHalfSpan = 180;
        private const float MapLeftEdge = MapWidth / 2 - MapHalfSpan - 6;
        private const float MapMaxZoom = 1.6f;
        // 이 배율 미만에서는 칸이 작아 잘못 누르기 쉬우므로 누르면 확대만 한다.
        private const float MapTapZoom = .6f;
        private static readonly Rect VMapRect = new(12, 191, 576, 485);
        private float vMapZoom = 1;
        private Vector2 vMapCenter;
        private Vector2 vMapDragCenter;
        private int vMapKey = -1;
        private bool vPinching;
        private float vPinchSpan;
        private Vector2 vPinchMiddle;

        private float MapNodeSize => Mathf.Max(16, 68 * vMapZoom);
        private int MapFirstFloor => Voyage.SectionStart(run.NextFloor);
        private int MapLastFloor => MapFirstFloor + Voyage.SectionFloors - 1;
        // 구간 첫 층의 바로 아래 줄은 출발한 곳(출항 지점이나 이전 보스)이다.
        // 구간 마지막의 보스 바로 아래에는 층이 아닌 휴식 줄이 하나 더 있다.
        private float MapFloorY(int floor) => 80 + (MapLastFloor - floor + (floor < MapLastFloor ? 1 : 0)) * MapStep;
        private Vector2 MapGatePoint => new(MapWidth / 2, 80 + MapStep);
        // 다음에 누를 줄의 높이.
        private float MapTargetY => run.RestGate ? MapGatePoint.y : MapFloorY(run.NextFloor);
        private float MapHeight => MapFloorY(MapFirstFloor - 1) + 90;
        private float MapMinZoom => Mathf.Min(1, VMapRect.height / MapHeight);
        private Vector2 MapToView(Vector2 content) => (content - vMapCenter) * vMapZoom + VMapRect.size / 2;
        private Vector2 MapToContent(Vector2 point) => vMapCenter + (point - VMapRect.center) / vMapZoom;

        // 새 층에 도착했을 때만 위치를 되돌린다. 같은 지도에서는 사용자가 맞춘 배율과 위치를 유지한다.
        private void VMapSync()
        {
            int key = run.RunId * 1000 + run.NextFloor * 2 + (run.RestGate ? 0 : 1);
            if (key != vMapKey)
            {
                vMapKey = key;
                MapFocus();
            }
        }

        private void MapFocus()
        {
            vMapZoom = 1;
            vMapCenter = new Vector2(MapWidth / 2, MapTargetY + 130);
            ClampMap();
        }

        private void MapShowAll()
        {
            vMapZoom = MapMinZoom;
            vMapCenter = new Vector2(MapWidth / 2, MapHeight / 2);
            ClampMap();
        }

        // 가리킨 지점이 화면에서 움직이지 않도록 확대와 축소를 한다.
        private void MapZoomAt(Vector2 point, float zoom)
        {
            Vector2 content = MapToContent(point);
            vMapZoom = Mathf.Clamp(zoom, MapMinZoom, MapMaxZoom);
            vMapCenter = content - (point - VMapRect.center) / vMapZoom;
            ClampMap();
        }

        private void ClampMap()
        {
            float halfWidth = VMapRect.width / 2 / vMapZoom;
            float halfHeight = VMapRect.height / 2 / vMapZoom;
            vMapCenter.x = halfWidth * 2 >= MapWidth ? MapWidth / 2 :
                Mathf.Clamp(vMapCenter.x, halfWidth, MapWidth - halfWidth);
            vMapCenter.y = halfHeight * 2 >= MapHeight ? MapHeight / 2 :
                Mathf.Clamp(vMapCenter.y, halfHeight, MapHeight - halfHeight);
        }

        private void MapPinch(Vector2 first, Vector2 second)
        {
            float span = Vector2.Distance(first, second);
            Vector2 middle = (first + second) / 2;
            if (vPinching && vPinchSpan > 0 && span > 0 && VMapRect.Contains(middle))
            {
                vMapCenter -= (middle - vPinchMiddle) / vMapZoom;
                MapZoomAt(middle, vMapZoom * span / vPinchSpan);
            }
            vPinching = true;
            vPinchSpan = span;
            vPinchMiddle = middle;
        }

        private Vector2 TouchPoint(int index)
        {
            Vector2 position = Input.GetTouch(index).position;
            return (new Vector2(position.x, Screen.height - position.y) - uiOrigin) / uiScale;
        }

        /// <summary>두 손가락 입력을 처리하는 동안에는 true를 돌려 누르기와 끌기를 막는다.</summary>
        private bool VMapGesture(Vector2 point)
        {
            VMapSync();
            if (Input.touchCount >= 2)
            {
                vHeld = false;
                MapPinch(TouchPoint(0), TouchPoint(1));
                return true;
            }
            if (vPinching)
            {
                // 한 손가락이 남아 있으면 끌기로 이어지지 않게 모두 뗄 때까지 기다린다.
                vHeld = false;
                vPinching = Input.touchCount > 0 || Input.GetMouseButton(0);
                return true;
            }
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0 && VMapRect.Contains(point))
            {
                MapZoomAt(point, vMapZoom * Mathf.Pow(1.15f, wheel));
            }
            return false;
        }

        private void VMap()
        {
            VPic(vRun.Map, 0, 96, 600, 998, ScaleMode.ScaleAndCrop);
            VC(0, 96, 600, 998, new Color(0, .05f, .15f, .26f));
            VHeader($"{VDiff[run.Difficulty]}  {VFloorName}  ·  {StoryBook.Region(run.NextFloor)}");
            VStatus(118);
            VMapSync();
            int next = run.NextFloor;
            int selected = Mathf.Clamp(vOption, 0, run.Routes.Length - 1);
            VMapView(selected);
            VMapNotice(next);
            VP(18, 680, 564, 118, VInk, VGold);
            bool gate = run.RestGate;
            int id = (int)(gate ? StopKind.Rest : run.Routes[selected]);
            VT(38, 685, 524, 50, $"{(gate ? "보스 앞" : next + "층")}    {VStops[id]}", 26, VGold);
            VT(35, 735, 530, 52, VBenefits[id], 21, VWhite);
            VC(0, 804, 600, 396, VInk);
            // 진행 중인 전투가 있으면 지도는 살펴보기만 한다. 다시 출발해 전투를 새로 시작할 수 없다.
            VT(18, 804, 564, 42, vMapPreview ? "진행 중인 전투가 있어 지도는 살펴보기만 할 수 있습니다" :
                vArmed >= 0 ? "순서를 바꿀 무기를 누르세요" :
                "무기를 끌어 순서 변경   ·   첫 번째 무기는 규루가 듭니다", 19, VMute);
            VWeaponBar(850, !vMapPreview);
            VB(18, 964, 275, 85, $"유물   {run.Relics.Count}", () => Go(Leaf.Relics));
            VB(306, 964, 275, 85, "소모품", () => Go(Leaf.Supplies));
            if (vMapPreview)
            {
                VFoot("진행 중인 전투로 복귀", ResumeSavedFight);
                return;
            }
            VFoot($"{VStops[id]} 진입", () =>
            {
                vOption = 0;
                Done(run.Enter(selected));
            });
        }

        // 누르기를 막지 않는 안내. 첫 지도의 1회 안내가 없으면 11·21층 첫 지도의 구간 특성을 알린다.
        private void VMapNotice(int next)
        {
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 19, 541, 500, 88);
                return;
            }
            string line = StoryBook.Line("map.floor" + next);
            if (line.Length > 0)
            {
                VP(19, 590, 500, 40, VInk, VGold);
                VT(29, 590, 480, 40, line, 19, VWhite);
            }
        }

        private void VMapView(int selected)
        {
            VP(VMapRect.x - 2, VMapRect.y - 2, VMapRect.width + 4, VMapRect.height + 4, new Color(.04f, .09f, .17f, .78f));
            // 회전해 그리는 선은 그룹으로 자를 수 없어 지도 창에 맞춰 직접 자른 뒤 칸보다 먼저 그린다.
            VMapPaths(selected);
            GUI.BeginGroup(VMapRect);
            try
            {
                int first = MapFirstFloor;
                int last = MapLastFloor;
                for (int floor = first - 1; floor <= last; floor++)
                {
                    VMapFloor(floor, selected);
                }
                VMapGate();
                // 층 번호는 칸 뒤에 가려지지 않도록 마지막에 그린다.
                for (int floor = first; floor <= last; floor++)
                {
                    VMapFloorLabel(floor);
                }
            }
            finally
            {
                GUI.EndGroup();
            }
            int next = run.NextFloor;
            string landmark = next > run.Floor + 1 ? $"{next - 1}층까지 거래 유지  ·  다음 {next}층" :
                $"다음 보스  {(next + 9) / 10 * 10}층";
            landmark += $"  ·  목표 {Voyage.FinalFloor}층";
            // 멀리 볼 때는 가운데로 모인 칸과 층 번호를 덮지 않도록 안내 폭을 줄인다.
            float note = vMapZoom < MapTapZoom ? 140 : 300;
            VP(20, 199, note, 38, VInk);
            VT(26, 199, note - 12, 38, landmark, 19, VGold);
            VP(20, 636, note, 32, VInk);
            VT(26, 636, note - 12, 32, $"{MapFirstFloor}~{MapLastFloor}층 전체 공개", 17, VMute);
            if (vMapZoom < MapTapZoom)
            {
                VLink(VMapRect.x, VMapRect.y, VMapRect.width, VMapRect.height, "지도확대", () => MapZoomAt(vPressed, 1));
            }
            VB(528, 199, 54, 54, "+", () => MapZoomAt(VMapRect.center, vMapZoom * 1.35f), false, true, VMint, 30);
            VB(528, 259, 54, 54, "−", () => MapZoomAt(VMapRect.center, vMapZoom / 1.35f), false, true, VMint, 30);
            VB(528, 319, 54, 54, "전체", MapShowAll, false, true, VMint, 17);
            VB(528, 379, 54, 54, "현재", MapFocus, false, true, VMint, 17);
        }

        // 지도 좌표에서 칸의 중심. 줄이 반듯하지 않게 시드로 정한 만큼 조금 어긋나게 놓는다.
        private Vector2 MapNodePoint(int floor, int node)
        {
            // 구간 아래 줄(출항 지점·이전 보스)은 한 칸이다. 이전 구간의 지도는 만들지 않는다.
            int count = floor < MapFirstFloor ? 1 : run.MapStops(floor).Length;
            float y = MapFloorY(floor);
            if (count == 1)
            {
                return new Vector2(MapWidth / 2, y);
            }
            float spacing = Mathf.Min(150, MapHalfSpan * 2 / (count - 1));
            uint hash = unchecked((uint)run.Seed * 0x9E3779B9u ^ (uint)(floor * 7919 + node * 104729) * 0x85EBCA6Bu);
            hash ^= hash >> 15;
            float room = count > 3 ? 6 : 24;
            float x = MapWidth / 2 + (node - (count - 1) / 2f) * spacing + (hash % 101 / 50f - 1) * room;
            return new Vector2(x, y + ((hash >> 8) % 101 / 50f - 1) * 22);
        }

        // 다음 층 선택지의 위치. 이전 방식으로 저장한 선택지는 지도의 칸 대신 한 줄로 따로 놓는다.
        private Vector2 MapChoicePoint(int choice)
        {
            int next = run.NextFloor;
            if (run.OnChart)
            {
                return MapNodePoint(next, run.NextNodes()[choice]);
            }
            float x = MapWidth / 2 + (choice - (run.Routes.Length - 1) / 2f) * 150;
            return new Vector2(x, MapFloorY(next));
        }

        // 지금 서 있거나 지나온 위치. 다음 층의 출발점은 항상 정해진다.
        private Vector2 MapStandPoint(int floor) =>
            MapNodePoint(floor, floor < MapFirstFloor ? 0 : run.Position(floor));

        private void VMapPaths(int selected)
        {
            int first = MapFirstFloor;
            int last = MapLastFloor;
            int next = run.NextFloor;
            bool onChart = run.OnChart;
            float thin = Mathf.Max(2, 4 * vMapZoom);

            if (onChart || next != first)
            {
                int count = run.MapStops(first).Length;
                for (int i = 0; i < count; i++)
                {
                    VMapLine(MapNodePoint(first - 1, 0), MapNodePoint(first, i), VLine, thin);
                }
            }
            for (int floor = first; floor < last; floor++)
            {
                // 보스 앞 층의 모든 칸은 휴식을 거쳐 보스로 이어진다.
                if (floor == last - 1)
                {
                    for (int i = 0; i < run.MapStops(floor).Length; i++)
                    {
                        VMapLine(MapNodePoint(floor, i), MapGatePoint, VLine, thin);
                    }
                    VMapLine(MapGatePoint, MapNodePoint(last, 0), VLine, thin);
                    continue;
                }
                if (!onChart && (floor == next - 1 || floor == next))
                {
                    continue;
                }
                int[][] links = run.ChartAt(floor).Links[floor - first];
                for (int i = 0; i < links.Length; i++)
                {
                    foreach (int j in links[i])
                    {
                        VMapLine(MapNodePoint(floor, i), MapNodePoint(floor + 1, j), VLine, thin);
                    }
                }
            }
            // 지나온 경로. 이전 저장처럼 칸을 모르는 층은 잇지 않는다.
            for (int floor = first - 1; floor < next - 1; floor++)
            {
                bool known = (floor < first || run.Step(floor) >= 0) && run.Step(floor + 1) >= 0;
                if (known)
                {
                    VMapLine(MapStandPoint(floor), MapStandPoint(floor + 1), VMint, Mathf.Max(3, 8 * vMapZoom));
                }
            }
            if (run.RestGate)
            {
                VMapLine(MapStandPoint(next - 1), MapGatePoint, VGold, Mathf.Max(2.5f, 6 * vMapZoom));
                return;
            }
            Vector2 from = MapStandPoint(next - 1);
            if (next == last)
            {
                if (run.Step(next - 1) >= 0)
                {
                    VMapLine(from, MapGatePoint, VMint, Mathf.Max(3, 8 * vMapZoom));
                }
                from = MapGatePoint;
            }
            for (int i = 0; i < run.Routes.Length; i++)
            {
                Vector2 point = MapChoicePoint(i);
                VMapLine(from, point, i == selected ? VGold : VMute, Mathf.Max(2.5f, 6 * vMapZoom));
                if (!onChart && next < last)
                {
                    foreach (int j in run.ChartAt(next).Links[next - first][run.NodeOf(i)])
                    {
                        VMapLine(point, MapNodePoint(next + 1, j), VLine, thin);
                    }
                }
            }
        }

        private void VMapLine(Vector2 from, Vector2 to, Color color, float width)
        {
            Vector2 a = MapToView(from);
            Vector2 b = MapToView(to);
            if (!MapClip(ref a, ref b))
            {
                return;
            }
            a += VMapRect.position;
            b += VMapRect.position;
            Vector2 along = b - a;
            Matrix4x4 old = GUI.matrix;
            float angle = Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(a.x, a.y), Quaternion.Euler(0, 0, angle), Vector3.one);
            VC(0, -width / 2, along.magnitude, width, color);
            GUI.matrix = old;
        }

        // 선분을 지도 창(창 기준 좌표) 안으로 자른다. 창 밖에만 있으면 false다.
        private static bool MapClip(ref Vector2 a, ref Vector2 b)
        {
            float enter = 0;
            float leave = 1;
            Vector2 along = b - a;
            float[] slope = { -along.x, along.x, -along.y, along.y };
            float[] room = { a.x, VMapRect.width - a.x, a.y, VMapRect.height - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Approximately(slope[i], 0))
                {
                    if (room[i] < 0)
                    {
                        return false;
                    }
                    continue;
                }
                float cut = room[i] / slope[i];
                if (slope[i] < 0)
                {
                    enter = Mathf.Max(enter, cut);
                }
                else
                {
                    leave = Mathf.Min(leave, cut);
                }
            }
            if (enter > leave)
            {
                return false;
            }
            Vector2 start = a;
            a = start + along * enter;
            b = start + along * leave;
            return true;
        }

        private void VMapFloor(int floor, int selected)
        {
            float y = MapToView(new Vector2(0, MapFloorY(floor))).y;
            if (y < -100 || y > VMapRect.height + 100)
            {
                return;
            }
            // 보스 앞 휴식을 지나면 현재 위치는 층이 아닌 휴식 칸이다.
            bool current = floor == run.Floor && !run.BeforeBoss;
            if (floor < MapFirstFloor)
            {
                Texture2D origin = floor == 0 || current ? vRun.CoverCrest : VNode(StopKind.Boss);
                string name = floor == 0 ? current ? "출항 지점" : "출항" : current ? "현재 · 보스" : "지나온 · 보스";
                VMapNode(MapNodePoint(floor, 0), origin, name, current ? VMint : VLine);
                return;
            }
            int next = run.NextFloor;
            Color dim = new Color(1, 1, 1, .3f);
            // 휴식을 거치기 전의 보스는 아직 누를 수 없는 앞 칸이다.
            bool locked = run.RestGate && floor == next;
            if (floor == next && !locked && !run.OnChart)
            {
                VMapChoices(selected);
                return;
            }
            StopKind[] stops = run.MapStops(floor);
            int[] reach = floor == next ? run.NextNodes() : Array.Empty<int>();
            int taken = current ? run.Position(floor) : floor < next ? run.Step(floor) : -1;
            for (int i = 0; i < stops.Length; i++)
            {
                Vector2 point = MapNodePoint(floor, i);
                string name = VStops[(int)stops[i]];
                if (floor > next || locked)
                {
                    VMapNode(point, VNode(stops[i]), name, stops[i] == StopKind.Boss ? VRed : VLine);
                }
                else if (i == taken)
                {
                    string label = current ? "현재 · " : floor > run.Floor ? "거래 유지 · " : "지나온 · ";
                    VMapNode(point, current ? vRun.CoverCrest : VNode(stops[i]), label + name, VMint);
                }
                else if (floor < next || Array.IndexOf(reach, i) < 0)
                {
                    // 지나쳤거나 지금 위치에서 이어지지 않는 칸은 흐리게 남긴다.
                    VMapNode(point, VNode(stops[i]), name, VLine, dim);
                }
            }
            if (floor == next && !locked)
            {
                VMapChoices(selected);
            }
        }

        // 층 번호가 없는 보스 앞 휴식 칸.
        private void VMapGate()
        {
            Vector2 point = MapGatePoint;
            if (run.RestGate && run.NextFloor == MapLastFloor)
            {
                VMapNode(point, VNode(StopKind.Rest), "보스 앞 휴식", VGold);
                VMapLink(point, 0);
            }
            else if (run.BeforeBoss)
            {
                VMapNode(point, vRun.CoverCrest, "현재 · 보스 앞", VMint);
            }
            else
            {
                VMapNode(point, VNode(StopKind.Rest), "보스 앞 휴식", VLine);
            }
        }

        // 가장 왼쪽 칸보다 왼쪽에 둔다. 화면 밖으로 밀리면 왼쪽 끝에 붙인다.
        private Rect MapFloorLabelRect(int floor)
        {
            Vector2 column = MapToView(new Vector2(MapLeftEdge, MapFloorY(floor)));
            float left = column.x - MapNodeSize / 2 - 6 - 52;
            return new Rect(Mathf.Max(2, left), column.y - 12, 52, 24);
        }

        private void VMapFloorLabel(int floor)
        {
            int next = run.NextFloor;
            Rect area = MapFloorLabelRect(floor);
            if (area.yMax < 0 || area.y > VMapRect.height)
            {
                return;
            }
            VT(area.x, area.y, area.width, area.height, $"{floor}층", 16, floor == next ? VGold : VMute);
        }

        private void VMapChoices(int selected)
        {
            for (int i = 0; i < run.Routes.Length; i++)
            {
                int index = i;
                StopKind stop = run.Routes[i];
                Vector2 point = MapChoicePoint(i);
                VMapNode(point, VNode(stop), VStops[(int)stop], i == selected ? VGold : VMint);
                VMapLink(point, index);
            }
        }

        // 누르는 영역은 지도 창 안으로 잘라 창 밖의 버튼과 겹치지 않게 한다.
        private void VMapLink(Vector2 content, int index)
        {
            Vector2 view = MapToView(content);
            Rect area = new Rect(view.x - 44 * vMapZoom, view.y - 40 * vMapZoom, 88 * vMapZoom, 100 * vMapZoom);
            float left = Mathf.Max(0, area.xMin);
            float top = Mathf.Max(0, area.yMin);
            float width = Mathf.Min(VMapRect.width, area.xMax) - left;
            float height = Mathf.Min(VMapRect.height, area.yMax) - top;
            if (vMapZoom >= MapTapZoom && width > 0 && height > 0)
            {
                VLink(VMapRect.x + left, VMapRect.y + top, width, height, "길" + index, () => vOption = index);
            }
        }

        private void VMapNode(Vector2 content, Texture2D icon, string label, Color rim, Color? tint = null)
        {
            Vector2 view = MapToView(content);
            float size = MapNodeSize;
            VP(view.x - size / 2, view.y - size / 2, size, size, VInk, rim);
            VPic(icon, view.x - size * .4f, view.y - size * .4f, size * .8f, size * .8f, ScaleMode.ScaleToFit, tint);
            if (vMapZoom >= .7f)
            {
                VT(view.x - 46 * vMapZoom, view.y + size / 2, 92 * vMapZoom, 26 * vMapZoom, label,
                    Mathf.RoundToInt(18 * vMapZoom), rim == VLine ? VMute : rim);
            }
        }
    }
}
