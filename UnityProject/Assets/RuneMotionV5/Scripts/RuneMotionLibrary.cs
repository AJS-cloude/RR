using UnityEngine;

namespace RuneMotionV5
{
    public sealed class RuneMotionLibrary : ScriptableObject
    {
        public RuneMotionSheet[] sheets;

        public RuneMotionSheet Find(string id)
        {
            if (sheets != null)
                foreach (RuneMotionSheet sheet in sheets)
                    if (sheet && sheet.id == id) return sheet;
            return null;
        }
    }
}
