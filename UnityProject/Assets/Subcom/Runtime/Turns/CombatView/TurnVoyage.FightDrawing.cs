using System.Collections.Generic;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly Color FightInk = new Color32(9, 21, 39, 255);
        private static readonly Color FightNavy = new Color32(19, 37, 62, 255);
        private static readonly Color FightCream = new Color32(255, 244, 212, 255);
        private static readonly Color FightGold = new Color32(255, 206, 105, 255);
        private static readonly Color FightAqua = new Color32(112, 255, 227, 255);
        private static readonly Color FightGrey = new Color32(188, 210, 229, 255);
        private static readonly Color FightCoral = new Color32(255, 144, 117, 255);
        private readonly Dictionary<string, Texture2D> fightImages = new();
        private readonly GUIContent fightContent = new();
        private GUIStyle fightLabel;

        private Texture2D FightImage(string id)
        {
            if (!fightImages.TryGetValue(id, out Texture2D image))
            {
                image = Art("UI/Turn1219/" + id);
                fightImages.Add(id, image);
            }
            return image;
        }

        private static void FightBox(Rect box, Color color, float radius = 0)
        {
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, radius);
        }

        private static void FightPicture(Texture2D image, Rect box)
        {
            if (image != null)
            {
                GUI.DrawTexture(box, image, ScaleMode.ScaleToFit);
            }
        }

        private void FightIcon(string id, float x, float y, float size)
        {
            FightPicture(FightImage(id), new Rect(x, y, size, size));
        }

        private static Rect FightCenter(Vector2 center, float size)
        {
            return new Rect(center.x - size / 2, center.y - size / 2, size, size);
        }

        private void PrepareFightLabel()
        {
            fightLabel ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(),
                clipping = TextClipping.Clip,
                richText = false,
                fontStyle = FontStyle.Bold
            };
        }

        private float FightTextWidth(string value, int size)
        {
            PrepareFightLabel();
            fightLabel.wordWrap = false;
            fightLabel.fontSize = size;
            fightContent.text = value;
            return fightLabel.CalcSize(fightContent).x;
        }

        private void FightText(Rect box, string value, int size, Color color, bool wrap = false)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }
            PrepareFightLabel();
            fightLabel.wordWrap = wrap;
            fightLabel.fontSize = size;
            fightContent.text = value;
            if (wrap)
            {
                while (fightLabel.fontSize > 14 && fightLabel.CalcHeight(fightContent, box.width) > box.height)
                {
                    fightLabel.fontSize--;
                }
            }
            else
            {
                float width = fightLabel.CalcSize(fightContent).x;
                if (width > box.width)
                {
                    fightLabel.fontSize = Mathf.Max(11, Mathf.FloorToInt(size * box.width / width));
                }
            }
            // 호버 상태 없이 그린다. GUI.Label은 마우스를 올리면 그림자까지 hover 글자색이 되어 겹쳐 보인다.
            if (color != FightInk)
            {
                fightLabel.normal.textColor = new Color32(3, 10, 25, 245);
                var shadow = new Rect(box.x + 1, box.y + 2, box.width, box.height);
                fightLabel.Draw(shadow, fightContent, false, false, false, false);
            }
            fightLabel.normal.textColor = color;
            fightLabel.Draw(box, fightContent, false, false, false, false);
        }

        // 가변 창·예고판·버튼의 픽셀 모서리는 부품 원본의 보존 폭을 사용한다.
        private void FightFrame(string id, Rect box, float edge = 13, int source = 36)
        {
            Texture2D image = FightImage(id);
            if (image == null)
            {
                FightBox(box, FightNavy);
                return;
            }
            edge = Mathf.Min(edge, Mathf.Min(box.width, box.height) / 2);
            float u = source / (float)image.width;
            float v = source / (float)image.height;
            for (int j = 0; j < 3; j++)
            {
                float y = j == 0 ? box.y : box.y + edge;
                float sy = j == 0 ? 1 - v : v;
                if (j == 2)
                {
                    y = box.yMax - edge;
                    sy = 0;
                }
                for (int i = 0; i < 3; i++)
                {
                    float x = i == 0 ? box.x : box.x + edge;
                    float sx = i == 0 ? 0 : u;
                    if (i == 2)
                    {
                        x = box.xMax - edge;
                        sx = 1 - u;
                    }
                    Rect dst = new(x, y, i == 1 ? box.width - 2 * edge : edge, j == 1 ? box.height - 2 * edge : edge);
                    Rect uv = new(sx, sy, i == 1 ? 1 - 2 * u : u, j == 1 ? 1 - 2 * v : v);
                    GUI.DrawTextureWithTexCoords(dst, image, uv, true);
                }
            }
        }

        private void FightButton(Rect box, string label, bool enabled = true, bool primary = true)
        {
            string frame = primary ? "Action" : "Secondary";
            Color color = primary ? FightInk : FightCream;
            FightFrame(enabled ? frame : "Disabled", box, 15, 32);
            box.xMin += 12;
            box.xMax -= 12;
            FightText(box, label, 23, enabled ? color : FightGrey);
        }

        private void FightGauge(Rect box, string fill, float ratio)
        {
            FightBox(box, FightInk);
            box.width *= Mathf.Clamp01(ratio);
            if (box.width > 0)
            {
                GUI.DrawTexture(box, FightImage(fill));
            }
        }
    }
}
