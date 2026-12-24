using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using RuneMotionV5;
using Subcom.Realtime;
using UnityEditor;
using UnityEngine;

namespace Subcom.Editor
{
    public static class BattleArtworkBuilder
    {
        private const string ManifestPath = "Assets/Subcom/Editor/BattleArtV52.json";
        private const string OutputPath = "Assets/Subcom/Resources/BattleArtwork.asset";
        internal const string SourceLibrary = "Assets/Subcom/Art/Generated/Library.asset";
        public const string MotionPath = "Assets/Subcom/Resources/GameMotions.asset";

        // 목록이 재정렬되어 다른 필드에 정상 파일이 연결되는 경우도 차단합니다.
        private static readonly int[] ImageIds =
        {
            719, 720, 721, 722, 723, 724, 690, 691, 692, 693, 694, 695, 696, 697, 698,
            1105, 1104, 1047, 1055, 1063,
            1062, 1026, 1053, 1052, 1049, 1050, 1051,
            1061, 1039, 1071, 1072, 1749, 1734, 1073, 1746,
            1766, 1762, 1786, 1785, 1794, 1765, 1783, 58, 725
        };

#pragma warning disable CS0649
        [Serializable]
        private sealed class Manifest
        {
            public string version;
            public ImageEntry[] images;
        }

        [Serializable]
        private sealed class ImageEntry
        {
            public int id;
            public string source;
            public string guid;
            public string sha256;
        }
#pragma warning restore CS0649

        [MenuItem("Subcom/Build Battle Artwork")]
        public static void Build()
        {
            Texture2D[] images = LoadImages();
            RuneMotionLibrary library = LoadLibrary();
            BattleArtwork art = AssetDatabase.LoadAssetAtPath<BattleArtwork>(OutputPath);
            bool create = art == null;
            if (create)
            {
                if (File.Exists(OutputPath) || File.Exists(OutputPath + ".meta"))
                {
                    throw new IOException($"기존 파일을 읽을 수 없습니다. {OutputPath}");
                }
                art = ScriptableObject.CreateInstance<BattleArtwork>();
            }
            art.Library = BuildGameMotions(library);
            art.Scenery = new Texture2D[15];
            art.Runes = new Texture2D[5];
            art.Potions = new Texture2D[7];
            Array.Copy(images, 0, art.Scenery, 0, 15);
            Array.Copy(images, 15, art.Runes, 0, 5);
            Array.Copy(images, 20, art.Potions, 0, 7);
            art.Health = images[27];
            art.Ammo = images[28];
            art.Pause = images[29];
            art.Resume = images[30];
            art.Speed = images[31];
            art.Hint = images[32];
            art.EmptySlot = images[33];
            art.Shield = images[34];
            art.Elite = images[35];
            art.Boss = images[36];
            art.Victory = images[37];
            art.Defeat = images[38];
            art.Divider = images[39];
            art.Coin = images[40];
            art.Chest = images[41];
            art.Compass = images[42];
            art.Shadow = images[43];
            if (create)
            {
                AssetDatabase.CreateAsset(art, OutputPath);
            }
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssetIfDirty(art);
            if (AssetDatabase.LoadAssetAtPath<BattleArtwork>(OutputPath) != art)
            {
                throw new IOException($"전투 에셋 생성에 실패했습니다. {OutputPath}");
            }
            Debug.Log($"SUBCOM_BATTLE_ARTWORK_READY images={images.Length} sheets={library.sheets.Length} models=36 enemies=4 elements=5");
        }

        /// <summary>전투와 무기 체험이 찾는 시트 이름. 연출 표를 바꾸면 이 목록도 따라 바뀐다.</summary>
        public static List<string> GameMotionIds()
        {
            var gear = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int code = 0; code < Gear.Names.Length; code++)
            {
                Turns.AttackMotion motion = Turns.AttackMotion.Of(code % 12);
                string hero = $"Hero/{gear.WeaponIcon(code).name}/";
                ids.Add(hero + "Idle");
                ids.Add(hero + motion.Clip);
                ids.Add(hero + motion.FightClip);
            }
            for (int i = 0; i < 4; i++)
            {
                ids.Add($"Enemy/e{i}/Idle");
                ids.Add($"Enemy/e{i}/Hurt");
            }
            foreach (string element in Enum.GetNames(typeof(Element)))
            {
                foreach (string effect in new[] { "Flash", "Impact", "Sword", "Mace", "Spear", "Staff" })
                {
                    ids.Add($"FX/{element}/{effect}");
                }
            }
            return new List<string>(ids);
        }

        // 규루의 원본 그림은 화면에 쓰이지 않는다(84색 그림을 Resources/Pixel84에서 읽는다).
        // 시간과 칸 배치만 복사해 쓰지 않는 그림이 메모리에 올라오지 않게 한다. 원본 시트는 바꾸지 않는다.
        private static RuneMotionLibrary BuildGameMotions(RuneMotionLibrary source)
        {
            var game = AssetDatabase.LoadAssetAtPath<RuneMotionLibrary>(MotionPath);
            if (game == null)
            {
                game = ScriptableObject.CreateInstance<RuneMotionLibrary>();
                AssetDatabase.CreateAsset(game, MotionPath);
            }
            foreach (UnityEngine.Object part in AssetDatabase.LoadAllAssetsAtPath(MotionPath))
            {
                if (part is RuneMotionSheet)
                {
                    UnityEngine.Object.DestroyImmediate(part, true);
                }
            }
            var sheets = new List<RuneMotionSheet>();
            foreach (string id in GameMotionIds())
            {
                RuneMotionSheet sheet = source.Find(id);
                if (sheet == null)
                {
                    throw new InvalidDataException("원본에 없는 모션 시트: " + id);
                }
                if (id.StartsWith("Hero/", StringComparison.Ordinal))
                {
                    int count = sheet.Count;
                    sheet = UnityEngine.Object.Instantiate(sheet);
                    sheet.name = id.Replace('/', '_');
                    sheet.frames = null;
                    sheet.cells = count;
                    if (Pixel84.LoadHero(sheet) == null)
                    {
                        throw new InvalidDataException("84색 그림이 없거나 크기가 다릅니다: " + id);
                    }
                    AssetDatabase.AddObjectToAsset(sheet, game);
                }
                sheets.Add(sheet);
            }
            game.sheets = sheets.ToArray();
            EditorUtility.SetDirty(game);
            AssetDatabase.SaveAssetIfDirty(game);
            return game;
        }

