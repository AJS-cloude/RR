using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private enum Page
        {
            Home, Difficulty, Spin, Departure, Collection, Armor, Passive, Equipment,
            Map, Battle, Victory, Defeat, Shop, Manage, Rest, Bonus, Exit, Replace, Menu, Gems, Ad, Upgrade, Prize,
            Cover, FirstChoice, AdOptions
        }

        private string SaveKey = "Subcom.Campaign.v1";
        private Func<string, bool> checkpointWriter;
        private bool savePending;
        private readonly System.Random dice = new System.Random();
        private Page page;
        private Page previous;
        private Profile profile;
        private RunProgress run;
        private RunArtwork art;
        private InterfaceArtwork uiArt;
        private EquipmentArtwork equipmentArt;
        private BattleArtwork battleArt;
        private int difficulty;
        private int starter;
        private bool switched;
        private bool selecting;
        private int tier;
        private int shelf;
        private int armorFilter;
        private int offerIndex;
        private bool refreshing;
        private Page gemReturn;
        private NodeKind lastNode;
        private int selectedGear;
        private int lastReward;
        private int lastStage;
        private Element enemyElement;
        private Element selectedElement;
        private float spinEnd;
        private string notice = "";
        private string checkpointError = "";

        // 첫 씬을 연 직후에만 표지를 띄워 재시작과 검수 씬 복귀는 홈으로 연결합니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ShowStartupCover()
        {
            PrototypeRunner runner = FindAnyObjectByType<PrototypeRunner>();
            if (runner != null && runner.page == Page.Home && runner.art != null && runner.art.Cover != null)
            {
                runner.page = Page.Cover;
            }
        }

        private void DismissCover()
        {
            page = Page.Home;
        }

        private void OpenHome()
        {
            savePending = false;
            selecting = false;
            run = null;
            page = Page.Home;
            notice = "";
            checkpointError = "";
            art = Resources.Load<RunArtwork>("RunArtwork");
            uiArt = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            equipmentArt = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            battleArt = Resources.Load<BattleArtwork>("BattleArtwork");
            profile = ReadJson<Profile>(PlayerPrefs.GetString(SaveKey));
            if (profile == null || !profile.IsValid() || (profile.CanResume && SavedRun() == null))
            {
                if (PlayerPrefs.HasKey(SaveKey))
                {
                    PlayerPrefs.SetString(SaveKey + ".recovery", PlayerPrefs.GetString(SaveKey));
                    checkpointError = "저장 오류 · 기존 자료는 별도 보관했습니다";
                }

                if (profile == null || !profile.IsValid())
                {
                    profile = new Profile();
                }

                profile.Checkpoint = "";
                SaveProfile();
            }
        }

        private static T ReadJson<T>(string json) where T : class
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        private RunProgress SavedRun()
        {
            RunProgress saved = ReadJson<RunProgress>(profile.Checkpoint);
            return saved != null && saved.RunId == profile.LastRunId &&
                (saved.RunId == 0 || saved.RunId > profile.SettledRunId) && saved.IsValid() ? saved : null;
        }

        private bool WriteProfile(string data)
        {
            string previousData = PlayerPrefs.GetString(SaveKey);
            PlayerPrefs.SetString(SaveKey, data);
            try
            {
                PlayerPrefs.Save();
            }
            catch (Exception exception) when (exception is PlayerPrefsException || exception is UnityException)
            {
                // 쓰기 후 디스크 반영에 실패하면 메모리의 저장본도 이전 상태로 돌립니다.
                PlayerPrefs.SetString(SaveKey, previousData);
                throw;
            }

            return true;
        }

        private bool SaveProfile()
        {
            if (checkpointWriter == null)
            {
                checkpointWriter = WriteProfile;
            }

            try
            {
                if (checkpointWriter(JsonUtility.ToJson(profile)))
                {
                    return true;
                }
            }
            catch (Exception exception) when (exception is PlayerPrefsException || exception is UnityException)
            {
                Debug.LogWarning("항해 저장 실패 · " + exception.GetType().Name);
            }

            notice = "저장에 실패했습니다. 다시 시도해 주세요";
            return false;
        }

        private bool RetryPendingSave()
        {
            if (!savePending || !SaveProfile())
            {
                return false;
            }

            savePending = false;
            notice = "";
            return true;
        }

        private void ObserveVoyage(string action)
        {
            if (run == null || !run.FirstVoyage)
            {
                return;
            }

            bool fighting = page == Page.Battle && !run.Completed && !run.Settled && run.InNode;
            int pierce = run.PierceUses + (fighting ? battleModel.PierceUses : 0);
            int guard = run.GuardUses + (fighting ? battleModel.GuardUses : 0);
            WeaponKind weapon = run.FirstChoice == 2 ? run.ChosenWeapon : WeaponKind.Pistol;
            Debug.Log(FormattableString.Invariant(
                $"[FirstVoyage] event={action} t={Time.realtimeSinceStartup:F3} stage={run.Stage} weapon={weapon} pierce={pierce} guard={guard}"));
        }

        private void BeginSpin()
        {
            starter = profile.Available(profile.Starter) ? profile.Starter : Profile.Pistol;
            enemyElement = (Element)dice.Next(5);
            selectedElement = Element.Wind;
            while (!ElementRules.IsCounter(selectedElement, enemyElement))
            {
                selectedElement++;
            }
            switched = false;
            selecting = false;
            spinEnd = Time.unscaledTime + 3.5f;
            page = Page.Spin;
        }

        private void Depart()
        {
            string before = JsonUtility.ToJson(profile);
            run = profile.Depart(starter, difficulty, enemyElement, selectedElement, dice.Next());
            if (run == null)
            {
                return;
            }

            if (!SaveProfile())
            {
                profile = ReadJson<Profile>(before);
                run = null;
                return;
            }

            page = Page.Map;
        }

        private void StartFirstVoyage()
        {
            if (savePending || profile.CanResume || (page != Page.Home && page != Page.Defeat))
            {
                return;
            }

            bool retry = page == Page.Defeat;
            WeaponKind recommendation = WeaponKind.Pistol;
            if (retry && run != null && run.FirstChoice == 2)
            {
                recommendation = run.ChosenWeapon == WeaponKind.Bow ? WeaponKind.Shotgun : WeaponKind.Bow;
            }

            RunProgress next = profile.DepartFirstVoyage(dice.Next(), recommendation);
            if (next == null)
            {
                return;
            }

            if (!SaveProfile())
            {
                profile.LastRunId--;
                checkpointError = notice;
                return;
            }

            run = next;
            ObserveVoyage(retry ? "retry" : "start");
            EnterNode(1);
        }

        private void ChooseFirstWeapon(WeaponKind kind)
        {
            if (savePending || page != Page.FirstChoice || run == null || run.FirstChoice != 1)
            {
                return;
            }

            // 저장 성공 전까지 화면과 원본은 대기 상태로 유지합니다.
            string previousCheckpoint = profile.Checkpoint;
            RunProgress candidate = ReadJson<RunProgress>(previousCheckpoint);
            if (candidate == null || candidate.RunId != run.RunId || !candidate.ChooseFirstWeapon(kind))
            {
                return;
            }

            profile.Checkpoint = JsonUtility.ToJson(candidate);
            if (!SaveProfile())
            {
                profile.Checkpoint = previousCheckpoint;
                return;
            }

            run = candidate;
            notice = "";
            ObserveVoyage("choice");
            page = Page.Map;
        }

        private void EnterNode(int lane)
        {
            if (savePending || run == null || !run.Enter(lane))
            {
                return;
            }

            selectedGear = -1;
            notice = "";
            ObserveVoyage("enter");
            switch (run.Node)
            {
                case NodeKind.Shop: page = Page.Shop; break;
                case NodeKind.Rest: page = Page.Rest; break;
                case NodeKind.Bonus: page = Page.Bonus; break;
                default:
                    page = Page.Battle;
                    PuzzleBoard board = run.IsComparisonBattle ? PuzzleBoard.CreateComparison(dice.Next()) :
                        new PuzzleBoard(dice.Next(), run.Size, run.Size, squares: true);
                    BindBattle(board, run.StartFight());
                    statusMessage = "직선 3개 또는 2×2 사각형을 맞추세요";
                    break;
            }
        }

        private void CompleteNode()
        {
            if (savePending || !run.Advance())
            {
                return;
            }

            // 진행 중 상태와 저장본이 같은 객체를 공유하지 않도록 완료된 지도만 직렬화합니다.
            profile.Checkpoint = JsonUtility.ToJson(run);
            notice = "";
            savePending = !SaveProfile();
            page = run.FirstChoice == 1 ? Page.FirstChoice : Page.Map;
        }

        private void EndEncounter(BattlePhase result)
        {
            if (run == null || !run.InNode || run.Settled || run.Completed)
            {
                return;
            }

            lastNode = run.Node;
            lastStage = run.Stage;
            if (result == BattlePhase.Abandoned)
            {
                LeaveRun();
                return;
            }

            if (result == BattlePhase.Lost)
            {
                run.Kills += battleModel.Kills;
                run.PierceUses += battleModel.PierceUses;
                run.GuardUses += battleModel.GuardUses;
                profile.Settle(run);
                ObserveVoyage("loss");
                savePending = !SaveProfile();
                page = Page.Defeat;
                return;
            }

            if (!run.Win())
            {
                return;
            }

            profile.RecordVictory(run);
            lastReward = run.Reward;
            ObserveVoyage(lastNode == NodeKind.Boss ? "boss_clear" : "win");
            // 보스 결과는 이전 구간의 수치를 표시하지만 재개 지점은 다음 구간입니다.
            if (lastNode == NodeKind.Battle || lastNode == NodeKind.Boss)
            {
                CompleteNode();
            }

            if (run.FirstChoice != 1)
            {
                page = lastNode == NodeKind.Elite ? Page.Prize : Page.Victory;
            }
        }

        private void LeaveRun()
        {
            if (savePending)
            {
                return;
            }

            ObserveVoyage(profile.CanResume ? "leave" : "abandon");
            if (!profile.CanResume)
            {
                profile.Settle(run);
                if (!SaveProfile())
                {
                    savePending = true;
                    run = null;
                    page = Page.Home;
                    return;
                }
            }

            RestartGame();
        }

        private void ResumeRun()
        {
            if (savePending)
            {
                return;
            }

            run = SavedRun();
            if (run != null)
            {
                page = run.FirstChoice == 1 ? Page.FirstChoice : Page.Map;
                ObserveVoyage("resume");
            }
        }

        private void ReplaceRun()
        {
            if (savePending)
            {
                return;
            }

            RunProgress saved = SavedRun();
            if (saved != null)
            {
                run = saved;
                ObserveVoyage("abandon");
                profile.Settle(saved);
                savePending = !SaveProfile();
                run = null;
                page = Page.Difficulty;
            }
        }

        private void ConfirmExit()
        {
            if (page != Page.Menu)
            {
                previous = page;
            }
            page = Page.Exit;
        }
    }
}
