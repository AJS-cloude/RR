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
        public int Count => frames == null ? 0 : frames.Length;

        public Sprite Frame(int index)
        {
            int length = Count;
            if (length == 0) return null;
            index = Mathf.Max(0, index);
            return frames[loop ? index % length : Mathf.Min(index, length - 1)];
        }
    }
}
