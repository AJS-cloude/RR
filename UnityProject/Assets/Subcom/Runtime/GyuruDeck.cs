using RuneMotionV5;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom
{
    /// <summary>전장과 무기를 미리 보는 시작 화면. 선택은 이 씬에서만 유지합니다.</summary>
    public sealed partial class GyuruDeck : MonoBehaviour
    {
        private const int FieldCount = 5;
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
        private RuneMotionSheet idle;
        private RuneMotionSheet attack;
        private RuneMotionSheet flash;
        private Texture2D idlePixels;
        private Texture2D attackPixels;
        private float elapsed;
        private bool attacking;
        private bool leaving;

        private void Awake()
        {
            useGUILayout = false;
            title = Resources.Load<RunArtwork>("RunArtwork");
            ui = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            equipment = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            battle = Resources.Load<BattleArtwork>("BattleArtwork");
            SelectWeapon((int)WeaponKind.Pistol);
            SelectField((int)Element.Wind);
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
            idlePixels = PrototypeRunner.Pixel84.LoadHero(idle);
            attackPixels = PrototypeRunner.Pixel84.LoadHero(attack);
            elapsed = 0;
            attacking = false;
        }

        private void SelectField(int index)
        {
            theme = (index + FieldCount) % FieldCount;
            fields[theme] ??= PrototypeRunner.Pixel84.BuildField((Element)theme);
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
            elapsed = 0;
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
                attacking = false;
                elapsed = 0;
            }
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return;
#else
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                SelectWeapon(weapon - 1);
            }
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                SelectWeapon(weapon + 1);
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
            if (Input.GetKeyUp(KeyCode.Return) || Input.GetKeyUp(KeyCode.KeypadEnter))
            {
                EnterVoyage();
            }
#endif
        }

        private void EnterVoyage()
        {
            if (leaving)
            {
                return;
            }
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            VerifyReviewProfile();
#endif
            leaving = true;
            SceneManager.LoadScene("FirstPlayable");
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
                if (Tap(new Rect(0, top, 600, height)))
                {
                    PreviewAttack();
                }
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
            RuneMotionSheet motion = attacking ? attack : idle;
            int frame = Mathf.FloorToInt(elapsed * motion.fps);
            DrawFrame(motion.Frame(frame), attacking ? attackPixels : idlePixels, x, feet, pixel);
            bool hasSwordTrail = attackPixels != null && weapon % 12 == (int)WeaponKind.Sword;
            if (attacking && flash != null && !hasSwordTrail)
            {
                float age = elapsed - attack.events[0] / (float)attack.fps;
                int offset = Mathf.FloorToInt(age * flash.fps);
                if (offset >= 0 && offset < flash.Count)
                {
                    var delta = PrototypeRunner.Pixel84.FlashOffset((WeaponKind)(weapon % 12), offset) * pixel;
                    Sprite effect = flash.Frame(offset);
                    DrawFrame(effect, effect.texture, x + delta.x, feet + delta.y, pixel);
                }
            }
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
                SelectWeapon(weapon - 1);
            }
            if (Arrow(348, y + 166, 1))
            {
                SelectWeapon(weapon + 1);
            }
            Text(new Rect(109, y + 166, 238, 80), Gear.Names[weapon], 26, Ivory);
            var test = new Rect(442, y + 166, 124, 80);
            Panel(test, Mint, Slate);
            Text(test, "공격", 28, Mint);
            if (Tap(test))
            {
                PreviewAttack();
            }
            var start = new Rect(34, y + 281, 532, 98);
            Panel(start, Ivory, Gold);
            Text(start, "항해 시작", 37, Ink);
            if (Event.current.type == EventType.Repaint)
            {
                Picture(ui.Wing, 472, y + 315, 56, 32, Ink);
            }
            if (Tap(start))
            {
                EnterVoyage();
            }
        }

        private static bool Tap(Rect area)
        {
#if GYURU_DECK_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            return false;
#else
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
