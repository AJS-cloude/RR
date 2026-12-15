using System;
using System.Collections.Generic;
using UnityEngine;
using RuneMotionV5;

namespace RuneRoute
{
    // Image IDs below are the stable numbers in the V5.2 art review.
    public sealed class ArtCatalog : ScriptableObject
    {
        [Serializable] public class Picture { public int id; public Sprite sprite; }
        [Serializable] public class Model
        {
            public string key, label;
            public int tier, cost;
            public Sprite icon;
            public RuneMotionPreview.Model Motion => (RuneMotionPreview.Model)Enum.Parse(typeof(RuneMotionPreview.Model), key);
        }

        public Picture[] pictures;
        public Model[] models;
        public RuneMotionPreview stage;
        public Sprite[] campfire;
        Dictionary<int, Sprite> index;
        public Sprite this[int id]
        {
            get
            {
                if (index == null)
                {
                    index = new Dictionary<int, Sprite>();
                    foreach (var p in pictures) index.Add(p.id, p.sprite);
                }
                return index[id];
            }
        }
    }
}
