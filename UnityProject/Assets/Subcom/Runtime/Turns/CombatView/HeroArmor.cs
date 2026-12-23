using UnityEngine;

namespace Subcom.Turns
{
    /// <summary>전투 규루에 겹쳐 그리는 흉갑과 어깨 보호대. 원본의 몸, 손, 무기 그림은 바꾸지 않는다.</summary>
    internal sealed class HeroArmor
    {
        private readonly int tier;
        private readonly Texture2D breastplate;
        private readonly Texture2D shoulder;

        // 128셀 SD에 맞춘 크기다.
        public HeroArmor(int armorTier)
        {
            tier = armorTier;
            Color32 trim = tier switch
            {
                1 => new Color32(213, 220, 235, 255),
                2 => new Color32(102, 230, 156, 255),
                3 => new Color32(95, 186, 255, 255),
                4 => new Color32(207, 140, 255, 255),
                _ => new Color32(255, 203, 81, 255)
            };
            Color32[] colors =
            {
                new(0, 0, 0, 0), new(30, 18, 42, 255), new(49, 38, 69, 255),
                new(88, 74, 105, 255), trim, new(255, 240, 186, 255), new(81, 255, 231, 255)
            };
            breastplate = Plate(colors,
                "0110000000110", "1431111111341", "1334433344331", "1233345433321",
                "0123366633210", "0123346433210", "0122434322210", "0142222222410",
                "0124444444210", "0012222222100", "0001111111000");
            shoulder = Plate(colors,
                "000011111000", "001145544110", "014443334441", "143332223341",
                "143222222341", "145444444431", "122222222210", "011111111100");
        }

        public void Release()
        {
            Object.Destroy(shoulder);
            Object.Destroy(breastplate);
        }

        /// <summary>frame은 공격 클립의 프레임이며 대기 중에는 -1이다. shots는 그 클립의 발사 프레임이다.</summary>
        public void Draw(Vector2 center, float heroSize, AttackMotion motion, int frame, int[] shots)
        {
            Vector2 chestAt = new(65, 56);
            Vector2 shoulderAt = new(57, 53);
            if (frame >= 0 && motion.Swing)
            {
                // 힘 모으기, 내려찍기, 전진과 복귀에 맞춰 두 기준점이 독립적으로 움직인다.
                if (frame >= 4 && frame <= 6)
                {
                    shoulderAt = new Vector2(60, 50);
                    chestAt = new Vector2(66, 59);
                }
                else if (frame >= 7 && frame <= 12)
                {
                    shoulderAt = new Vector2(52, 56);
                    chestAt = new Vector2(55, 63);
                }
                else if (frame >= 13 && frame <= 18)
                {
                    shoulderAt = new Vector2(59, 62);
                    chestAt = new Vector2(56, 66);
                }
            }
            else if (frame >= 3 && shots != null && shots.Length > 0 && frame <= shots[shots.Length - 1] + 4)
            {
                chestAt = new Vector2(57, 57);
                shoulderAt = new Vector2(56, 50);
                if (motion.Recoil && System.Array.Exists(shots, shot => frame == shot + 1 || frame == shot + 2))
                {
                    chestAt.x -= 7;
                    shoulderAt.x -= 8;
                }
            }
            float scale = heroSize / 128;
            Vector2 origin = center - Vector2.one * (64 * scale);
            GUI.DrawTexture(new Rect(origin + (chestAt - new Vector2(6, 5)) * scale, new Vector2(13, 11) * scale), breastplate);
            float size = tier > 2 ? 14 : 11;
            GUI.DrawTexture(new Rect(origin + (shoulderAt - new Vector2(6, 4)) * scale, new Vector2(size, size * 2 / 3) * scale), shoulder);
        }

        private static Texture2D Plate(Color32[] colors, params string[] rows)
        {
            int width = rows[0].Length;
            Color32[] pixels = new Color32[width * rows.Length];
            for (int y = 0; y < rows.Length; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[(rows.Length - 1 - y) * width + x] = colors[rows[y][x] - '0'];
                }
            }
            var plate = new Texture2D(width, rows.Length, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            plate.SetPixels32(pixels);
            plate.Apply(false, true);
            return plate;
        }
    }
}
