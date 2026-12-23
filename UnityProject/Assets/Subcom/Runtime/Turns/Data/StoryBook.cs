using System;
using System.Collections.Generic;
using UnityEngine;

namespace Subcom.Turns
{
    /// <summary>Resources/Story의 이야기 문구와 층별 지역을 읽는다. 게임 규칙에는 영향이 없다.</summary>
    public static class StoryBook
    {
        [Serializable]
        private sealed class Entry
        {
            public string key;
            public string[] text;
        }

        [Serializable]
        private sealed class Script
        {
            public Entry[] entries;
        }

        [Serializable]
        private sealed class Area
        {
            public int from;
            public int to;
            public string name;
        }

        [Serializable]
        private sealed class Atlas
        {
            public Area[] regions;
        }

        private static Dictionary<string, string[]> lines;
        private static Area[] areas;

        /// <summary>없는 열쇠는 빈 배열이다. 화면이 멈추지 않게 예외를 던지지 않는다.</summary>
        public static string[] Lines(string key)
        {
            if (lines == null)
            {
                lines = new Dictionary<string, string[]>();
                Script script = Read<Script>("Story/story");
                foreach (Entry entry in script?.entries ?? Array.Empty<Entry>())
                {
                    lines[entry.key] = entry.text;
                }
            }
            return lines.TryGetValue(key, out string[] text) ? text : Array.Empty<string>();
        }

        public static string Line(string key, int index = 0)
        {
            string[] text = Lines(key);
            return index >= 0 && index < text.Length ? text[index] : "";
        }

        public static string Region(int floor)
        {
            areas ??= Read<Atlas>("Story/regions")?.regions ?? Array.Empty<Area>();
            Area area = Array.Find(areas, a => floor >= a.from && floor <= a.to);
            return area?.name ?? "";
        }

        private static T Read<T>(string path) where T : class
        {
            var asset = Resources.Load<TextAsset>(path);
            if (!asset)
            {
                return null;
            }
            try
            {
                return JsonUtility.FromJson<T>(asset.text);
            }
            catch (ArgumentException error)
            {
                // 문구 파일이 깨져도 화면은 진행한다. 빈 값을 한 번만 만들고 다시 읽지 않는다.
                Debug.LogError($"[Story] {path}: {error.Message}");
                return null;
            }
        }
    }
}
