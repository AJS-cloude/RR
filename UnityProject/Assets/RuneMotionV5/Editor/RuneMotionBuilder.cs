#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RuneMotionV5.Editor
{
    public static class RuneMotionBuilder
    {
        private const string ArtRoot = "Assets/Subcom/Art";
        private const string Source = ArtRoot + "/Animations";
        internal const string Output = ArtRoot + "/Generated";
        internal const string LibraryPath = Output + "/Library.asset";
        private const string Menu = "Tools/Rune Motion V5/Build Sprite Sheets and Clips";

        // Field names match the portable motion.json.
#pragma warning disable 0649
        [Serializable] private sealed class Manifest { public int fps; public Entry[] clips; }
        [Serializable] private sealed class Entry
        {
            public string id, file;
            public int w, h, cols, count, fps;
            public int[] rates;
            public float pivotX, pivotY;
            public bool loop;
            public int[] events;
            public int hitDelay;
        }
#pragma warning restore 0649

        // Verify the complete V5 set before creating anything. A family FX sheet is
        // named after the family, so a suffix test for "/Swing" would miss 20 sheets.
        private static Dictionary<string, Entry> ExpectedSheets()
        {
            var result = new Dictionary<string, Entry>(StringComparer.Ordinal);
            var normal = new[] { 24 };
            var fast = new[] { 48, 60, 72 };
            void Add(string id, int size, bool variable = false, int delay = 0, params int[] events)
            {
                result.Add(id, new Entry {
                    count = size, loop = id.EndsWith("/Idle", StringComparison.Ordinal),
                    fps = variable ? 60 : 24, rates = variable ? fast : normal,
                    events = events, hitDelay = delay
                });
            }

            var families = new HashSet<string>(StringComparer.Ordinal);
            foreach (RuneMotionPreview.Model model in Enum.GetValues(typeof(RuneMotionPreview.Model)))
            {
                string hero = "Hero/" + model + "/";
                Add(hero + "Idle", 48);
                string family = RuneMotionPreview.SwingFamily(model);
                if (family != null)
                {
                    families.Add(family);
                    Add(hero + "Swing", 24, true, 2, 8);
                    Add("Layer/" + model + "/Swing", 24, true);
                }
                else
                {
                    Add(hero + "Shot1", 24, false, 1, 6);
                    Add(hero + "Shot3", 38, false, 1, 6, 13, 20);
                    Add(hero + "Shot5", 52, false, 1, 6, 13, 20, 27, 34);
                    Add(hero + "Shot8", 73, false, 1, 6, 13, 20, 27, 34, 41, 48, 55);
                }
            }
            foreach (string part in new[] { "Base", "Face", "Hair", "Head1", "Upper2", "Forearm", "Cuff3", "Hand3" })
                Add("Layer/" + part + "/Swing", 24, true);
            foreach (string target in Enum.GetNames(typeof(RuneMotionPreview.Target)))
            {
                Add("Enemy/" + target + "/Idle", 48);
                Add("Enemy/" + target + "/Hurt", 12);
            }
            foreach (string element in Enum.GetNames(typeof(RuneMotionPreview.Element)))
            {
                string fx = "FX/" + element + "/";
                Add(fx + "Flash", 3);
                Add(fx + "Impact", 6);
                foreach (string family in families) Add(fx + family, 7, true);
            }
            return result;
        }

        private static Manifest ReadManifest()
        {
            Manifest data = JsonUtility.FromJson<Manifest>(File.ReadAllText(Source + "/motion.json"));
            if (data == null || data.fps != RuneMotionSheet.BaseFps || data.clips == null || data.clips.Length == 0)
                throw new InvalidDataException("Expected a 24 fps motion.json with clips.");
            var expected = ExpectedSheets();
            foreach (Entry e in data.clips)
            {
                if (e == null || string.IsNullOrEmpty(e.id) ||
                    !expected.TryGetValue(e.id, out Entry spec) || e.file != "Sheets/" + e.id + ".png")
                    throw new InvalidDataException("Missing, duplicate or invalid sheet ID/path: " + e?.id);
                expected.Remove(e.id);
                if (!File.Exists(Source + "/" + e.file))
                    throw new FileNotFoundException("Source sheet is missing: " + e.file);
                if (e.w != 128 || e.h != 128 || e.cols < 1 || e.cols > 128 ||
                    e.pivotX != 64 || e.pivotY != 100 || e.count != spec.count || e.loop != spec.loop)
                    throw new InvalidDataException("Invalid cell settings: " + e.id);
                if (e.rates == null || e.fps != spec.fps || !e.rates.SequenceEqual(spec.rates))
                    throw new InvalidDataException("Invalid playback rates: " + e.id);
                if (e.events == null) e.events = Array.Empty<int>();
                if (e.hitDelay != spec.hitDelay || !e.events.SequenceEqual(spec.events))
                    throw new InvalidDataException("Invalid event timing: " + e.id);
            }
            if (expected.Count != 0)
                throw new InvalidDataException("Missing V5 sheet: " + expected.Keys.First());
            return data;
        }

        [MenuItem(Menu, true)]
        private static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            !EditorApplication.isCompiling && !EditorApplication.isUpdating;

        [MenuItem(Menu)]
        public static void Build()
        {
            if (!CanBuild()) return;
            if (Directory.Exists(Output) || File.Exists(Output) || File.Exists(Output + ".meta") ||
                AssetDatabase.IsValidFolder(Output))
            {
                Debug.LogError(Output + " already exists. Build stopped without overwriting it.");
                return;
            }
            try
            {
                Manifest data = ReadManifest();
                MakeFolder(ArtRoot, "Generated");
                foreach (string folder in new[] { "Textures", "Sprites", "World", "UI" })
                    MakeFolder(Output, folder);
                var library = ScriptableObject.CreateInstance<RuneMotionLibrary>();
                library.sheets = new RuneMotionSheet[data.clips.Length];
                int total = 0, clipCount = 0;
                for (int i = 0; i < data.clips.Length; i++)
                {
                    Entry entry = data.clips[i];
                    EditorUtility.DisplayProgressBar("Rune Motion V5", entry.id, (float)i / data.clips.Length);
                    string key = entry.id.Replace('/', '_');
                    Texture2D texture = ImportCopy(entry, key);
                    RuneMotionSheet sheet = Slice(entry, texture, key);
                    library.sheets[i] = sheet;
                    total += sheet.Count;
                    foreach (int rate in sheet.rates)
                    {
                        string clipKey = sheet.rates.Length == 1 ? key : key + "_" + rate + "fps";
                        MakeClip(sheet, clipKey, "World", typeof(SpriteRenderer), rate);
                        MakeClip(sheet, clipKey, "UI", typeof(Image), rate);
                        clipCount += 2;
                    }
                }
                AssetDatabase.CreateAsset(library, LibraryPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"Rune Motion V5: {data.clips.Length} sheets, {total} frames, " +
                    $"{clipCount} clips in {Output}.", library);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                Debug.LogError("Build stopped. Check the error and any partial output in " + Output);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        private static void MakeFolder(string parent, string name)
        {
            string guid = AssetDatabase.CreateFolder(parent, name);
            if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != parent + "/" + name)
                throw new IOException("Could not create folder: " + parent + "/" + name);
        }

        private static Texture2D ImportCopy(Entry e, string key)
        {
            string path = Output + "/Textures/" + key + ".png";
            File.Copy(Source + "/" + e.file, path, false);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (!importer) throw new InvalidDataException("No PNG importer: " + path);
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            int width = e.w * e.cols;
            int height = e.h * ((e.count + e.cols - 1) / e.cols);
            importer.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
            foreach (string platform in new[] { "Standalone", "Android", "iPhone" })
                importer.ClearPlatformTextureSettings(platform);
            var settings = importer.GetDefaultPlatformTextureSettings();
            settings.format = TextureImporterFormat.RGBA32;
            settings.maxTextureSize = importer.maxTextureSize;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!tex || tex.width != width || tex.height != height ||
                tex.filterMode != FilterMode.Point || tex.mipmapCount != 1 || tex.format != TextureFormat.RGBA32)
                throw new InvalidDataException("Imported dimensions or pixel settings differ: " + path);
            return tex;
        }

        private static RuneMotionSheet Slice(Entry e, Texture2D tex, string key)
        {
            var sheet = ScriptableObject.CreateInstance<RuneMotionSheet>();
            sheet.id = e.id;
            sheet.fps = e.fps;
            sheet.rates = e.rates;
            sheet.loop = e.loop;
            sheet.events = e.events;
            sheet.hitDelay = e.hitDelay;
            sheet.frames = new Sprite[e.count];
            AssetDatabase.CreateAsset(sheet, Output + "/Sprites/" + key + ".asset");
            Vector2 pivot = new Vector2(e.pivotX / e.w, 1f - e.pivotY / e.h);
            for (int i = 0; i < e.count; i++)
            {
                int x = (i % e.cols) * e.w;
                int y = tex.height - (i / e.cols + 1) * e.h;
                Sprite sprite = Sprite.Create(tex, new Rect(x, y, e.w, e.h), pivot, 96f, 0, SpriteMeshType.FullRect);
                if (!sprite) throw new InvalidDataException("Cannot slice: " + e.id);
                sprite.name = key + "_" + i.ToString("D3");
                AssetDatabase.AddObjectToAsset(sprite, sheet);
                sheet.frames[i] = sprite;
            }
            EditorUtility.SetDirty(sheet);
            AssetDatabase.SaveAssetIfDirty(sheet);
            return sheet;
        }

        private static void MakeClip(RuneMotionSheet sheet, string key, string folder, Type target, float fps)
        {
            var clip = new AnimationClip { name = key, frameRate = fps };
            // The last real frame gets exactly 1/fps s, without creating an extra sprite.
            var keys = new ObjectReferenceKeyframe[sheet.Count + 1];
            for (int i = 0; i <= sheet.Count; i++)
            {
                keys[i].time = i / fps;
                keys[i].value = sheet.Frame(i);
            }
            var binding = EditorCurveBinding.PPtrCurve("", target, "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = sheet.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Output + "/" + folder + "/" + key + ".anim");
        }
    }
}
#endif
