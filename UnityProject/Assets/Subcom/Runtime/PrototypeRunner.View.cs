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
            // 끝 타격을 보여 주는 동안 결과 버튼 입력은 열지 않습니다.
            if (ShowingFinalImpact)
            {
                DrawFight();
                return;
            }

            switch (page)
            {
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
                case Page.Manage: DrawInventory(false); break;
                case Page.Upgrade: DrawInventory(true); break;
                case Page.Rest:
                case Page.Bonus: DrawStop(); break;
                case Page.Prize: DrawPrize(); break;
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
            Picture(art?.Icons[id], x, y, size, size);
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
            Color fill = accent ?? Slate;
            if (!active)
            {
                fill = Panel;
            }
            else if (area.Contains(Event.current.mousePosition))
            {
                fill = Color.Lerp(fill, Color.white, .13f);
            }

            Box(x, y, w, h, Color.Lerp(fill, Ink, .45f), 14);
            Box(x, y, w, h - 5, fill, 14);
            Color foreground = active ? Color.white : Faint;
            if (active && accent.HasValue)
            {
                foreground = Ink;
            }

            Text(x, y - 2, w, h, value, size, foreground, true);
            return active && GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private static void Bar(float x, float y, float w, float ratio, Color color, float height = 12)
        {
            Box(x, y, w, height, Ink, 5);
            Box(x, y, w * Mathf.Clamp01(ratio), height, color, 5);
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
            if (Button(18, 20, 102, 68, "이전", null, true, 23))
            {
                notice = "";
                page = back;
            }

            Text(118, 12, 320, 78, title, 31, null, true);
            if (gems)
            {
                Icon(1, 410, 38, 32);
                Text(442, 25, 77, 55, profile.Gems.ToString(), 21, Aqua);
                if (Button(521, 20, 61, 68, "+", Gold))
                {
                    gemReturn = page;
                    page = Page.Gems;
                }
            }
        }

        private static string ElementName(Element e) => Elements[(int)e];
    }
}
