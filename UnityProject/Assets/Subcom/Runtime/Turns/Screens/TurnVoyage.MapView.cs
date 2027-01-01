using System;
using UnityEngine;

namespace Subcom.Turns
{
    // 항로 지도 그리기. 좌표와 확대·이동은 TurnVoyage.Map.cs에 있다.
    public sealed partial class TurnVoyage
    {
        // 구간마다 하늘이 바뀐다. 보스를 이긴 층까지는 이전 구간의 하늘이다.
        private Texture2D VSky(int floor) =>
            vRun.Skies[Mathf.Clamp((floor - 1) / Voyage.SectionFloors, 0, vRun.Skies.Length - 1)];

        private void VMap()
        {
            VPic(VSky(run.NextFloor), 0, 80, 600, 826, ScaleMode.ScaleAndCrop);
            VC(0, 80, 600, 826, new Color(0, .05f, .15f, .26f));
            VMapHeader();
            VMapStatus();
            VMapSync();
            int next = run.NextFloor;
            int selected = Mathf.Clamp(vOption, 0, run.Routes.Length - 1);
            VMapView(selected);
            VMapNotice(next);
            bool gate = run.RestGate;
            int id = (int)(gate ? StopKind.Rest : run.Routes[selected]);
            TreasureKind treasure = gate ? TreasureKind.Mixed : run.TreasureAt(next, run.NodeOf(selected));
            string stopName = gate ? VStopName((StopKind)id, treasure) :
                VNodeName((StopKind)id, next, run.NodeOf(selected));
            VC(0, 906, 600, 294, VInk);
            VP(12, 910, 576, 72, VInk, VGold);
            VT(30, 912, 540, 36, $"{(gate ? "보스 앞" : next + "층")}    {stopName}", 24, VGold);
            // 진행 중인 전투가 있으면 지도는 살펴보기만 한다. 다시 출발해 전투를 새로 시작할 수 없다.
            string benefit = id == (int)StopKind.Special ? VTreasureInfo(treasure) : VBenefits[id];
            if (vMapPreview)
            {
                benefit = "진행 중인 전투가 있어 지도는 살펴보기만 할 수 있습니다";
            }
            else if (vArmed >= 0)
            {
                benefit = "순서를 바꿀 무기를 누르세요";
            }
            VT(30, 948, 540, 30, benefit, 22, VWhite);
            VWeaponBar(990, vMapPreview ? null : "정렬", VArrange);
            VWide(VR(18, 1112, 100, 64), VR(18, 1104, 100, 80), $"유물  {run.Relics.Count}", () => Go(Leaf.Relics), VMint, 20);
            VWide(VR(124, 1112, 100, 64), VR(124, 1104, 100, 80), "소모품", () => Go(Leaf.Supplies), VMint, 20);
            VWide(VR(230, 1112, 100, 64), VR(230, 1104, 100, 80), "가방", () => VOpenRunes(Leaf.Main, false), VMint, 20);
            if (vMapPreview)
            {
                VMapFoot("진행 중인 전투로 복귀", ResumeSavedFight, 22);
                return;
            }
            VMapFoot($"{stopName} 진입", () =>
            {
                if (vRouteTapped)
                {
                    run.MarkSeen(StoryTip.Map);
                }
                // 특수 전투는 장면과 보상을 먼저 보여 준다. 고른 칸은 vOption에 남는다.
                if (id == (int)StopKind.Special)
                {
                    Go(Leaf.SpecialEntry);
                    return;
                }
                vOption = 0;
                Done(run.Enter(selected));
            }, 24);
        }

        // 지도 창을 넓히려고 공용 머리글(100)보다 낮게 그린다.
        private void VMapHeader()
        {
            VC(0, 0, 600, 80, VInk);
            VC(0, 78, 600, 2, VLine);
            VPic(vRun.CoverCrest, 26, 14, 50, 50, ScaleMode.ScaleToFit, VGold);
            VT(100, 0, 390, 78, $"{VDiff[run.Difficulty]}  {VFloorName}  ·  {StoryBook.Region(run.NextFloor)}", 30);
            if (run.Active)
            {
                VWide(VR(506, 10, 76, 60), VR(500, 0, 100, 80), "메뉴", () => Go(Leaf.Continue), VMute, 21);
            }
        }

