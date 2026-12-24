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
        private readonly Texture2D[] faces = new Texture2D[4];
        private Dictionary<string, int[]> guide;
        private int[] idleFrames;
        private int[] attackFrames;
        private Pose pose;
        private Expression expression;
        // 무기를 든 자세에서 고른 표정. 공격과 무기 변경, 다른 자세를 거쳐도 남는다.
        private Expression armedFace;
        private float elapsed;
        private bool attacking;
        private bool leaving;

        private void Awake()
        {
            useGUILayout = false;
            Turns.SoundBoard.EnsureListener(gameObject);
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
            attack = battle.Library.Find(hero + Turns.AttackMotion.Of(weapon % 12).Clip);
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
                Pose.Front => Expression.Smile,
                _ => armedFace
            };
            elapsed = 0;
            attacking = false;
        }

        // 1536×1536 그림이라 고른 표정만 불러온다.
        private Texture2D ArmedFace() =>
            faces[(int)expression] ??= Resources.Load<Texture2D>("Pixel84/Showcase/Face_" + expression);

        private void Turn()
        {
            SetPose((Pose)(((int)pose + 1) % TurnLabels.Length));
        }

        private void ChangeExpression()
        {
            expression = (Expression)(((int)expression + 1) % Expressions.Length);
            if (pose == Pose.Armed)
            {
                armedFace = expression;
            }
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
    }
}
