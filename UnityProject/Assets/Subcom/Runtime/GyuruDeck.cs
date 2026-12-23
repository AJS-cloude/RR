using System;
using System.Collections.Generic;
using System.IO;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom
{
    /// <summary>
    /// 메인에서 여는 무기 체험·표정 확인 화면. 선택은 이 씬에서만 유지하며 저장을 쓰지 않습니다.
    /// 무기는 저장에서 보유한 장비만 고를 수 있습니다.
    /// </summary>
    public sealed partial class GyuruDeck : MonoBehaviour
    {
        private const int FieldCount = 5;
        private const int BodyColumns = 4;
        private const int GearColumns = 32;
        private const int BodyCount = BodyColumns * BodyColumns;
        private const int GearCount = GearColumns * GearColumns;
        private const int OffsetUnit = BodyCount * GearCount;
        private const int OffsetBias = 3;

#pragma warning disable CS0649
        [Serializable]
        private sealed class ShowcaseGuide
        {
            public ShowcaseClip[] clips;
        }

        [Serializable]
        private sealed class ShowcaseClip
        {
            public string id;
            public int[] frames;
        }
#pragma warning restore CS0649

        private enum Pose { Armed, Front, Back, Greeting }
        private enum Expression { Smile, Focus, Laugh, Surprise }
        private static readonly string[] TurnLabels = { "앞모습 보기", "뒷모습 보기", "정면 인사", "무기 들기" };
        private static readonly string[] Expressions = { "미소", "집중", "웃음", "놀람" };
        private static readonly Color Ink = new Color32(11, 22, 38, 255);
        private static readonly Color Slate = new Color32(32, 56, 76, 255);
        private static readonly Color Edge = new Color32(77, 111, 132, 255);
        private static readonly Color Gold = new Color32(255, 198, 98, 255);
        private static readonly Color Ivory = new Color32(255, 244, 218, 255);
        private static readonly Color Mint = new Color32(108, 231, 206, 255);
        private readonly Texture2D[] fields = new Texture2D[FieldCount];
        private readonly GUIContent caption = new GUIContent();
        private RunArtwork title;
        private InterfaceArtwork ui;
        private EquipmentArtwork equipment;
        private BattleArtwork battle;
        private GUIStyle label;
        private int theme;
        private int weapon;
        private Turns.Voyage voyage;
        private int ownedCount;
        private RuneMotionSheet idle;
        private RuneMotionSheet attack;
        private RuneMotionSheet flash;
        private Texture2D idlePixels;
        private Texture2D attackPixels;
        private Texture2D turns;
        private Texture2D portraits;
        private Texture2D bodies;
        private Texture2D weapons;
        private Dictionary<string, int[]> guide;
        private int[] idleFrames;
        private int[] attackFrames;
        private Pose pose;
        private Expression expression;
        private float elapsed;
        private bool attacking;
        private bool leaving;

        private void Awake()
        {
            useGUILayout = false;
            Turns.TurnVoyage.EnsureListener(gameObject);
            title = Resources.Load<RunArtwork>("RunArtwork");
            ui = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            equipment = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            battle = Resources.Load<BattleArtwork>("BattleArtwork");
            turns = Resources.Load<Texture2D>("Pixel84/Showcase/Turn");
            portraits = Resources.Load<Texture2D>("Pixel84/Showcase/Portrait");
            LoadShowcase();
            voyage = Turns.TurnVoyage.ReadRecord();
            for (int code = 0; code < Gear.Names.Length; code++)
            {
                ownedCount += voyage.Owns(code) ? 1 : 0;
            }
            SelectWeapon((int)WeaponKind.Pistol);
            SelectField((int)Element.Wind);
        }

        private void LoadShowcase()
        {
            bodies = Resources.Load<Texture2D>("Pixel84/Showcase/Cels");
            weapons = Resources.Load<Texture2D>("Pixel84/Showcase/Gear");
            if (!bodies || bodies.width != 1536 || bodies.height != 1536 ||
                !weapons || weapons.width != 4096 || weapons.height != 4096)
            {
                return;
            }
            try
            {
                guide = ReadShowcaseGuide(battle.Library);
            }
            catch (InvalidDataException error)
            {
                Debug.LogWarning($"규루 원화 연결 실패, 전투 시트 사용: {error.Message}");
            }
        }

        /// <summary>시작 화면과 빌드 검사가 같은 원화 번호 및 전투 프레임 계약을 사용합니다.</summary>
        public static Dictionary<string, int[]> ReadShowcaseGuide(RuneMotionLibrary library)
        {
            TextAsset source = Resources.Load<TextAsset>("Pixel84/Showcase/Guide");
            ShowcaseGuide data;
            try
            {
                data = source ? JsonUtility.FromJson<ShowcaseGuide>(source.text) : null;
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("Invalid Showcase/Guide.json", error);
            }
            if (data?.clips == null || data.clips.Length != Gear.Names.Length * 2)
            {
                throw new InvalidDataException("Expected 72 clips in Showcase/Guide.json");
            }
            var result = new Dictionary<string, int[]>(data.clips.Length, StringComparer.Ordinal);
            foreach (ShowcaseClip clip in data.clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.id) || result.ContainsKey(clip.id))
                {
                    throw new InvalidDataException("Missing or duplicate showcase id " + clip?.id);
                }
                RuneMotionSheet motion = library.Find(clip.id);
                if (!motion || clip.frames == null || clip.frames.Length == 0 || clip.frames.Length != motion.Count)
                {
                    throw new InvalidDataException("Mismatched showcase frames " + clip.id);
                }
                for (int i = 0; i < clip.frames.Length; i++)
                {
                    int value = clip.frames[i];
                    if (value < 0 || value / OffsetUnit > 2 * OffsetBias)
                    {
                        throw new InvalidDataException($"Invalid showcase cell {clip.id}[{i}]={value}");
                    }
                }
                result.Add(clip.id, clip.frames);
            }
            return result;
        }

        private void OnDestroy()
        {
            foreach (Texture2D field in fields)
            {
                if (field != null)
                {
                    Destroy(field);
                }
            }
        }

        private void SelectWeapon(int code)
        {
            weapon = (code + Gear.Names.Length) % Gear.Names.Length;
            string hero = "Hero/" + equipment.WeaponIcon(weapon).name + "/";
            idle = battle.Library.Find(hero + "Idle");
            attack = battle.Library.Find(hero + "Swing") ?? battle.Library.Find(hero + "Shot1");
            guide?.TryGetValue(idle.id, out idleFrames);
            guide?.TryGetValue(attack.id, out attackFrames);
            idlePixels = idleFrames == null ? Pixel84.LoadHero(idle) : null;
            attackPixels = attackFrames == null ? Pixel84.LoadHero(attack) : null;
            SetPose(Pose.Armed);
        }

        // 보유하지 않은 장비는 건너뛴다. 권총은 어느 속성이든 하나는 보유한다.
        private void StepWeapon(int direction)
        {
            int count = Gear.Names.Length;
            for (int i = 1; i < count; i++)
            {
                int code = ((weapon + direction * i) % count + count) % count;
                if (voyage.Owns(code))
                {
                    SelectWeapon(code);
                    return;
                }
            }
        }

        private void SetPose(Pose next)
        {
            pose = next;
            expression = pose switch
            {
                Pose.Back => Expression.Surprise,
                Pose.Greeting => Expression.Laugh,
                _ => Expression.Smile
            };
            elapsed = 0;
            attacking = false;
        }

        private void Turn()
        {
            SetPose((Pose)(((int)pose + 1) % TurnLabels.Length));
        }

        private void ChangeExpression()
        {
            expression = (Expression)(((int)expression + 1) % Expressions.Length);
        }

        private void SelectField(int index)
        {
            theme = (index + FieldCount) % FieldCount;
            fields[theme] ??= Pixel84.BuildField((Element)theme);
        }

        private void PreviewAttack()
        {
            if (attacking)
            {
                return;
            }
            string effect = attack.id.EndsWith("/Swing", System.StringComparison.Ordinal)
                ? ((WeaponKind)(weapon % 12)).ToString() : "Flash";
            flash = battle.Library.Find($"FX/{(Element)theme}/{effect}");
            SetPose(Pose.Armed);
            expression = Expression.Focus;
            attacking = true;
        }

        private void Update()
        {
            if (leaving)
            {
                return;
            }
            elapsed += Time.unscaledDeltaTime;
            if (attacking && elapsed * attack.fps >= attack.Count)
            {
                SetPose(Pose.Armed);
            }
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return;
#else
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                Turn();
            }
            if (Input.GetKeyDown(KeyCode.E))
            {
                ChangeExpression();
            }
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                StepWeapon(-1);
            }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                StepWeapon(1);
            }
            if (Input.GetKeyDown(KeyCode.UpArrow))
            {
                SelectField(theme - 1);
            }
            if (Input.GetKeyDown(KeyCode.DownArrow))
            {
                SelectField(theme + 1);
            }
            if (Input.GetKeyDown(KeyCode.Space))
            {
                PreviewAttack();
            }
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyUp(KeyCode.Return) ||
                Input.GetKeyUp(KeyCode.KeypadEnter))
            {
                CloseDeck();
            }