        private static Texture2D[] LoadImages()
        {
            Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath));
            if (manifest?.version != "V5.2" || manifest.images?.Length != ImageIds.Length)
            {
                throw new InvalidDataException($"V5.2 전투 그림 44개가 필요합니다. {ManifestPath}");
            }

            Texture2D[] images = new Texture2D[ImageIds.Length];
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using SHA256 sha = SHA256.Create();
            for (int i = 0; i < images.Length; i++)
            {
                ImageEntry entry = manifest.images[i];
                if (entry == null || entry.id != ImageIds[i] || entry.source != $"ArtReview/img/{entry.id:D4}.png" ||
                    string.IsNullOrEmpty(entry.guid) || !seen.Add(entry.guid))
                {
                    throw new InvalidDataException($"전투 그림 순서 또는 GUID 오류. index={i} id={ImageIds[i]}");
                }

                string path = AssetDatabase.GUIDToAssetPath(entry.guid);
                if (!File.Exists(path) || AssetDatabase.AssetPathToGUID(path) != entry.guid)
                {
                    throw new FileNotFoundException($"전투 그림 GUID를 찾지 못했습니다. {entry.source} {entry.guid}");
                }

                using FileStream stream = File.OpenRead(path);
                string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
                if (!string.Equals(hash, entry.sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"전투 그림 SHA256 불일치. {entry.source} {path}");
                }
                images[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (images[i] == null)
                {
                    throw new InvalidDataException($"전투 그림을 Texture2D로 읽지 못했습니다. {path}");
                }
            }
            return images;
        }

        private static RuneMotionLibrary LoadLibrary()
        {
            RuneMotionLibrary library = AssetDatabase.LoadAssetAtPath<RuneMotionLibrary>(SourceLibrary);
            if (library == null || library.sheets?.Length != 202)
            {
                throw new InvalidDataException($"V5.2 모션 시트 202개가 필요합니다. {SourceLibrary}");
            }
            HashSet<string> ids = new HashSet<string>();
            int frames = 0;
            foreach (RuneMotionSheet sheet in library.sheets)
            {
                if (sheet == null || string.IsNullOrEmpty(sheet.id) || !ids.Add(sheet.id) || sheet.Count == 0)
                {
                    throw new InvalidDataException($"비어 있거나 중복된 모션 시트입니다. {sheet?.id}");
                }
                frames += sheet.Count;
            }
            if (frames != 7409)
            {
                throw new InvalidDataException($"V5.2 모션 프레임 수가 일치하지 않습니다. {frames}");
            }

            // 전투에서 실제 사용하는 단발·내려찍기와 피격 레이어의 시간을 별도로 검증합니다.
            foreach (RuneMotionPreview.Model model in Enum.GetValues(typeof(RuneMotionPreview.Model)))
            {
                string prefix = $"Hero/{model}/";
                Require(library, prefix + "Idle", 48, 24);
                if (RuneMotionPreview.SwingFamily(model) != null)
                {
                    Require(library, prefix + "Swing", 24, 60, 8, 2);
                }
                else
                {
                    Require(library, prefix + "Shot1", 24, 24, 6, 1);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                Require(library, $"Enemy/e{i}/Idle", 48, 24);
                Require(library, $"Enemy/e{i}/Hurt", 12, 24);
            }
            foreach (string element in Enum.GetNames(typeof(Element)))
            {
                string prefix = $"FX/{element}/";
                Require(library, prefix + "Flash", 3, 24);
                Require(library, prefix + "Impact", 6, 24);
                foreach (string family in new[] { "Sword", "Mace", "Spear", "Staff" })
                {
                    Require(library, prefix + family, 7, 60);
                }
            }
            return library;
        }

        private static void Require(RuneMotionLibrary library, string id, int count, int fps, int trigger = -1, int delay = 0)
        {
            RuneMotionSheet sheet = library.Find(id);
            if (sheet == null || sheet.Count != count || sheet.fps != fps || sheet.hitDelay != delay ||
                sheet.loop != id.EndsWith("/Idle", StringComparison.Ordinal) ||
                (sheet.events?.Length ?? 0) != (trigger < 0 ? 0 : 1) || (trigger >= 0 && sheet.events[0] != trigger))
            {
                throw new InvalidDataException($"모션 시트 또는 발동 이벤트 오류. {id}");
            }
            for (int i = 0; i < count; i++)
            {
                Sprite sprite = sheet.frames[i];
                if (sprite == null || sprite.texture == null || sprite.rect.size != new Vector2(128, 128) ||
                    sprite.pivot != new Vector2(64, 28))
                {
                    throw new InvalidDataException($"모션 프레임 참조 또는 피벗 오류. {id} frame={i}");
                }
            }
        }
    }
}
