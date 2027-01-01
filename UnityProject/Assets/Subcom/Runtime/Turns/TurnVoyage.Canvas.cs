using System;
using System.Collections.Generic;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly Color VInk = new Color32(10, 24, 43, 255);
        private static readonly Color VSlate = new Color32(26, 48, 75, 255);
        private static readonly Color VLine = new Color32(74, 105, 134, 255);
        private static readonly Color VGold = new Color32(255, 203, 101, 255);
        private static readonly Color VMint = new Color32(104, 243, 211, 255);
        private static readonly Color VWhite = new Color32(255, 245, 222, 255);
        private static readonly Color VRed = new Color32(255, 144, 122, 255);
        private static readonly Color VMute = new Color32(170, 196, 216, 255);
        private static readonly Color[] VGrades = { VWhite, new Color32(136, 240, 156, 255),
            new Color32(118, 196, 255, 255), new Color32(222, 163, 255, 255), VGold };
        private static readonly string[] VDiff = { "쉬움", "일반", "어려움", "최고" };
        private static readonly string[] VElements = { "바람", "물", "대지", "화염", "번개" };
        private static readonly string[] VRunes = { "Wind", "Water", "Earth", "Fire", "Lightning" };
        private static readonly string[] VFlasks = { "PotionHealth", "PotionAmmo", "PotionCleanse", "PotionAttack", "PotionDefense" };
        // area는 누르는 자리, art는 호버로 밝힐 그린 자리다.
        private readonly List<(Rect area, string title, Action invoke, Rect art)> vActions = new();
        private readonly GUIContent vCaption = new();
        private GUIStyle vText;
        private Texture2D VI(string key) => FightImage(key);
        private static Rect VR(float x, float y, float w, float h) => new Rect(x, y, w, h);
        private static void VC(float x, float y, float w, float h, Color color)
        {
            GUI.DrawTexture(VR(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }

        private static void VP(float x, float y, float w, float h, Color color, Color? rim = null)
        {
            Color border = rim ?? VLine;
            VC(x + 6, y, w - 12, h, border);
            VC(x, y + 6, w, h - 12, border);
            VC(x + 7, y + 2, w - 14, h - 4, color);
            VC(x + 2, y + 7, w - 4, h - 14, color);
        }

        private static void VPic(Texture texture, float x, float y, float w, float h,
            ScaleMode mode = ScaleMode.ScaleToFit, Color? tint = null)
        {
            if (texture)
            {
                GUI.DrawTexture(VR(x, y, w, h), texture, mode, true, 0, tint ?? Color.white, 0, 0);
            }
        }

        // Complete 그림은 모서리 틀뿐이라 선택 표시에는 안에 체크를 겹쳐 그린다.
        private void VCheck(float x, float y, float size)
        {
            VPic(VI("Complete"), x, y, size, size);
            float unit = size / 12;
            for (int i = 0; i < 8; i++)
            {
                int row = i < 3 ? 3 + i : 7 - i;
                VC(x + unit * (1.65f + i), y + unit * (2.65f + row), unit * 1.7f, unit * 1.7f, VMint);
            }
        }

        private void VT(float x, float y, float w, float h, string text, int size = 24,
            Color? tint = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            vText ??= new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold, clipping = TextClipping.Clip, padding = new RectOffset(), wordWrap = false
            };
            vCaption.text = text;
            vText.alignment = align;
            vText.fontSize = size;
            vText.normal.textColor = tint ?? VWhite;
            float width = vText.CalcSize(vCaption).x;
            if (width > w)
            {
                vText.fontSize = Mathf.Max(14, Mathf.FloorToInt(size * w / width));
            }
            // GUI.Label은 마우스를 올리면 스킨의 hover 글자색을 쓴다. 호버 상태 없이 그려 글자를 바꾸지 않는다.
            vText.Draw(VR(x, y, w, h), vCaption, false, false, false, false);
        }

        // 터치 기기는 뗀 자리에 표시가 남으므로 마우스가 있는 환경에서만 호버를 보인다.
        private static bool HoverShown => !Application.isMobilePlatform;
        private static readonly Color HoverTint = new(1, 1, 1, .14f);

        // 나중에 추가한 버튼이 먼저 눌리므로 같은 순서로 찾는다. 지도 전체의 확대 영역은 칠하지 않는다.
        private Rect? VHoverArea(Vector2 point)
        {
            for (int i = vActions.Count - 1; i >= 0; i--)
            {
                var item = vActions[i];
                if (item.area.Contains(point))
                {
                    // 넓은 판정 자리는 올려놓아도 칠하지 않는다.
                    return item.title is "지도확대" or "창밖" or "창안" ? null : item.art;
                }
            }
            return null;
        }

        private static void DrawHover(Rect? area, float corner = 6)
        {
            if (HoverShown && area.HasValue)
            {
                GUI.DrawTexture(area.Value, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, HoverTint, 0, corner);
            }
        }

        private void VLink(float x, float y, float w, float h, string id, Action invoke, Rect? art = null)
        {
            if (invoke != null)
            {
                Rect area = VR(x, y, w, h);
                vActions.Add((area, id, invoke, art ?? area));
            }
        }

        private void VB(float x, float y, float w, float h, string title, Action action,
            bool primary = false, bool enabled = true, Color? color = null, int size = 24)
        {
            Color edge = color ?? (primary ? VGold : VMint);
            bool held = vHeld && VReachable(title) && VR(x, y, w, h).Contains(vPressed);
            VP(x, y, w, h, !enabled ? VSlate : primary || held ? edge : VSlate, enabled ? edge : VLine);
            VT(x + 9, y, w - 18, h, title, size, !enabled ? VMute : primary || held ? VInk : edge);
            if (enabled)
            {
                VLink(x, y, w, h, title, action);
            }
        }

        // 그림은 그대로 두고 누르는 자리만 넓힌 버튼. 호버는 그림 자리만 밝힌다.
        private void VWide(Rect art, Rect touch, string title, Action action, Color? color, int size, bool primary = false)
        {
            VB(art.x, art.y, art.width, art.height, title, null, primary, true, color, size);
            VLink(touch.x, touch.y, touch.width, touch.height, title, action, art);
        }

        private void VHeader(string title, Action back = null, string note = null)
        {
            VC(0, 0, 600, 100, VInk);
            VC(0, 98, 600, 2, VLine);
            if (back != null)
            {
                VWide(VR(17, 17, 74, 65), VR(0, 0, 100, 100), "‹", back, VWhite, 43);
            }
            else
            {
                VPic(vRun.CoverCrest, 26, 21, 57, 57, ScaleMode.ScaleToFit, VGold);
            }
            VT(110, 0, 380, 98, title, 34);
            if (note != null)
            {
                VT(472, 0, 116, 98, note, 21, VMint);
            }
            else if (run.Active)
            {
                VWide(VR(504, 17, 77, 65), VR(500, 0, 100, 100), "메뉴", () => Go(Leaf.Continue), VMute, 21);
            }
        }

        private void VFoot(string label, Action tap, bool enabled = true)
        {
            VB(24, 1088, 552, 85, label, tap, true, enabled, null, 30);
        }

        private void VStatus(float y)
        {
            VP(18, y, 564, 64, VInk);
            VPic(VI("Heart"), 29, y + 12, 40, 40);
            VT(77, y, 130, 64, $"{run.Hp} / {run.MaxHp}", 24);
            VT(216, y, 188, 64, $"FEVER  {run.Fever}/150", 21, VMint);
            VPic(VI("Gold"), 423, y + 12, 40, 40);
            VT(469, y, 93, 64, run.Gold.ToString("N0"), 24, VGold);
        }
    }
}
