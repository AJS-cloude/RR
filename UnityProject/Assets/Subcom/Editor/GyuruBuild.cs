using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Subcom.Editor
{
    /// <summary>
    /// 메인(TurnVoyage)과 무기 체험 화면을 담은 Windows 플레이어를 빌드합니다.
    /// 검수 빌드는 촬영이 체험 화면에서 시작하므로 씬 순서를 바꿉니다.
    /// </summary>
    public static class GyuruBuild
    {
        private const string Deck = "Assets/Scenes/GyuruDeck.unity";
        private const string VoyageScene = "Assets/Scenes/TurnVoyage.unity";
        private const string ReviewDefine = "GYURU_DECK_REVIEW";

        public static void ValidateScene()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length < 2 || scenes[0] != VoyageScene || !scenes.Contains(Deck))
            {
                throw new InvalidDataException("Expected TurnVoyage as the first scene and GyuruDeck in the build");
            }
            ValidateRoot<GyuruDeck>(Deck);
            ValidateRoot<TurnVoyage>(VoyageScene);
            var bank = Resources.Load<TurnArtBank>("TurnArtBank");
            if (!bank || bank.Keys.Length != 81 ||
                bank.Keys.Distinct().Count() != 81 || bank.Pictures.Length != 81 || bank.Pictures.Any(t => !t))
            {
                throw new InvalidDataException("Turn scene or art bindings missing");
            }
            Pixel84Review.ValidateAll();
            ValidateArt();
            ValidateShowcase("Turn", 3072, 1152);
            ValidateShowcase("Portrait", 1024, 256);
            ValidateShowcase("Cels", 1536, 1536);
            ValidateShowcase("Gear", 4096, 4096);
            foreach (string face in new[] { "Smile", "Focus", "Laugh", "Surprise" })
            {
                ValidateShowcase("Face_" + face, 1536, 1536);
            }
            Debug.Log("GYURU_DECK_SCENE_OK weapons=36 fields=5 poses=3 expressions=4 clips=72");
        }

        private static void ValidateShowcase(string name, int width, int height)
        {
            string key = "Pixel84/Showcase/" + name;
            var sheet = Resources.Load<Texture2D>(key);
            if (!sheet || sheet.width != width || sheet.height != height ||
                sheet.filterMode != FilterMode.Point || sheet.mipmapCount != 1 ||
                sheet.wrapMode != TextureWrapMode.Clamp)
            {
                throw new InvalidDataException($"Expected {key} {width}x{height} Point/Clamp without mipmaps");
            }
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sheet)) as TextureImporter;
            if (!importer || importer.textureType != TextureImporterType.Default ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                importer.alphaSource != TextureImporterAlphaSource.FromInput || !importer.DoesSourceTextureHaveAlpha())
            {
                throw new InvalidDataException($"Expected uncompressed RGBA texture at {key}");
            }
        }

        private static void ValidateRoot<T>(string path) where T : MonoBehaviour
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                if (roots.Count(root => root.TryGetComponent<T>(out var entry) && entry.enabled && root.activeSelf) != 1 ||
                    roots.Count(root => root.TryGetComponent<Camera>(out var camera) && camera.enabled && root.activeSelf) != 1)
                {
                    throw new InvalidDataException("Missing or duplicate entry/camera in " + path);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void ValidateArt()
        {
            var title = Resources.Load<RunArtwork>("RunArtwork");
            var ui = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            var equipment = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            var battle = Resources.Load<BattleArtwork>("BattleArtwork");
            if (!title || !title.CoverCrest || !title.CoverTitle || !title.CoverEnglishTitle || !title.Replay ||
                !title.Lobby || !title.GemRelaunch || title.Skies.Length != 3 || title.Skies.Any(sky => !sky) ||
                !ui || !ui.Socket || !ui.Focus || !ui.Track || !ui.Wing ||
                !battle || !battle.Shadow || battle.Runes.Length != 5 || battle.Runes.Any(icon => !icon) ||
                !equipment || equipment.Weapons.Length != 36 || Gear.Names.Length != 36 ||
                equipment.WeaponIcon((int)WeaponKind.Pistol).name != "W30")
            {
                throw new InvalidDataException("Missing title or equipment art");
            }
            Dictionary<string, int[]> guide = GyuruDeck.ReadShowcaseGuide(battle.Library);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var icon in equipment.Weapons)
            {
                string key = "Hero/" + icon.name + "/";
                var idle = battle.Library.Find(key + "Idle");
                var attack = battle.Library.Find(key + "Swing") ?? battle.Library.Find(key + "Shot1");
                if (!keys.Add(key) || !idle || !idle.loop || idle.fps <= 0 || !attack || attack.fps <= 0 ||
                    attack.events == null || attack.events.Length == 0 ||
                    !guide.ContainsKey(idle.id) || !guide.ContainsKey(attack.id))
                {
                    throw new InvalidDataException("Invalid weapon preview " + key);
                }
            }
        }

        public static void BuildWindows() => Build(false);

        public static void BuildReview() => Build(true);

        public static void BuildFlow() => Build(true, true);

        private static void Build(bool review, bool flow = false)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-gyuruOutput");
            if (index < 0 || index + 1 >= args.Length ||
                !args[index + 1].EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Expected -gyuruOutput <path to Windows executable>");
            }
            string[] defines = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Standalone).Split(';');
            if (defines.Contains(ReviewDefine) || defines.Contains("SUBCOM_BATTLE_ART_REVIEW"))
            {
                throw new InvalidOperationException("Remove global art review defines before building");
            }
            ValidateScene();
            string output = Path.GetFullPath(args[index + 1]);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var options = new BuildPlayerOptions
            {
                target = BuildTarget.StandaloneWindows64,
                scenes = review ? new[] { Deck, VoyageScene } : new[] { VoyageScene, Deck },
                locationPathName = output,
                options = BuildOptions.None
            };
            string company = PlayerSettings.companyName;
            string product = PlayerSettings.productName;
            int width = PlayerSettings.defaultScreenWidth;
            int height = PlayerSettings.defaultScreenHeight;
            bool resizable = PlayerSettings.resizableWindow;
            FullScreenMode mode = PlayerSettings.fullScreenMode;
            try
            {
                if (review)
                {
                    // 검수 빌드가 읽고 쓰는 PlayerPrefs를 사용자 프로필과 분리합니다.
                    PlayerSettings.companyName = "RuneRouteDeckQA";
                    PlayerSettings.productName = "DeckReview-" + Guid.NewGuid().ToString("N");
                    options.extraScriptingDefines = new[] { flow ? "TURN_FLOW_REVIEW" : ReviewDefine };
                }
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth = 500;
                PlayerSettings.defaultScreenHeight = 1000;
                PlayerSettings.resizableWindow = true;
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException($"Gyuru build {report.summary.result}, errors={report.summary.totalErrors}");
                }
            }
            finally
            {
                if (review)
                {
                    PlayerSettings.companyName = company;
                    PlayerSettings.productName = product;
                }
                PlayerSettings.defaultScreenWidth = width;
                PlayerSettings.defaultScreenHeight = height;
                PlayerSettings.resizableWindow = resizable;
                PlayerSettings.fullScreenMode = mode;
            }
            Debug.Log($"GYURU_DECK_BUILD_OK review={review} path={output}");
        }
    }
}
