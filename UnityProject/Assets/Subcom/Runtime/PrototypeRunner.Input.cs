using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private const float DragThreshold = 18f;
        private int GetCellIndex(Vector2 position)
        {
            int column = Mathf.FloorToInt((position.x - BoardX) / TileSize);
            int row = Mathf.FloorToInt((position.y - BoardY) / TileSize);
            return puzzleBoard.Contains(column, row) ? row * puzzleBoard.Width + column : -1;
        }

        private void HandleInput()
        {
            Event inputEvent = Event.current;
            if (isResolvingBoard || !battleModel.CanMatch)
            {
                pressedTileIndex = -1;
                return;
            }

            if (inputEvent.type == EventType.MouseDown && inputEvent.button == 0)
            {
                int tileIndex = GetCellIndex(inputEvent.mousePosition);
                if (tileIndex >= 0)
                {
                    pressedTileIndex = tileIndex;
                    pointerDownPosition = inputEvent.mousePosition;
                    inputEvent.Use();
                }
            }

            if (inputEvent.type != EventType.MouseUp || inputEvent.button != 0 || pressedTileIndex < 0)
            {
                return;
            }

            int sourceIndex = pressedTileIndex;
            pressedTileIndex = -1;
            Vector2 drag = inputEvent.mousePosition - pointerDownPosition;
            if (drag.magnitude > DragThreshold)
            {
                HandleTileDrag(sourceIndex, drag);
            }
            else if (GetCellIndex(inputEvent.mousePosition) == sourceIndex)
            {
                HandleTileTap(sourceIndex);
            }

            inputEvent.Use();
        }

        private void HandleTileDrag(int sourceIndex, Vector2 drag)
        {
            int column = sourceIndex % puzzleBoard.Width;
            int row = sourceIndex / puzzleBoard.Width;
            // 대각선 입력도 더 길게 움직인 한 축의 인접 타일로 처리합니다.
            if (Mathf.Abs(drag.x) > Mathf.Abs(drag.y))
            {
                column += drag.x > 0 ? 1 : -1;
            }
            else
            {
                row += drag.y > 0 ? 1 : -1;
            }

            if (puzzleBoard.Contains(column, row))
            {
                TrySwapTiles(sourceIndex, row * puzzleBoard.Width + column);
            }

            selectedTileIndex = -1;
        }

        private void HandleTileTap(int tileIndex)
        {
            if (selectedTileIndex >= 0 && selectedTileIndex != tileIndex)
            {
                int sourceIndex = selectedTileIndex;
                selectedTileIndex = -1;
                TrySwapTiles(sourceIndex, tileIndex);
            }
            else
            {
                selectedTileIndex = selectedTileIndex == tileIndex ? -1 : tileIndex;
            }
        }
    }
}
