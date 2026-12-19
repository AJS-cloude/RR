using System;
using System.Collections.Generic;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private readonly Dictionary<RuneMotionSheet, Texture2D> pixel84Heroes = new Dictionary<RuneMotionSheet, Texture2D>();
        private readonly Dictionary<Element, Texture2D> pixel84Fields = new Dictionary<Element, Texture2D>();

        private void CacheHeroSheet(RuneMotionSheet sheet)
        {
            if (sheet != null && !pixel84Heroes.ContainsKey(sheet))
            {
                pixel84Heroes.Add(sheet, Pixel84.LoadHero(sheet));
            }
        }

        private Texture2D GetPixel84Field(Element theme)
        {
            if (!pixel84Fields.TryGetValue(theme, out Texture2D field))
            {
                // 누락된 자산도 기억하여 매 프레임 다시 읽지 않습니다.
                field = Pixel84.BuildField(theme);
                pixel84Fields.Add(theme, field);
            }
            return field;
        }

        private void ReleasePixel84Artwork()
        {
            // Resources의 원화는 공유 자산입니다. 이 인스턴스가 조립한 배경만 파괴합니다.
            pixel84Heroes.Clear();
            foreach (Texture2D field in pixel84Fields.Values)
            {
                if (field != null)
                {
                    Destroy(field);
                }
            }
            pixel84Fields.Clear();
        }

        /// <summary>실제 전투와 에디터 검증에서 같은 시트와 타일 배치를 읽습니다.</summary>
        public static class Pixel84
        {
            private const int TileSize = 8;
            private const int AtlasColumns = 16;
            private const int Columns = 30;
            private const int Rows = 12;
            private const int Width = Columns * TileSize;
            private const int Height = Rows * TileSize;

            [Serializable]
            public sealed class FieldLayout
            {
                public int cols;
                public int rows;
                public int size;
                public int[] tiles;
                public int footY;
                public int edgeY;
            }

            // 128픽셀 셀에서 새 무기 끝과 V5.2 효과 중심의 차이. 원본의 발동과 타격 시각은 그대로 둔다.
            private static readonly Dictionary<WeaponKind, Vector2[]> FlashOffsets = new()
            {
                [WeaponKind.DoubleShotgun] = new Vector2[] { new(1, -26), new(14, -32), new(17, -26) },
                [WeaponKind.Shotgun] = new Vector2[] { new(3, -26), new(16, -33), new(19, -26) },
                [WeaponKind.SubmachineGun] = new Vector2[] { new(22, -27), new(10, -31), new(13, -25) },
                [WeaponKind.Pistol] = new Vector2[] { new(18, -27), new(6, -30), new(9, -24) },
                [WeaponKind.Carbine] = new Vector2[] { new(1, -26), new(14, -32), new(17, -26) },
                [WeaponKind.AssaultRifle] = new Vector2[] { new(5, -26), new(18, -33), new(21, -26) },
                [WeaponKind.SniperRifle] = new Vector2[] { new(9, -26), new(21, -34), new(25, -27) },
                [WeaponKind.Bow] = new Vector2[] { new(10, -22), new(15, -17), new(17, -13) },
                [WeaponKind.Mace] = new Vector2[]
                {
                    new(9, 7), new(7, 0), new(10, -18), new(13, -20), new(13, -18), new(11, 3), new(10, 1)
                },
                [WeaponKind.Spear] = new Vector2[]
                {
                    new(4, 1), new(3, -10), new(8, -34), new(15, -36), new(16, -31), new(12, -11), new(12, -11)
                },
                [WeaponKind.Staff] = new Vector2[]
                {
                    new(0, 6), new(-3, -7), new(3, -29), new(9, -32), new(10, -30), new(7, -9), new(7, -9)
                }
            };

            public static Vector2 FlashOffset(WeaponKind kind, int frame)
            {
                return FlashOffsets.TryGetValue(kind, out Vector2[] offsets) && frame >= 0 && frame < offsets.Length
                    ? offsets[frame]
                    : Vector2.zero;
            }

            public static Texture2D LoadHero(RuneMotionSheet sheet)
            {
                if (sheet == null || string.IsNullOrEmpty(sheet.id) ||
                    !sheet.id.StartsWith("Hero/", StringComparison.Ordinal) || sheet.Count == 0)
                {
                    return null;
                }

                Sprite first = sheet.Frame(0);
                if (first == null || first.texture == null)
                {
                    return null;
                }
                Texture2D pixels = Resources.Load<Texture2D>("Pixel84/" + sheet.id);
                if (pixels == null || pixels.width != first.texture.width || pixels.height != first.texture.height)
                {
                    return null;
                }
                return pixels;
            }

            public static string FieldPath(Element theme)
            {
                return "Pixel84/Fields/" + (theme == Element.Wind ? "Sky" : theme.ToString());
            }

            public static Texture2D BuildField(Element theme, bool keepReadable = false)
            {
                string path = FieldPath(theme);
                Texture2D atlas = Resources.Load<Texture2D>(path);
                TextAsset map = Resources.Load<TextAsset>(path);
                if (atlas == null || map == null || !atlas.isReadable || atlas.width != AtlasColumns * TileSize ||
                    atlas.height % TileSize != 0)
                {
                    return null;
                }

                FieldLayout layout;
                try
                {
                    layout = JsonUtility.FromJson<FieldLayout>(map.text);
                }
                catch (ArgumentException)
                {
                    return null;
                }
                if (layout == null || layout.cols != Columns || layout.rows != Rows || layout.size != TileSize ||
                    layout.tiles == null || layout.tiles.Length != Columns * Rows || layout.footY != 65 || layout.edgeY != 86)
                {
                    return null;
                }

                Color32[] pixels = AssembleTiles(atlas, layout.tiles);
                if (pixels == null)
                {
                    return null;
                }
                var field = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
                {
                    name = path,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                field.SetPixels32(pixels);
                field.Apply(false, !keepReadable);
                return field;
            }

            private static Color32[] AssembleTiles(Texture2D atlas, int[] tiles)
            {
                int capacity = atlas.height / TileSize * AtlasColumns;
                Color32[] source = atlas.GetPixels32();
                Color32[] pixels = new Color32[Width * Height];
                for (int i = 0; i < tiles.Length; i++)
                {
                    int tile = tiles[i];
                    if (tile < 0 || tile >= capacity)
                    {
                        return null;
                    }
                    // 지도와 아틀라스의 행 번호는 위쪽부터, Unity 픽셀 배열은 아래쪽부터 시작합니다.
                    int srcX = tile % AtlasColumns * TileSize;
                    int srcY = atlas.height - (tile / AtlasColumns + 1) * TileSize;
                    int dstX = i % Columns * TileSize;
                    int dstY = Height - (i / Columns + 1) * TileSize;
                    for (int line = 0; line < TileSize; line++)
                    {
                        Array.Copy(source, (srcY + line) * atlas.width + srcX,
                            pixels, (dstY + line) * Width + dstX, TileSize);
                    }
                }
                return pixels;
            }
        }
    }
}
