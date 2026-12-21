#if SUBCOM_BATTLE_ART_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    /// <summary>실제 플레이어의 IMGUI 표시가 끝난 프레임을 검수용 PNG로 저장합니다.</summary>
    public sealed class BattleArtCapture : MonoBehaviour
    {
        private static readonly bool LobbyReview = Environment.GetCommandLineArgs().Contains("-lobbyArtReview");
        private static string LogPrefix => LobbyReview ? "LOBBY_ART" : "BATTLE_ART";
        private readonly WaitForEndOfFrame rendered = new WaitForEndOfFrame();
        private PrototypeRunner runner;
        private string directory;
        private int saved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            Time.captureFramerate = 60;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                Application.logMessageReceived -= OnLog;
                Debug.Log(LogPrefix + "_CAPTURE_FAILED " + message);
                Application.Quit(1);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Begin()
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, LobbyReview ? "-lobbyArtReview" : "-battleArtReview");
            if (index < 0 || index + 1 >= args.Length || args[index + 1].StartsWith("-") ||
                (LobbyReview && args.Contains("-battleArtReview")))
            {
                Debug.Log("Expected -battleArtReview <directory> or -lobbyArtReview <directory>");
                Application.Quit(2);
                return;
            }

            PrototypeRunner scene = FindAnyObjectByType<PrototypeRunner>();
            if (scene == null)
            {
                Debug.LogError("FirstPlayable runner missing");
                return;
            }

            // BindBattle은 Runner의 코루틴을 중지하므로 캡처는 별도 컴포넌트에서 진행합니다.
            BattleArtCapture capture = scene.gameObject.AddComponent<BattleArtCapture>();
            capture.runner = scene;
            capture.directory = Path.GetFullPath(args[index + 1]);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(directory);
            // 시작 화면의 페이드가 끝나고 게임 창이 완전히 표시된 뒤에 촬영합니다.
            while (!UnityEngine.Rendering.SplashScreen.isFinished)
            {
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.9f);
            yield return rendered;
            Debug.Log($"{LogPrefix}_START {Screen.width}x{Screen.height} gfx={SystemInfo.graphicsDeviceType} batch={Application.isBatchMode}");
            if (Screen.width < 360 || Screen.height < 720)
            {
                throw new InvalidOperationException($"Expected portrait canvas, got {Screen.width}x{Screen.height}");
            }

            if (LobbyReview)
            {
                yield return ReviewPortrait("Home", equipment: false, armor: false);
                yield return ReviewPortrait("Equipment", equipment: true, armor: false);
                yield return ReviewPortrait("Armor", equipment: true, armor: true);
                runner.ReviewPortraitTime = null;
                Debug.Log($"LOBBY_ART_CAPTURE_OK count={saved} path={directory}");
                Application.Quit(0);
                yield break;
            }

            yield return Review("01_Wind_Pistol", Element.Wind, 0, NodeKind.Battle, 2);
            yield return Review("02_Water_Bow", Element.Water, 1, NodeKind.Battle, 22, ranged: true);
            yield return Review("03_Earth_Mace", Element.Earth, 2, NodeKind.Elite, 32);
            yield return Review("04_Fire_Spear", Element.Fire, 1, NodeKind.Boss, 21);
            yield return Review("05_Lightning_Staff", Element.Lightning, 2, NodeKind.Boss, 35);
            yield return Review("06_Wind_Sword", Element.Wind, 0, NodeKind.Battle, 7);
            yield return null;
            runner.SetPaused(true);
            yield return rendered;
            Capture("07_Pause", runner.Battle.Enemies[0], paused: true);
            ValidateAllModels();
            Debug.Log($"BATTLE_ART_CAPTURE_OK count={saved} path={directory}");
            Application.Quit(0);
        }

        private IEnumerator ReviewPortrait(string name, bool equipment, bool armor)
        {
            runner.PrepareLobbyReview(equipment, armor);
            runner.ReviewPortraitTime = 0;
            // 화면 전환 직후 글꼴과 그림이 한 번 그려진 다음부터 비교합니다.
            yield return null;
            yield return rendered;

            byte[] first = null;
            for (int frame = 0; frame <= 10; frame++)
            {
                yield return null;
                runner.ReviewPortraitTime = frame * .32;
                int before = runner.ReviewRepaints;
                yield return rendered;
                string id = $"{name}_{frame:00}";
                if (runner.ReviewRepaints == before)
                {
                    throw new InvalidOperationException("Missing IMGUI repaint for " + id);
                }

                byte[] png = CapturePortrait(id);
                if (frame == 0)
                {
                    first = png;
                }
                else if ((frame == 5 || frame == 10) && first.SequenceEqual(png) != (frame == 10))
                {
                    throw new InvalidDataException("Unexpected portrait loop at " + id);
                }
            }
            Debug.Log($"LOBBY_ART_LOOP_OK {name} first=last first!=middle");
        }

        private byte[] CapturePortrait(string id)
        {
            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
            if (!image)
            {
                throw new InvalidOperationException("No frame rendered for " + id);
            }
            try
            {
                byte[] png = image.EncodeToPNG();
                using (var file = new FileStream(Path.Combine(directory, id + ".png"), FileMode.CreateNew, FileAccess.Write))
                {
                    file.Write(png, 0, png.Length);
                }
                saved++;
                Debug.Log($"LOBBY_ART_FRAME {id} seconds={runner.ReviewPortraitTime:F2} bytes={png.Length}");
                return png;
            }
            finally
            {
                Destroy(image);
            }
        }

        private void ValidateAllModels()
        {
            // 각 모델이 실제 전투 이벤트로 올바른 시트를 선택하는지 검사합니다.
            for (int code = 0; code < Gear.Names.Length; code++)
            {
                var element = (Element)(code % 5);
                runner.PrepareArtReview(element, 0, NodeKind.Battle, code, false);
                var battle = runner.Battle;
                EnemyState target = battle.Enemies[0];
                for (int i = 0; i < 400 && battle.Shots == 0 && battle.CanMatch; i++)
                {
                    battle.Tick(.01f);
                }
                if (battle.Shots != 1 || runner.ReviewImpactFrame(target) < 1 || !runner.ReviewModelMatches(code, element))
                {
                    throw new InvalidOperationException("Wrong model or effect " + Gear.Names[code]);
                }
            }
            Debug.Log("BATTLE_ART_LIVE_MODELS_OK count=" + Gear.Names.Length);
        }

        private IEnumerator Review(string name, Element element, int difficulty, NodeKind node, int code, bool ranged = false)
        {
            yield return null;
            runner.PrepareArtReview(element, difficulty, node, code, ranged);
            BattleModel battle = runner.Battle;
            int shots = battle.Shots;
            EnemyState target = battle.Enemies[0];
            yield return rendered;
            Capture(name + "_Idle", target);

            // 실전 공격 이벤트가 발생한 프레임부터 모션 시계가 60fps로 진행됩니다.
            yield return null;
            for (int i = 0; i < 400 && battle.Shots == shots && battle.CanMatch; i++)
            {
                battle.Tick(.01f);
            }
            if (battle.Shots != shots + 1 || target.Hp >= target.Definition.MaxHp)
            {
                throw new InvalidOperationException("No hit in " + name);
            }

            int frames = runner.ReviewImpactFrame(target);
            for (int i = 0; i < frames; i++)
            {
                yield return null;
            }
            yield return rendered;
            Capture(name + "_Attack", target);
        }

        private void Capture(string name, EnemyState target, bool paused = false)
        {
            BattleModel battle = runner.Battle;
            if (battle.IsPaused != paused || battle.IsFinished || battle.Enemies.Count == 0 || target.Hp <= 0)
            {
                throw new InvalidOperationException("Inactive battle or target in " + name);
            }

            Texture2D image = ScreenCapture.CaptureScreenshotAsTexture();
            if (!image)
            {
                throw new InvalidOperationException("No frame rendered for " + name);
            }
            try
            {
                byte[] png = image.EncodeToPNG();
                if (png.Length < 20000)
                {
                    throw new InvalidDataException($"Empty frame in {name} bytes={png.Length}, draw calls={runner.ReviewRepaints}");
                }
                File.WriteAllBytes(Path.Combine(directory, name + ".png"), png);
                saved++;
                Debug.Log($"BATTLE_ART_FRAME {name} board={runner.Board.Width} enemy={target.Definition.Id} hp={target.Hp} shots={battle.Shots}");
            }
            finally
            {
                Destroy(image);
            }
        }
    }

    public sealed partial class PrototypeRunner
    {
        // 검수 빌드에서만 OnEnable부터 종료 정산까지 UnityEngine.PlayerPrefs 접근을 격리합니다.
        internal int ReviewRepaints { get; private set; }
        internal double? ReviewPortraitTime { get; set; }

        internal void PrepareLobbyReview(bool equipment, bool armor)
        {
            profile = new Profile();
            if (armor)
            {
                profile.Owned[4] = true;
                if (!profile.Equip(4) || profile.Armor != 4)
                {
                    throw new InvalidOperationException("Could not equip review armor");
                }
            }
            page = equipment ? Page.Equipment : Page.Home;
        }

        private static class PlayerPrefs
        {
            private static string profileJson = "";
            public static string GetString(string key) => profileJson;
            public static bool HasKey(string key) => profileJson.Length > 0;
            public static void SetString(string key, string value) => profileJson = value;
            public static void Save() { }
        }

        internal bool ReviewModelMatches(int code, Element element)
        {
            string hero = "Hero/" + equipmentArt.WeaponIcon(code).name + "/";
            string fx = "FX/" + element + "/";
            SlotMotion held = lastAttack.Model;
            return held != null && held.Idle.id == hero + "Idle" &&
                held.Action.id.StartsWith(hero, StringComparison.Ordinal) &&
                held.Flash.id.StartsWith(fx, StringComparison.Ordinal) &&
                held.Impact.id == fx + "Impact";
        }

        internal int ReviewImpactFrame(EnemyState target)
        {
            SlotMotion model = lastAttack.Model;
            if (lastAttack.Target != target || model?.Idle == null || model.Action == null ||
                model.Flash == null || model.Impact == null)
            {
                throw new InvalidOperationException("Missing attack motion for " + run.Weapons[0].Name);
            }

            // 피격 이벤트 2프레임 뒤에 촬영해 공격과 피격 효과를 함께 확인합니다.
            return Mathf.CeilToInt((lastAttack.HitAt - motionTime) * Time.captureFramerate) + 2;
        }

        internal void PrepareArtReview(Element element, int level, NodeKind node, int code, bool ranged)
        {
            profile = new Profile();
            profile.Tickets[code] = 1;
            run = profile.Depart(code, level, element, element, 5200);
            if (node != NodeKind.Battle)
            {
                run.Potions.AddRange(new[] { 0, 1, 2 + (int)element });
            }
            if (node == NodeKind.Elite)
            {
                // 24단계 정예전은 첫 웨이브 끝에 강화 개체가 출현합니다.
                run.Region = 2;
                run.Floor = 3;
                run.Weapons[0].Grade = 4;
                int lane = Array.IndexOf(run.Map.Nodes, NodeKind.Elite, 9, 3) - 9;
                for (int i = 0; i <= run.Floor; i++)
                {
                    run.Path[i] = lane;
                }
            }
            else if (node == NodeKind.Boss)
            {
                run.Floor = 9;
            }
            else
            {
                // 생성 규칙은 유지하고 첫 적의 종류만 시드로 선택합니다.
                while ((Encounters.Create(run)[0].Spawns[0].Enemy.Range > 1) != ranged)
                {
                    if (++run.Seed > 5300)
                    {
                        throw new InvalidOperationException("No matching encounter");
                    }
                }
            }

            if (!run.IsValid() || !run.Enter(run.Path[run.Floor]) || run.Node != node)
            {
                throw new InvalidOperationException("Invalid review path to " + node);
            }
            BattleModel fight = run.StartFight();
            int priorKills = node == NodeKind.Elite ? 3 : 0;
            // 카운트 동안에는 적이 없고 매치도 잠깁니다. 소환 이후에만 촬영 대상을 찾습니다.
            for (int i = 0; i < 1200 && !fight.IsFinished; i++)
            {
                if (fight.CanMatch && fight.Kills == priorKills && fight.Enemies.Count > 0 &&
                    fight.Enemies[0].Distance <= fight.Weapons[0].Range + 1.3f)
                {
                    if (node == NodeKind.Elite && !fight.Enemies[0].Definition.Id.StartsWith("강화"))
                    {
                        throw new InvalidOperationException("Expected an elite");
                    }
                    page = Page.Battle;
                    BindBattle(new PuzzleBoard(run.Seed, run.Size, run.Size, squares: true), fight);
                    int sprite = EnemySprite(fight.Enemies[0]);
                    if (enemyIdle[sprite] == null || enemyHurt[sprite] == null)
                    {
                        throw new InvalidOperationException("Missing enemy motion e" + sprite);
                    }
                    statusMessage = "직선 3개 또는 2×2 사각형을 맞추세요";
                    return;
                }
                fight.Tick(.1f);
            }
            throw new InvalidOperationException("No active target for " + node);
        }
    }
}
#endif
