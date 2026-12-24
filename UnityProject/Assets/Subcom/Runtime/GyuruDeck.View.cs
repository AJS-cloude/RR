using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    // 무기 체험 화면 그리기와 버튼.
    public sealed partial class GyuruDeck
    {
        private void OnGUI()
        {
            if (leaving)
            {
                return;
            }
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 600, safe.height / 1200);
            if (scale <= 0)
            {
                return;
            }
            float extra = Mathf.Clamp(safe.height / scale - 1200, 0, 160);
            float x = Mathf.Round(safe.center.x - 300 * scale);
            float y = Mathf.Round(Screen.height - safe.center.y - (600 + extra * .5f) * scale);
            Matrix4x4 saved = GUI.matrix;
            Color tint = GUI.color;
            GUI.matrix = Matrix4x4.TRS(new Vector3(x, y), Quaternion.identity, new Vector3(scale, scale, 1));
            try
            {
                float top = 194 + extra * .2f;
                float height = 576 + extra * .6f;
                if (Event.current.type == EventType.Repaint)
                {
                    DrawTitle(top);
                    DrawStage(top, height, scale);
                }
                if (Tap(new Rect(0, top, 600, height * 65 / 96 + 20)))
                {
                    PreviewAttack();
                }
                DrawPoseControls(top + height);
                DrawControls(top + height + extra * .06f);
            }
            finally
            {
                GUI.matrix = saved;
                GUI.color = tint;
            }
        }

        private void DrawTitle(float height)
        {
            float y = (height - 194) * .5f;
            Picture(title.CoverCrest, 273, y + 9, 54, 54, Gold);
            Picture(title.CoverTitle, 143, y + 65, 314, 80, Ivory);
            Picture(title.CoverEnglishTitle, 203, y + 154, 194, 19, Gold);
            Picture(ui.Wing, 106, y + 150, 50, 26, Gold);
            Picture(ui.Wing, 444, y + 150, 50, 26, Gold);
            Fill(new Rect(0, height - 3, 600, 3), Gold);
        }

        private void DrawStage(float top, float height, float scale)
        {
            GUI.color = Color.white;
            // 가로 일부만 잘라서 풍차가 인물 뒤에 가려지지 않도록 합니다. 세로는 96행을 전부 표시합니다.
            var uv = new Rect(.105f, 0, 600 * 96 / (height * 240), 1);
            GUI.DrawTextureWithTexCoords(new Rect(0, top, 600, height), fields[theme], uv, false);
            float feet = Mathf.Round((top + height * 65 / 96) * scale) / scale;
            float x = Mathf.Round(300 * scale) / scale;
            float pixel = Mathf.Max(1, Mathf.Floor((feet - top) * scale / 96)) / scale;
            pixel = Mathf.Min(pixel, 4.4f);
            Picture(battle.Shadow, x - 33 * pixel, feet - 3 * pixel, 66 * pixel, 7 * pixel, Color.white);
            var cell = new Rect(x - 64 * pixel, feet - 100 * pixel, 128 * pixel, 128 * pixel);
            if (pose != Pose.Armed)
            {
                // 원본은 위에서부터 앞·뒤·인사 3줄입니다. 무기를 든 셀과 발 피벗을 공유합니다.
                int column = Mathf.FloorToInt(elapsed * 6) % 8;
                var source = new Rect(column / 8f, (3 - (int)pose) / 3f, 1 / 8f, 1 / 3f);
                GUI.DrawTextureWithTexCoords(cell, turns, source);
                return;
            }
            RuneMotionSheet motion = attacking ? attack : idle;
            int frame = Mathf.FloorToInt(elapsed * motion.fps);
            int[] frames = attacking ? attackFrames : idleFrames;
            if (frames != null)
            {
                int index = motion.loop ? frame % frames.Length : Mathf.Min(frame, frames.Length - 1);
                DrawShowcaseFrame(cell, frames[index], pixel);
            }
            else
            {
                DrawFrame(motion.FrameRect(frame), attacking ? attackPixels : idlePixels, x, feet, pixel);
            }
            bool hasSwordTrail = (attackFrames != null || attackPixels != null) && weapon % 12 == (int)WeaponKind.Sword;
            if (attacking && flash != null && !hasSwordTrail)
            {
                float age = elapsed - attack.events[0] / (float)attack.fps;
                int offset = Mathf.FloorToInt(age * flash.fps);
                if (offset >= 0 && offset < flash.Count)
                {
                    var delta = Pixel84.FlashOffset((WeaponKind)(weapon % 12), offset) * pixel;
                    DrawFrame(flash.FrameRect(offset), flash.Frame(offset).texture, x + delta.x, feet + delta.y, pixel);
                }
            }
        }

        private void DrawShowcaseFrame(Rect cell, int value, float pixel)
        {
            Rect source = AtlasCell(value % BodyCount, BodyColumns);
            int dy = value / OffsetUnit - OffsetBias;
            Texture2D face = ArmedFace();
            if (dy == 0)
            {
                GUI.DrawTextureWithTexCoords(cell, bodies, source);
                DrawFace(cell, face, source);
            }
            else
            {
                // 하체를 63행부터 고정합니다. 호흡 중에도 허리가 벌어지지 않게 상체를 65행까지 그립니다.
                Rect legs = cell;
                legs.yMin += 63 * pixel;
                Rect lower = source;
                lower.yMax -= 63f / 128 * source.height;
                GUI.DrawTextureWithTexCoords(legs, bodies, lower);

                Rect torso = cell;
                torso.y += dy * pixel;
                torso.height = 65 * pixel;
                Rect upper = source;
                upper.yMin = source.yMax - 65f / 128 * source.height;
                GUI.DrawTextureWithTexCoords(torso, bodies, upper);
                DrawFace(torso, face, upper);
            }
            // 무기 셀에는 이미 상하 이동이 들어 있습니다.
            GUI.DrawTextureWithTexCoords(cell, weapons, AtlasCell(value / BodyCount % GearCount, GearColumns));
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            lastShowcaseRepaint = Time.frameCount;
#endif
        }

        // 표정 그림은 몸과 같은 칸을 쓰며 얼굴 밖은 투명하다. 무기보다 먼저 그린다.
        private static void DrawFace(Rect area, Texture2D face, Rect source)
        {
            if (face)
            {
                GUI.DrawTextureWithTexCoords(area, face, source);
            }
        }

        private static Rect AtlasCell(int index, int columns)
        {
            float size = 1f / columns;
            return new Rect(index % columns * size, (columns - 1 - index / columns) * size, size, size);
        }

        // 모든 모션 시트의 발 기준점은 왼쪽 아래에서 (64, 28)이다.
        private static void DrawFrame(Rect source, Texture2D atlas, float x, float feet, float pixel)
        {
            if (!atlas)
            {
                return;
            }
            var pivot = new Vector2(64, 28);
            Rect area = new Rect(x - pivot.x * pixel, feet - (source.height - pivot.y) * pixel,
                source.width * pixel, source.height * pixel);
            Rect uv = new Rect(source.x / atlas.width, source.y / atlas.height,
                source.width / atlas.width, source.height / atlas.height);
            GUI.DrawTextureWithTexCoords(area, atlas, uv);
        }

        private void DrawPoseControls(float bottom)
        {
            var portrait = new Rect(28, bottom - 147, 116, 116);
            var mood = new Rect(134, bottom - 124, 108, 70);
            var turn = new Rect(362, bottom - 124, 210, 70);
            Panel(mood, Gold, Ink);
            Panel(portrait, Gold, Slate);
            Panel(turn, Gold, Ink);
            if (Event.current.type == EventType.Repaint)
            {
                GUI.color = Color.white;
                var area = new Rect(portrait.x + 4, portrait.y + 4, 108, 108);
                GUI.DrawTextureWithTexCoords(area, portraits, new Rect((int)expression / 4f, 0, .25f, 1));
                Picture(ui.Wing, mood.x + 72, mood.y + 26, 29, 18, Gold);
                Picture(title.Replay, turn.x + 16, turn.y + 16, 38, 38, Color.white);
            }
            Text(new Rect(mood.x + 12, mood.y, 60, 70), Expressions[(int)expression], 23, Ivory);
            Text(new Rect(turn.x + 56, turn.y, 142, 70), TurnLabels[(int)pose], 23, Ivory);
            if (Tap(new Rect(portrait.x, portrait.y, mood.xMax - portrait.x, portrait.height)))
            {
                ChangeExpression();
            }
            if (Tap(turn))
            {
                Turn();
            }
        }

        private void DrawControls(float y)
        {
            Text(new Rect(35, y + 14, 105, 72), "전장", 25, Ivory);
            for (int i = 0; i < FieldCount; i++)
            {
                float x = 157 + i * 84;
                var tile = new Rect(x, y + 13, 72, 72);
                if (Event.current.type == EventType.Repaint)
                {
                    Picture(theme == i ? ui.Focus : ui.Socket, x, y + 13, 72, 72, Color.white);
                    Picture(battle.Runes[i], x + 11, y + 24, 50, 50, Color.white);
                }
                if (Tap(tile))
                {
                    SelectField(i);
                }
            }
            if (Event.current.type == EventType.Repaint)
            {
                Picture(ui.Track, 38, y + 118, 130, 14, Edge);
                Picture(ui.Track, 432, y + 118, 130, 14, Edge);
            }
            Text(new Rect(168, y + 100, 264, 50), "규루의 무기 체험", 24, Gold);
            if (Arrow(34, y + 166, -1))
            {
                StepWeapon(-1);
            }
            if (Arrow(348, y + 166, 1))
            {
                StepWeapon(1);
            }
            Text(new Rect(109, y + 166, 238, 52), Gear.Names[weapon], 26, Ivory);
            Text(new Rect(109, y + 214, 238, 30), $"보유 {ownedCount} / {Gear.Names.Length}  ·  보유 장비만", 17, Mint);
            var test = new Rect(442, y + 166, 124, 80);
            Panel(test, Mint, Slate);
            Text(test, "공격", 28, Mint);
            if (Tap(test))
            {
                PreviewAttack();
            }
            var start = new Rect(34, y + 281, 532, 98);
            Panel(start, Ivory, Gold);
            Text(start, "닫기  ·  메인으로", 34, Ink);
            if (Event.current.type == EventType.Repaint)
            {
                Picture(ui.Wing, 472, y + 315, 56, 32, Ink);
            }
            if (Tap(start))
            {
                CloseDeck();
            }
        }

        private static bool Tap(Rect area)
        {
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return false;
#else
            // 호버는 색으로만 알린다. 터치 기기는 뗀 자리에 표시가 남으므로 제외한다.
            if (Event.current.type == EventType.Repaint && !Application.isMobilePlatform &&
                area.Contains(Event.current.mousePosition))
            {
                Color old = GUI.color;
                Fill(area, new Color(1, 1, 1, .12f));
                GUI.color = old;
            }
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
#endif
        }

        private static bool Arrow(float x, float y, int direction)
        {
            var area = new Rect(x, y, 74, 80);
            Panel(area, Edge, Slate);
            if (Event.current.type == EventType.Repaint)
            {
                for (int i = -3; i <= 3; i++)
                {
                    Fill(new Rect(x + 33 + direction * (6 - Mathf.Abs(i) * 4), y + 38 + i * 4, 8, 5), Ivory);
                }
            }
            return Tap(area);
        }

        private static void Panel(Rect area, Color edge, Color fill)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            if (area.Contains(Event.current.mousePosition))
            {
                fill = Color.Lerp(fill, edge, .25f);
            }
            Fill(new Rect(area.x + 6, area.y, area.width - 12, area.height), edge);
            Fill(new Rect(area.x, area.y + 6, area.width, area.height - 12), edge);
            Fill(new Rect(area.x + 8, area.y + 2, area.width - 16, area.height - 4), fill);
            Fill(new Rect(area.x + 2, area.y + 8, area.width - 4, area.height - 16), fill);
        }

        private static void Fill(Rect area, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
        }

        private static void Picture(Texture2D texture, float x, float y, float width, float height, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(new Rect(x, y, width, height), texture, ScaleMode.ScaleToFit);
        }

        private void Text(Rect area, string value, int size, Color color)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }
            GUI.color = Color.white;
            label ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = false,
                padding = new RectOffset()
            };
            caption.text = value;
            label.fontSize = size;
            label.normal.textColor = color;
            label.Draw(area, caption, false, false, false, false);
        }
    }
}
