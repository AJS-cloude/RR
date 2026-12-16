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
            Cover
        }

        private const string SaveKey = "Subcom.Campaign.v1";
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
            return saved != null && saved.IsValid() ? saved : null;
        }

        private void SaveProfile()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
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
            run = profile.Depart(starter, difficulty, enemyElement, selectedElement, dice.Next());
            if (run == null)
            {
                return;
            }

            SaveProfile();
            page = Page.Map;
        }

        private void EnterNode(int lane)
        {
            if (!run.Enter(lane))
            {
                return;
            }

            selectedGear = -1;
            notice = "";
            switch (run.Node)
            {
                case NodeKind.Shop: page = Page.Shop; break;
                case NodeKind.Rest: page = Page.Rest; break;
                case NodeKind.Bonus: page = Page.Bonus; break;
                default:
                    page = Page.Battle;
                    BindBattle(new PuzzleBoard(dice.Next(), run.Size, run.Size, squares: true), run.StartFight());
                    statusMessage = "직선 3개 또는 2×2 사각형을 맞추세요";
                    break;
            }
        }

        private void CompleteNode()
        {
            if (!run.Advance())
            {
                return;
            }

            // 진행 중 상태와 저장본이 같은 객체를 공유하지 않도록 완료된 지도만 직렬화합니다.
            profile.Checkpoint = JsonUtility.ToJson(run);
            SaveProfile();
            notice = "";
            page = Page.Map;
        }

        private void EndEncounter(BattlePhase result)
        {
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
                profile.Settle(run);
                SaveProfile();
                page = Page.Defeat;
                return;
            }

            run.Win();
            lastReward = run.Reward;
            if (run.Node == NodeKind.Battle)
            {
                CompleteNode();
            }

            page = lastNode == NodeKind.Elite ? Page.Prize : Page.Victory;
        }

        private void LeaveRun()
        {
            if (!profile.CanResume)
            {
                profile.Settle(run);
                SaveProfile();
            }

            RestartGame();
        }

        private void ResumeRun()
        {
            run = SavedRun();
            if (run != null)
            {
                page = Page.Map;
            }
        }

        private void ReplaceRun()
        {
            RunProgress saved = SavedRun();
            if (saved != null)
            {
                profile.Settle(saved);
                SaveProfile();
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
