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
            private static readonly Vector2[] MaceOffset =
            {
                new(-21, -11), new(-9, -9), new(4, -17), new(8, -21), new(9, -17), new(8, -12), new(6, -10)
            };
            private static readonly Vector2[] StaffOffset =
            {
                new(-22, -8), new(-13, -7), new(1, -19), new(5, -23), new(6, -19), new(5, -13), new(4, -10)
            };
            private static readonly Vector2[] SpearOffset =
            {
                new(-20, -11), new(-9, -10), new(4, -22), new(9, -27), new(10, -21), new(7, -14), new(7, -11)
            };

            public static Vector2 FlashOffset(WeaponKind kind, int frame)
            {
                if (frame < 0 || frame >= 7)
                {
                    return Vector2.zero;
                }
                switch (kind)
                {
                    case WeaponKind.Mace:
                        return MaceOffset[frame];
                    case WeaponKind.Staff:
                        return StaffOffset[frame];
                    case WeaponKind.Spear:
                        return SpearOffset[frame];
                    case WeaponKind.Sword:
                        return Vector2.zero;
                }
                // 원거리 섬광은 반동 뒤 총구가 제자리로 돌아올 때까지 3프레임 진행한다.
                Vector2 correction = kind switch
                {
                    WeaponKind.Pistol => new Vector2(6, -8),
                    WeaponKind.SubmachineGun => new Vector2(10, -9),
                    WeaponKind.SniperRifle => new Vector2(18, -18),
                    WeaponKind.AssaultRifle => new Vector2(18, -11),
                    WeaponKind.Bow => new Vector2(17, -10),
                    WeaponKind.Shotgun => new Vector2(12, -14),
                    _ => new Vector2(13, -11)
                };
                return correction + new Vector2(frame * 5, frame * 6);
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
