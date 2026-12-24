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
        // 위 한 줄(y 187~219)은 보스·공개 범위 안내 자리라 지도 창에서 뺀다.
        private static readonly Rect VMapRect = new(12, 224, 576, 452);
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
            // 안내가 위에 놓이면 다음 칸을 그 아래로 내리고, 아래에 놓이면 지금 칸을 그 위로 올린다.
            vMapCenter = new Vector2(MapWidth / 2, MapTargetY + (MapTargetIsTop ? 130 : 66));
            ClampMap();
        }

        // 다음 칸이 구간 맨 윗부분(휴식 관문·보스)이다.
        private bool MapTargetIsTop => run.RestGate || run.NextFloor == MapLastFloor;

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
    }
}