#endif
        }

        private void CloseDeck()
        {
            if (leaving)
            {
                return;
            }
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            VerifyReviewProfile();
#endif
            leaving = true;
            SceneManager.LoadScene("TurnVoyage");
        }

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
                DrawFrame(motion.Frame(frame), attacking ? attackPixels : idlePixels, x, feet, pixel);
            }
            bool hasSwordTrail = (attackFrames != null || attackPixels != null) && weapon % 12 == (int)WeaponKind.Sword;
            if (attacking && flash != null && !hasSwordTrail)
            {
                float age = elapsed - attack.events[0] / (float)attack.fps;
                int offset = Mathf.FloorToInt(age * flash.fps);
                if (offset >= 0 && offset < flash.Count)
                {
                    var delta = Pixel84.FlashOffset((WeaponKind)(weapon % 12), offset) * pixel;
                    Sprite effect = flash.Frame(offset);
                    DrawFrame(effect, effect.texture, x + delta.x, feet + delta.y, pixel);
                }
            }
        }

        private void DrawShowcaseFrame(Rect cell, int value, float pixel)
        {
            Rect source = AtlasCell(value % BodyCount, BodyColumns);
            int dy = value / OffsetUnit - OffsetBias;
            if (dy == 0)
            {
                GUI.DrawTextureWithTexCoords(cell, bodies, source);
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
            }
            // 무기 셀에는 이미 상하 이동이 들어 있습니다.
            GUI.DrawTextureWithTexCoords(cell, weapons, AtlasCell(value / BodyCount % GearCount, GearColumns));
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            lastShowcaseRepaint = Time.frameCount;
#endif
        }

        private static Rect AtlasCell(int index, int columns)
        {
            float size = 1f / columns;
            return new Rect(index % columns * size, (columns - 1 - index / columns) * size, size, size);
        }

        private static void DrawFrame(Sprite frame, Texture2D atlas, float x, float feet, float pixel)
        {
            Rect source = frame.rect;
            Vector2 pivot = frame.pivot;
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
