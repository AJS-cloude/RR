using UnityEngine;

namespace RuneMotionV5
{
    // The manual importer stores the sliced sprites as sub-assets of this file.
    public sealed class RuneMotionSheet : ScriptableObject
    {
        public const int BaseFps = 24;
        public int fps = BaseFps;
        public int[] rates;
        public string id;
        public bool loop;
        public int[] events;
        public int hitDelay;
        public Sprite[] frames;
        // 그림을 참조하지 않고 시간과 칸 배치만 담은 시트의 칸 수. 그림은 쓰는 쪽이 따로 읽는다.
        public int cells;
        private const int Columns = 8;
        private const int Cell = 128;
        public bool HasPictures => frames != null && frames.Length > 0;
        public int Count => HasPictures ? frames.Length : cells;
        public Vector2Int GridSize => new Vector2Int(Columns * Cell, (Count + Columns - 1) / Columns * Cell);

        private int Wrap(int index)
        {
            index = Mathf.Max(0, index);
            return loop ? index % Count : Mathf.Min(index, Count - 1);
        }

        /// <summary>시트 안에서 프레임이 차지하는 칸. 왼쪽 아래가 원점이다.</summary>
        public Rect FrameRect(int index)
        {
            index = Wrap(index);
            return HasPictures ? frames[index].rect :
                new Rect(index % Columns * Cell, GridSize.y - (index / Columns + 1) * Cell, Cell, Cell);
        }

        public Sprite Frame(int index)
        {
            return HasPictures ? frames[Wrap(index)] : null;
        }
    }
}