        // 상태와 목표를 한 칸에 두 줄로 모은다. 아랫줄의 보스·거래 문구는 VMapView가 쓴다.
        private void VMapStatus()
        {
            VP(12, 86, 576, 64, VInk);
            VPic(VI("Heart"), 24, 90, 28, 28);
            VT(58, 88, 130, 32, $"{run.Hp} / {run.MaxHp}", 22);
            VT(216, 88, 188, 32, $"FEVER  {run.Fever}/150", 20, VMint);
            VPic(VI("Gold"), 430, 90, 28, 28);
            VT(462, 88, 110, 32, run.Gold.ToString("N0"), 22, VGold);
        }

        // 그림은 낮게 두고 누르는 자리는 80을 지킨다. 무기 줄(~1083)과 24를 띄운다.
        private void VMapFoot(string label, Action tap, int size)
        {
            VWide(VR(340, 1110, 248, 68), VR(340, 1104, 248, 80), label, tap, null, size, true);
        }

        // 누르기를 막지 않는 안내. 첫 지도의 1회 안내가 없으면 11·21층 첫 지도의 구간 특성을 알린다.
        private void VMapNotice(int next)
        {
            // 첫 항로를 고르는 동안에는 화살표 안내가 대신한다.
            StoryTip? tip = vGuide == GuideRoute ? null : VTip();
            if (tip.HasValue)
            {
                // 폭 484는 오른쪽 아래 확대 버튼(x 508~) 왼쪽에서 끝난다.
                VTipPanel(tip.Value, 19, MapNoticeY(88), 484, 88);
                return;
            }
            // 이벤트에서 다음 칸으로 넘긴 효과를 잊지 않게 지역 안내보다 먼저 알린다.
            string line = VPendingEffects();
            line = line.Length > 0 ? line : StoryBook.Line("map.floor" + next);
            if (line.Length > 0)
            {
                float y = MapNoticeY(40);
                VP(19, y, 484, 40, VInk, VGold);
                VT(29, y, 464, 40, line, 19, VWhite);
            }
        }

        // 기본은 창 위쪽이다. 다음 칸이 맨 위이거나 확대·이동으로 칸을 덮게 되면 덜 가리는 쪽을 고른다.
        private float MapNoticeY(float height)
        {
            float top = VMapRect.y + 8;
            float bottom = VMapRect.yMax - height - 8;
            float first = MapTargetIsTop ? bottom : top;
            float second = MapTargetIsTop ? top : bottom;
            return MapNoticeCover(second, height) < MapNoticeCover(first, height) ? second : first;
        }

        // 다음 칸을 덮으면 2, 지금 칸을 덮으면 1을 더한다.
        private int MapNoticeCover(float y, float height)
        {
            bool coversNext = false;
            if (run.RestGate)
            {
                coversNext = MapNodeInBand(MapGatePoint, y, height);
            }
            else
            {
                for (int i = 0; i < run.Routes.Length; i++)
                {
                    coversNext |= MapNodeInBand(MapChoicePoint(i), y, height);
                }
            }
            Vector2 here = run.BeforeBoss ? MapGatePoint : MapStandPoint(run.NextFloor - 1);
            return (coversNext ? 2 : 0) + (MapNodeInBand(here, y, height, 26) ? 1 : 0);
        }

        // 칸과 이름표가 안내 띠와 겹치는지 본다. 칸 위의 띠(above)는 지금 칸에만 있다.
        private bool MapNodeInBand(Vector2 content, float y, float height, float above = 0)
        {
            float center = VMapRect.y + MapToView(content).y;
            float reach = MapNodeSize / 2;
            return center + reach + 26 * vMapZoom > y && center - reach - above * vMapZoom < y + height;
        }

