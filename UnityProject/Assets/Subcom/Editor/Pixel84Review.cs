using System;
using System.Collections.Generic;
using System.IO;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEditor;
using UnityEngine;
using Pixel84 = Subcom.PrototypeRunner.Pixel84;

namespace Subcom.Editor
{
    public static class Pixel84Review
    {
        private const string Root = "Assets/Subcom/Resources/";
        private const string MotionPath = "Assets/Subcom/Art/Animations/motion.json";

#pragma warning disable CS0649
        [Serializable]
        private sealed class MotionManifest
        {
            public Clip[] clips;
        }

        [Serializable]
        private sealed class Clip
        {
            public string id;
            public int w;
            public int h;
            public int cols;
            public int count;
            public int pivotX;
            public int pivotY;
        }
#pragma warning restore CS0649

        /// <summary>씬을 열거나 임포터를 수정하지 않고 런타임 로더의 결과를 검증합니다.</summary>
        public static void ValidateAll()
        {
            BattleArtwork battle = Resources.Load<BattleArtwork>("BattleArtwork");
            if (battle == null || battle.Library == null)
            {
                throw new InvalidDataException("BattleArtwork 모션 라이브러리 누락");
            }
            MotionManifest manifest = JsonUtility.FromJson<MotionManifest>(File.ReadAllText(MotionPath));
            var ids = new HashSet<string>(StringComparer.Ordinal);
            int frames = 0;
            foreach (Clip clip in manifest.clips)
            {
                if (!clip.id.StartsWith("Hero/", StringComparison.Ordinal))
                {
                    continue;
                }
                if (!ids.Add(clip.id))
                {
                    throw new InvalidDataException($"중복 시트: {clip.id}");
                }
                ValidateSheet(clip, battle.Library.Find(clip.id));
                frames += clip.count;
            }
            int files = Directory.GetFiles(Root + "Pixel84/Hero", "*.png", SearchOption.AllDirectories).Length;
            if (files != 144 || ids.Count != 144 || frames != 6504)
            {
                throw new InvalidDataException($"Hero 시트 수 불일치: {files} PNG, {ids.Count} clips, {frames} frames");
            }

            string[] fields = { "Sky", "Water", "Earth", "Fire", "Lightning" };
            for (int i = 0; i < fields.Length; i++)
            {
                ValidateField((Element)i, "Pixel84/Fields/" + fields[i]);
            }
            Debug.Log($"PIXEL84_OK sheets={files} frames={frames} fields={fields.Length}");
        }

        private static Texture2D ValidateImport(string key, bool hero)
        {
            string path = Root + key + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (importer == null || texture == null || importer.textureType != TextureImporterType.Default ||
                importer.mipmapEnabled || importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.filterMode != FilterMode.Point || importer.wrapMode != TextureWrapMode.Clamp ||
                texture.filterMode != FilterMode.Point || texture.wrapMode != TextureWrapMode.Clamp || texture.mipmapCount != 1)
            {
                throw new InvalidDataException($"Default, Point, Clamp, 무압축, 밉맵 없음 필요: {path}");
            }
            if (hero && (!importer.DoesSourceTextureHaveAlpha() || importer.alphaSource != TextureImporterAlphaSource.FromInput))
            {
                throw new InvalidDataException($"영웅 시트 투명도 누락: {path}");
            }
            if (!hero && (!importer.isReadable || !texture.isReadable))
            {
                throw new InvalidDataException($"아틀라스 픽셀 읽기 불가: {path}");
            }
            return texture;
        }

        private static void ValidateSheet(Clip clip, RuneMotionSheet sheet)
        {
            Texture2D texture = ValidateImport("Pixel84/" + clip.id, true);
            if (sheet == null || sheet.Count != clip.count || clip.w != 128 || clip.h != 128 ||
                clip.cols != 8 || clip.pivotX != 64 || clip.pivotY != 100 ||
                texture.width != clip.w * clip.cols || texture.height != (clip.count + clip.cols - 1) / clip.cols * clip.h ||
                Pixel84.LoadHero(sheet) != texture)
            {
                throw new InvalidDataException($"시트 경로·크기·프레임 수 오류: {clip.id}");
            }
            for (int i = 0; i < clip.count; i++)
            {
                Sprite frame = sheet.Frame(i);
                var rect = new Rect(i % clip.cols * clip.w, texture.height - (i / clip.cols + 1) * clip.h, clip.w, clip.h);
                var pivot = new Vector2(clip.pivotX, clip.h - clip.pivotY);
                if (frame == null || frame.rect != rect || frame.pivot != pivot)
                {
                    throw new InvalidDataException($"프레임 좌표·피벗 오류: {clip.id} [{i}]");
                }
            }
        }

        private static void ValidateField(Element theme, string key)
        {
            Texture2D atlas = ValidateImport(key, false);
            TextAsset map = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + key + ".json");
            if (map == null || Pixel84.FieldPath(theme) != key || Resources.Load<TextAsset>(key) != map ||
                Resources.Load<Texture2D>(key) != atlas)
            {
                throw new InvalidDataException($"속성별 지도·아틀라스 경로 오류: {key}");
            }
            Texture2D result = Pixel84.BuildField(theme, true);
            if (result == null)
            {
                throw new InvalidDataException($"전장 조립 실패: {key}");
            }
            try
            {
                if (result.width != 240 || result.height != 96 || result.filterMode != FilterMode.Point ||
                    result.wrapMode != TextureWrapMode.Clamp || result.mipmapCount != 1)
                {
                    throw new InvalidDataException($"전장 크기·필터 오류: {key}");
                }
                int[] ids = JsonUtility.FromJson<Pixel84.FieldLayout>(map.text).tiles;
                CheckPixels(result, atlas, ids);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(result);
            }
        }

        // 조립 코드와 독립적으로 좌상단 기준 모든 출력 픽셀을 원본 타일과 대조합니다.
        private static void CheckPixels(Texture2D result, Texture2D atlas, int[] ids)
        {
            Color32[] pixels = result.GetPixels32();
            Color32[] source = atlas.GetPixels32();
            for (int y = 0; y < result.height; y++)
            {
                for (int x = 0; x < result.width; x++)
                {
                    int id = ids[y / 8 * 30 + x / 8];
                    int u = id % 16 * 8 + x % 8;
                    int v = id / 16 * 8 + y % 8;
                    Color32 expected = source[(atlas.height - 1 - v) * atlas.width + u];
                    Color32 actual = pixels[(result.height - 1 - y) * result.width + x];
                    if (actual.a != 255 || actual.r != expected.r || actual.g != expected.g || actual.b != expected.b)
                    {
                        throw new InvalidDataException($"전장 타일 또는 불투명도 오류: {result.name} ({x}, {y})");
                    }
                }
            }
        }
    }
}
