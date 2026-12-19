using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace RuneRoute.Editor
{
    /// <summary>실제 씬을 열지 않고 턴제 화면 합성본과 보스 원화를 검토합니다.</summary>
    public sealed class TurnArtReview : EditorWindow
    {
        private const string Parts = "Assets/Subcom/Art/UI/Turn1219";
        private const string Enemies = "Assets/Subcom/Art/Enemies/Turn1219";
        private const string Boss = Enemies + "/TideCrown.png";
        private const int FrameSize = 887;
        private static string ProjectDir => Path.GetDirectoryName(Application.dataPath);
        private static string ReviewDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../docs/turn1219"));
        private static string Screens => Path.Combine(ReviewDir, "screens");

        private string[] choices;
        private int selected;
        private Texture2D preview;
        private string error;

        [MenuItem("Tools/Rune Route/Turn UI 1219")]
        private static void Open()
        {
            GetWindow<TurnArtReview>("Turn UI 1219").minSize = new Vector2(320, 300);
        }

        private static string[] ScreenIds()
        {
            return Directory.GetFiles(Screens, "*.png")
                .Select(path => Path.GetFileNameWithoutExtension(path))
                .OrderBy(id => id, StringComparer.Ordinal).ToArray();
        }

        private void OnEnable() => Reload();
        private void OnDisable() => ReleasePreview();

        private void Reload()
        {
            string[] ids = Directory.Exists(Screens) ? ScreenIds() : Array.Empty<string>();
            choices = ids.Concat(new[] { "보스 원화 · 왼쪽", "보스 원화 · 오른쪽" }).ToArray();
            SelectImage(Mathf.Clamp(selected, 0, choices.Length - 1));
        }

        private void ReleasePreview()
        {
            if (preview != null)
            {
                DestroyImmediate(preview);
                preview = null;
            }
        }

        private void SelectImage(int index)
        {
            ReleasePreview();
            selected = index;
            error = null;
            try
            {
                preview = index < choices.Length - 2
                    ? LoadScreen(choices[index])
                    : LoadPng(Path.Combine(ProjectDir, Boss), FrameSize * 2, FrameSize, true);
            }
            catch (Exception exception)
            {
                error = exception.Message;
            }
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("이전", GUILayout.Width(52)))
                {
                    SelectImage((selected + choices.Length - 1) % choices.Length);
                }
                int index = EditorGUILayout.Popup(selected, choices);
                if (index != selected)
                {
                    SelectImage(index);
                }
                if (GUILayout.Button("다음", GUILayout.Width(52)))
                {
                    SelectImage((selected + 1) % choices.Length);
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                FolderButton("아이콘 폴더", Parts);
                FolderButton("보스 폴더", Enemies);
                if (GUILayout.Button("화면 설명 열기"))
                {
                    Application.OpenURL(new Uri(Path.Combine(ReviewDir, "index.html")).AbsoluteUri);
                }
                if (GUILayout.Button("새로고침"))
                {
                    Reload();
                }
            }

            if (choices.Length == 2)
            {
                EditorGUILayout.HelpBox("docs/turn1219/screens 폴더에서 합성본을 찾을 수 없습니다.", MessageType.Warning);
            }
            if (error != null)
            {
                EditorGUILayout.HelpBox(error, MessageType.Error);
                return;
            }

            Rect area = GUILayoutUtility.GetRect(1, 1, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            int frame = selected - (choices.Length - 2);
            if (frame < 0)
            {
                GUI.DrawTexture(area, preview, ScaleMode.ScaleToFit);
                return;
            }

            float size = Mathf.Min(area.width, area.height);
            var square = new Rect(0, 0, size, size) { center = area.center };
            GUI.DrawTextureWithTexCoords(square, preview, new Rect(frame * 0.5f, 0, 0.5f, 1));
        }

        private static void FolderButton(string label, string path)
        {
            if (GUILayout.Button(label))
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<DefaultAsset>(path);
                EditorGUIUtility.PingObject(Selection.activeObject);
            }
        }

        private static Texture2D LoadScreen(string id)
        {
            return LoadPng(Path.Combine(Screens, id + ".png"), 1080, 2400, false);
        }

        private static Texture2D LoadPng(string path, int width, int height, bool readable)
        {
            byte[] bytes = File.ReadAllBytes(path);
            byte[] signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (!bytes.Take(8).SequenceEqual(signature) || !texture.LoadImage(bytes, !readable) ||
                    texture.width != width || texture.height != height)
                {
                    throw new InvalidDataException($"Expected {width}×{height} PNG: {path}");
                }
                return texture;
            }
            catch
            {
                DestroyImmediate(texture);
                throw;
            }
        }

        /// <summary>배치 검증에서는 임포터를 변경하지 않고 누락 또는 오류를 예외로 보고합니다.</summary>
        public static void ValidateAll()
        {
            string[] ids = ScreenIds();
            string[] required = Enumerable.Range(1, 8).Select(i => $"F{i:00}")
                .Concat(Enumerable.Range(1, 12).Select(i => $"H{i:00}")).ToArray();
            foreach (string id in required.Except(ids))
            {
                throw new FileNotFoundException($"Missing turn screen: {id}.png");
            }
            foreach (string id in ids)
            {
                DestroyImmediate(LoadScreen(id));
            }

            string[] files = Directory.GetFiles(Path.Combine(ProjectDir, Parts), "*.png");
            foreach (string file in files)
            {
                ValidateSprite(Parts + "/" + Path.GetFileName(file));
            }
            string[] keys =
            {
                "Fire", "Water", "Wind", "Earth", "Lightning", "FreezeOverlay",
                "PotionHealth", "PotionAmmo", "PotionCleanse", "PotionAttack", "PotionDefense"
            };
            foreach (string key in keys.Except(files.Select(path => Path.GetFileNameWithoutExtension(path))))
            {
                throw new FileNotFoundException($"Missing turn icon: {key}.png");
            }
            if (files.Length < 39)
            {
                throw new InvalidDataException($"Expected at least 39 turn icons, found {files.Length}");
            }

            ValidateBoss();
            Debug.Log($"TURN_ART_1219_OK screens={ids.Length} parts={files.Length}");
        }

        private static void ValidateSprite(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (importer == null || sprite == null || importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single || importer.mipmapEnabled ||
                importer.alphaSource != TextureImporterAlphaSource.FromInput || !importer.alphaIsTransparency ||
                !importer.DoesSourceTextureHaveAlpha())
            {
                throw new InvalidDataException($"Expected single transparent sprite without mipmaps: {path}");
            }
            if (path != Boss && (importer.filterMode != FilterMode.Point || importer.wrapMode != TextureWrapMode.Clamp ||
                importer.textureCompression != TextureImporterCompression.Uncompressed))
            {
                throw new InvalidDataException($"Expected Point, Clamp, Uncompressed: {path}");
            }
        }

        private static void ValidateBoss()
        {
            ValidateSprite(Boss);
            var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(Boss);
            if (imported == null || imported.width != FrameSize * 2 || imported.height != FrameSize)
            {
                throw new InvalidDataException($"Expected two {FrameSize}×{FrameSize} frames: {Boss}");
            }

            var sheet = LoadPng(Path.Combine(ProjectDir, Boss), FrameSize * 2, FrameSize, true);
            try
            {
                for (int frame = 0; frame < 2; frame++)
                {
                    Color[] pixels = sheet.GetPixels(frame * FrameSize, 0, FrameSize, FrameSize);
                    if (!pixels.Any(pixel => pixel.a == 0) || !pixels.Any(pixel => pixel.a > 0))
                    {
                        throw new InvalidDataException($"Missing artwork or transparency in frame {frame + 1}: {Boss}");
                    }
                }
            }
            finally
            {
                DestroyImmediate(sheet);
            }
        }
    }
}
