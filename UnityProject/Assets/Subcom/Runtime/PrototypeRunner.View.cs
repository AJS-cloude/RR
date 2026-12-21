using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private const float CanvasWidth = 600;
        private const float CanvasHeight = 1200;
        private const float BoardY = 576;
        private const float BoardX = 20;
        private const float BoardWidth = 560;
        private const float BoardHeight = 560;
        private float TileSize => BoardWidth / puzzleBoard.Width;

        private static readonly Color Ink = new Color32(13, 23, 44, 255);
        private static readonly Color Panel = new Color32(26, 43, 69, 247);
        private static readonly Color Slate = new Color32(48, 71, 103, 255);
        private static readonly Color Aqua = new Color32(84, 233, 200, 255);
        private static readonly Color Gold = new Color32(255, 205, 100, 255);
        private static readonly Color Faint = new Color32(176, 200, 223, 255);
        private static readonly Color Coral = new Color32(255, 125, 120, 255);
        private static readonly Color[] ElementColors = { Aqua, new Color32(104, 192, 255, 255),
            new Color32(223, 162, 99, 255), Coral, Gold };
        private static readonly string[] Elements = { "풍", "수", "지", "화", "뇌" };
        private static readonly string[] Grades = { "일반", "희귀", "레어", "유니크", "레전드" };
        private static readonly string[] Modes = { "일반", "고수", "초고수" };
        private GUIStyle textStyle;

        private void OnGUI()
        {
            if (profile == null || puzzleBoard == null)
            {
                return;
            }

            textStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(),
                wordWrap = false,
                richText = false
            };
#if SUBCOM_BATTLE_ART_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (Event.current.type == EventType.Repaint)
            {
                ReviewRepaints++;
            }