        private void VMapView(int selected)
        {
            Rect map = VMapRect;
            // 구간의 하늘이 비치도록 테두리만 불투명하게 그린다.
            VC(map.x, map.y, map.width, map.height, new Color(.04f, .09f, .17f, .6f));
            VC(map.x - 2, map.y - 2, map.width + 4, 2, VLine);
            VC(map.x - 2, map.yMax, map.width + 4, 2, VLine);
            VC(map.x - 2, map.y, 2, map.height, VLine);
            VC(map.xMax, map.y, 2, map.height, VLine);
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
            // 칸을 가리지 않도록 지도 창 밖 위쪽 한 줄에 모은다.
            VT(24, 120, 390, 28, landmark, 20, VGold, TextAnchor.MiddleLeft);
            VT(418, 120, 160, 28, $"{MapFirstFloor}~{MapLastFloor}층 전체 공개", 18, VMute, TextAnchor.MiddleRight);
            if (vMapZoom < MapTapZoom)
            {
                VLink(VMapRect.x, VMapRect.y, VMapRect.width, VMapRect.height, "지도확대", () => MapZoomAt(vPressed, 1));
            }
            VB(508, 642, 80, 80, "+", () => MapZoomAt(VMapRect.center, vMapZoom * 1.35f), false, true, VMint, 30);
            VB(508, 730, 80, 80, "−", () => MapZoomAt(VMapRect.center, vMapZoom / 1.35f), false, true, VMint, 30);
            // 멀리 보고 있으면 지금 위치로, 아니면 구간 전체로 바꾸는 한 버튼이다.
            bool far = vMapZoom < MapTapZoom;
            VB(508, 818, 80, 80, far ? "현재" : "전체", far ? MapFocus : MapShowAll, false, true, VMint, 21);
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
            float room = count > 3 ? 6 : 12;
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
            // 매 프레임 선마다 부르므로 배열을 새로 만들지 않는다.
            Span<float> slope = stackalloc float[] { -along.x, along.x, -along.y, along.y };
            Span<float> room = stackalloc float[] { a.x, VMapRect.width - a.x, a.y, VMapRect.height - a.y };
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
                string name = VNodeName(stops[i], floor, i);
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
            float left = column.x - MapNodeSize / 2 - 6 - 64;
            return new Rect(Mathf.Max(2, left), column.y - 15, 64, 30);
        }

        private void VMapFloorLabel(int floor)
        {
            int next = run.NextFloor;
            Rect area = MapFloorLabelRect(floor);
            if (area.yMax < 0 || area.y > VMapRect.height)
            {
                return;
            }
            VT(area.x, area.y, area.width, area.height, $"{floor}층", 22, floor == next ? VGold : VMute);
        }

        private void VMapChoices(int selected)
        {
            for (int i = 0; i < run.Routes.Length; i++)
            {
                int index = i;
                StopKind stop = run.Routes[i];
                Vector2 point = MapChoicePoint(i);
                VMapNode(point, VNode(stop), VNodeName(stop, run.NextFloor, run.NodeOf(i)), i == selected ? VGold : VMint);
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
                VLink(VMapRect.x + left, VMapRect.y + top, width, height, "길" + index, () =>
                {
                    vOption = index;
                    vRouteTapped = true;
                });
            }
        }

        private void VMapNode(Vector2 content, Texture2D icon, string label, Color rim, Color? tint = null)
        {
            Vector2 view = MapToView(content);
            float size = MapNodeSize;
            VP(view.x - size / 2, view.y - size / 2, size, size, VInk, rim);
            VPic(icon, view.x - size * .4f, view.y - size * .4f, size * .8f, size * .8f, ScaleMode.ScaleToFit, tint);
            if (vMapZoom < .7f)
            {
                return;
            }
            Color ink = rim == VLine ? VMute : rim;
            int font = Mathf.RoundToInt(20 * vMapZoom);
            // '현재 · 일반 전투'는 칸 폭에 한 줄로 들어가지 않아 앞말을 칸 위에 따로 쓴다.
            int cut = label.IndexOf(" · ", StringComparison.Ordinal);
            if (cut >= 0)
            {
                Rect tag = new(view.x - 40 * vMapZoom, view.y - size / 2 - 24 * vMapZoom, 80 * vMapZoom, 24 * vMapZoom);
                VC(tag.x, tag.y, tag.width, tag.height, VInk);
                VT(tag.x, tag.y, tag.width, tag.height, label.Substring(0, cut), font, ink);
                label = label.Substring(cut + 3);
            }
            VT(view.x - 46 * vMapZoom, view.y + size / 2, 92 * vMapZoom, 26 * vMapZoom, label, font, ink);
        }
    }
}