#endif
            Matrix4x4 matrix = GUI.matrix;
            Color tint = GUI.color;
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / CanvasWidth, safe.height / CanvasHeight);
            if (scale <= 0)
            {
                return;
            }

            float x = safe.center.x - CanvasWidth * scale / 2;
            float y = Screen.height - safe.center.y - CanvasHeight * scale / 2;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y), Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                Box(0, 0, 600, 1200, Ink, 0);
                RenderPage();
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = tint;
            }
        }

        private void RenderPage()
        {
            if (savePending)
            {
                Slice(uiArt.Modal, 25, 374, 550, 397);
                Center(460, notice, 24, Coral);
                if (Button(50, 580, 500, 92, "저장 다시 시도", Gold))
                {
                    RetryPendingSave();
                }
                return;
            }

            // 끝 타격을 보여 주는 동안 결과 버튼 입력은 열지 않습니다.
            if (ShowingFinalImpact)
            {
                DrawFight();
                return;
            }

            switch (page)
            {
                case Page.Cover: DrawCover(); break;
                case Page.Home: DrawHome(); break;
                case Page.Difficulty:
                case Page.Spin: DrawWheel(); break;
                case Page.Departure: DrawDeparture(); break;
                case Page.Equipment: DrawEquipment(); break;
                case Page.Collection: DrawCollection(); break;
                case Page.Armor: DrawArmor(); break;
                case Page.Passive: DrawPassives(); break;
                case Page.Map: DrawMap(); break;
                case Page.Battle: DrawFight(); break;
                case Page.Shop: DrawShop(); break;
                case Page.AdOptions: DrawAdOptions(); break;
                case Page.Manage: DrawInventory(false); break;
                case Page.Upgrade: DrawInventory(true); break;
                case Page.Rest:
                case Page.Bonus: DrawStop(); break;
                case Page.Prize: DrawPrize(); break;
                case Page.FirstChoice: DrawFirstChoice(); break;
                case Page.Victory:
                case Page.Defeat: DrawResult(); break;
                default: DrawDialog(); break;
            }
        }

        private static void Box(float x, float y, float w, float h, Color color, float radius = 12)
        {
            if (w > 0 && h > 0)
            {
                GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                    true, 0, color, 0, radius);
            }
        }

        private static void Picture(Texture2D sprite, float x, float y, float w, float h, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            if (sprite != null)
            {
                GUI.DrawTexture(new Rect(x, y, w, h), sprite, mode);
            }
        }

        private void Icon(int id, float x, float y, float size = 48)
        {
            if (id == 1)
            {
                TintedPicture(uiArt.Gem, x, y, size, size, Aqua);
                return;
            }
            Picture(art?.Icons[id], x, y, size, size);
        }

        private static void TintedPicture(Texture2D texture, float x, float y, float w, float h,
            Color color, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            Color previous = GUI.color;
            GUI.color = color;
            Picture(texture, x, y, w, h, mode);
            GUI.color = previous;
        }

        // SpriteIndex의 테두리 폭을 보존해 긴 버튼에서도 모서리와 금속 장식이 늘어나지 않게 합니다.
        private static void Slice(Texture2D texture, float x, float y, float w, float h, bool meter = false)
        {
            if (Event.current.type != EventType.Repaint || w <= 0 || h <= 0)
            {
                return;
            }

            float u = meter ? 9f / 36 : 33f / 96;
            float v = meter ? 9f / 24 : 33f / 96;
            float edge = Mathf.Min(meter ? 5 : 18, Mathf.Min(w, h) * .5f);
            for (int row = 0; row < 3; row++)
            {
                float top = row == 2 ? h - edge : row * edge;
                float height = row == 1 ? h - 2 * edge : edge;
                float bottomUv = row == 0 ? 1 - v : (2 - row) * v;
                float uvHeight = row == 1 ? 1 - 2 * v : v;
                if (height <= 0)
                {
                    continue;
                }
                for (int column = 0; column < 3; column++)
                {
                    float left = column == 2 ? w - edge : column * edge;
                    float width = column == 1 ? w - 2 * edge : edge;
                    float leftUv = column == 2 ? 1 - u : column * u;
                    float uvWidth = column == 1 ? 1 - 2 * u : u;
                    if (width > 0)
                    {
                        GUI.DrawTextureWithTexCoords(new Rect(x + left, y + top, width, height), texture,
                            new Rect(leftUv, bottomUv, uvWidth, uvHeight));
                    }
                }
            }
        }

        private void ArtPanel(float x, float y, float w, float h, Color? fill = null)
        {
            Box(x + 1, y + 1, w - 2, h - 2, fill ?? Panel, 16);
            Slice(uiArt.Card, x, y, w, h);
        }

        private void ArtSlot(float x, float y, float w, float h, bool selected = false)
        {
            Picture(selected ? uiArt.Focus : uiArt.Socket, x, y, w, h, ScaleMode.StretchToFill);
            if (!selected)
            {
                TintedPicture(uiArt.Frame, x, y, w, h, Faint, ScaleMode.StretchToFill);
            }
        }

        private void Divider(float x, float y, float w)
        {
            // 원본 840×60의 양끝과 중앙 마름모 사이 선은 축소해도 한 화면 픽셀 이상 유지합니다.
            float centerY = y + 9;
            float height = w * art.Divider.height / art.Divider.width;
            float thickness = Mathf.Max(1, 1f / GUI.matrix.m11);
            float inset = w * (34f / 840);
            float gap = w * (14f / 840);
            float length = w * .5f - inset - gap;
            Color brass = new Color32(210, 175, 115, 255);
            Box(x + inset, centerY - thickness * .5f, length, thickness, brass, 0);
            Box(x + w * .5f + gap, centerY - thickness * .5f, length, thickness, brass, 0);
            Picture(art.Divider, x, centerY - height * .5f, w, height);
        }

        private bool RoundButton(Texture2D icon, float x, float y, float size, Color color)
        {
            Rect area = new Rect(x, y, size, size);
            Color background = area.Contains(Event.current.mousePosition) ? Slate : Ink;
            Medallion(area.center.x, area.center.y, size, background, color);
            TintedPicture(icon, x + size * .22f, y + size * .22f, size * .56f, size * .56f, color);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private void Rune(Element element, float x, float y, float size)
        {
            Picture(battleArt.Runes[(int)element], x, y, size, size);
        }

        private void Text(float x, float y, float w, float h, string value, int size = 26,
            Color? color = null, bool strong = false)
        {
            textStyle.fontSize = size;
            textStyle.fontStyle = strong ? FontStyle.Bold : FontStyle.Normal;
            textStyle.normal.textColor = color ?? Color.white;
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(value))
            {
                return;
            }
            GUIContent label = new GUIContent(value);
            Vector2 measured = textStyle.CalcSize(label);
            float fit = Mathf.Min((w - 6) / Mathf.Max(1, measured.x), (h - 2) / Mathf.Max(1, measured.y));
            if (fit < 1)
            {
                textStyle.fontSize = Mathf.Max(12, Mathf.FloorToInt(size * fit));
            }
            GUI.Label(new Rect(x, y, w, h), label, textStyle);
        }

        private void Center(float y, string value, int size = 26, Color? color = null)
        {
            Text(10, y, 580, 56, value, size, color, true);
        }

        private bool Button(float x, float y, float w, float h, string value,
            Color? accent = null, bool active = true, int size = 26)
        {
            Rect area = new Rect(x, y, w, h);
            bool hovered = active && area.Contains(Event.current.mousePosition);
            bool primary = active && (accent == Gold || accent == BattleGold);
            Texture2D frame = uiArt.Navy;
            if (!active)
            {
                frame = uiArt.Disabled;
            }
            else if (primary)
            {
                frame = hovered ? uiArt.ActionDown : uiArt.Action;
            }
            else if (accent.HasValue || hovered)
            {
                frame = uiArt.Teal;
            }
            Slice(frame, x, y, w, h);
            Color foreground = active ? BattleWhite : Faint;
            if (primary)
            {
                foreground = Ink;
            }
            Text(x + 6, y, w - 12, h, value, size, foreground, true);
            return active && GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private void Bar(float x, float y, float w, float ratio, Color color, float height = 12,
            Texture2D fill = null)
        {
            Slice(uiArt.MeterTrack, x, y, w, height, true);
            float progress = w * Mathf.Clamp01(ratio);
            if (fill != null || color == Aqua)
            {
                Slice(fill ?? uiArt.Magic, x, y, progress, height, true);
            }
            else
            {
                Box(x, y, progress, height, color, height * .4f);
            }
        }

        private static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Matrix4x4 matrix = GUI.matrix;
            Vector2 vector = b - a;
            // 기기 여백과 화면 배율은 이미 바깥 행렬에 포함돼 있습니다.
            float angle = Mathf.Atan2(vector.y, vector.x) * Mathf.Rad2Deg;
            GUI.matrix = matrix * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, angle), Vector3.one);
            Box(0, -width / 2, vector.magnitude, width, color, 0);
            GUI.matrix = matrix;
        }

        private void BackHeader(string title, Page back, bool gems = false)
        {
            Box(0, 0, 600, 102, Ink, 0);
            TintedPicture(uiArt.Track, 0, 94, 600, 14, Gold, ScaleMode.StretchToFill);
            if (RoundButton(uiArt.Back, 21, 17, 68, BattleWhite))
            {
                notice = "";
                page = back;
            }

            Text(96, 12, gems ? 310 : 408, 78, title, 31, BattleWhite, true);
            if (gems)
            {
                Icon(1, 410, 38, 32);
                Text(442, 25, 77, 55, profile.Gems.ToString(), 21, Aqua);
                if (RoundButton(uiArt.Plus, 521, 21, 61, Gold))
                {
                    gemReturn = page;
                    page = Page.Gems;
                }
            }
        }

        private static string ElementName(Element e) => Elements[(int)e];
    }
}
