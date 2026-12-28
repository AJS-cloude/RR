using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom.Turns
{
    /// <summary>항구부터 전투와 정산까지 한 씬에서 진행한다.</summary>
    public sealed partial class TurnVoyage : MonoBehaviour
    {
        private enum Leaf
        {
            Main, Collection, Difficulty, Tutorial, Outfit, Locker, Relics, Supplies,
            ConfirmExit, Continue, ConfirmGear, Recycle, Ad, AfterFirst, Home, Payout,
            Settings, ConfirmSail, PortShop, ConfirmBuy, SpecialEntry
        }

        private const string DeckScene = "GyuruDeck";
        private const float VTapGuard = .35f;
        // 무기 체험에서 돌아올 때는 이어하기 창이 아니라 메인을 보여 준다.
        private static bool vReturnHome;

        private Voyage run;
        private TurnBattle battle;
        private bool paused;
        private int speed = 1;
        // 2026-12-21 사용자 결정: 개발 중에는 ×3을 열어 둔다. Android 배포판은 상품 권한만 확인한다.
#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_STANDALONE
        private const bool TripleOpenDuringDevelopment = true;
#else
        private const bool TripleOpenDuringDevelopment = false;
#endif
        private bool tripleUnlocked => TripleOpenDuringDevelopment || VoyageServices.Provider?.HasTripleSpeed == true;
        private int armorTier => run.Equipped[0] < 0 ? 0 : run.Inventory[run.Equipped[0]].Grade + 1;
        private Leaf leaf;
        private float uiScale;
        private Vector2 uiOrigin;
        private float FightExtraHeight { get; set; }
        private readonly Dictionary<string, Texture2D> vArt = new();
        private RunArtwork vRun;
        private EquipmentArtwork vEquipment;
        private InterfaceArtwork vUi;
        private BattleArtwork vBattle;
        private float vClock;
        private SoundBoard sounds;
        private Haptics haptics;
        private float feverSave;
        private string toast;
        private float toastUntil;
        // 저장 실패 안내가 끝나는 때. 그 전에는 화면 이동이나 다른 문구가 안내를 지우지 못한다.
        private float vSaveWarning;
        private int carriedRevives;
        private int vReportedRun;
        private int vArmed = -1;
        private int vSlot;
        private int vChoice = -1;
        private float vTapLock;
        private int vWeapon = 2;
        private int vElement = 3;
        private int vDifficulty;
        private int vShelf;
        private int vOption;
        private int vTransfer;
        private float vScroll;
        private readonly List<int> vCarried = new();

        private void Awake()
        {
            useGUILayout = false;
            Application.targetFrameRate = 60;
            var bank = Resources.Load<TurnArtBank>("TurnArtBank");
            for (int i = 0; i < bank.Keys.Length; i++)
            {
                vArt.Add(bank.Keys[i], bank.Pictures[i]);
            }
            vRun = Resources.Load<RunArtwork>("RunArtwork");
            vUi = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            vEquipment = Resources.Load<EquipmentArtwork>("EquipmentArtwork");
            vBattle = Resources.Load<BattleArtwork>("BattleArtwork");
            // 소리와 진동 설정은 항해 기록이 아니라 이 기기의 값이다.
            sounds = new SoundBoard(gameObject, VKey);
            haptics = new Haptics(VKey);
            Restore();
            if (run.Active)
            {
                leaf = vReturnHome ? Leaf.Home : Leaf.Continue;
            }
            vReturnHome = false;
#if !TURN_FLOW_REVIEW
            vCover = !vCoverSeen;
#endif
            VLayout();
        }

        private void OpenDeck()
        {
            // 돌아온 씬은 기록만 읽으므로 저장하지 못하면 옮기지 않는다.
            if (!SaveGame())
            {
                return;
            }
            vReturnHome = true;
            SceneManager.LoadScene(DeckScene);
        }

        private bool Chime(Sfx sound) => sounds != null && sounds.Play(sound, vClock);

        private Texture2D Art(string key) => vArt.TryGetValue(key, out var image) ? image : null;

        private void VLayout()
        {
            Rect safe = Screen.safeArea;
            uiScale = Mathf.Max(.01f, Mathf.Min(safe.width / 600, safe.height / 1200));
            FightExtraHeight = Mathf.Clamp(safe.height / uiScale - 1200, 0, 140);
            float height = battle != null && leaf == Leaf.Main ? 1200 + FightExtraHeight : 1200;
            uiOrigin = new Vector2(Mathf.Round(safe.center.x - 300 * uiScale),
                Mathf.Round(Screen.height - safe.center.y - height * uiScale * .5f));
        }

        private Vector2 Point() =>
            (new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) - uiOrigin) / uiScale;

        private void Update()
        {
            if (vFrozen)
            {
                return;
            }
            VLayout();
            float dt = Time.unscaledDeltaTime;
            vClock += dt;
#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (vFixture)
            {
                return;
            }
#endif
            if (vSavePending && vClock >= vSaveRetryAt)
            {
                SaveGame();
            }
            if (battle != null && leaf == Leaf.Main)
            {
                TickFight(dt);
                if (battle != null && leaf == Leaf.Main && !FightAnimating && battle.Finished)
                {
                    FinishBattle();
                }
                if (battle != null && battle.InFever && !paused && (feverSave -= dt) <= 0)
                {
                    SaveGame();
                    feverSave = .25f;
                }
            }
            else
            {
                VHandle();
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || run == null)
            {
                return;
            }
            Matrix4x4 old = GUI.matrix;
            Color tint = GUI.color;
            GUI.matrix = Matrix4x4.TRS(uiOrigin, Quaternion.identity, new Vector3(uiScale, uiScale, 1));
            GUI.color = Color.white;
            vActions.Clear();
            try
            {
                if (battle != null && leaf == Leaf.Main)
                {
                    DrawFight();
                }
                else
                {
                    vBehind = vInfo != null || vAskResume;
                    vGuide = VGuideNow();
                    VRender();
                    VDrawGuide();
                    vBehind = false;
                    VDrawInfo();
                    VDrawResumeAsk();
                    DrawHover(VHoverArea(Point()));
                }
                if (toastUntil > vClock && !string.IsNullOrEmpty(toast))
                {
                    VP(24, 1098, 552, 72, VInk, VGold);
                    VT(38, 1103, 524, 62, toast, 22, VGold);
                }
            }
            finally
            {
                GUI.color = tint;
                GUI.matrix = old;
            }
        }

        private void Go(Leaf page = Leaf.Main)
        {
            VEndSlide();
            vInfo = null;
            vAskResume = false;
            leaf = page;
            vScroll = 0;
            vArmed = -1;
            vRouteTapped = false;
            toastUntil = vSaveWarning;
            vActions.Clear();
            // 화면이 바뀐 직후의 연타가 같은 자리의 새 버튼을 누르지 않게 한다.
            vHeld = false;
            vTapLock = vClock + VTapGuard;
        }

        private void Tell(string message)
        {
            if (vSaveWarning > vClock)
            {
                return;
            }
            toast = message;
            toastUntil = vClock + 1.9f;
        }

        private bool Done(bool ok, string msg = null)
        {
            if (!ok)
            {
                Tell("조건과 보유 수량을 확인해 주세요");
                return false;
            }
            Go();
            if (run.Phase == VoyagePhase.Fight && battle == null)
            {
                BeginBattle();
            }
            bool saved = SaveGame();
            if (run.Phase == VoyagePhase.Result && vReportedRun != run.SettlementId)
            {
                vReportedRun = run.SettlementId;
                ReportVoyage();
            }
            // 저장 실패 안내를 성공 문구로 덮지 않는다.
            if (saved && msg != null)
            {
                Tell(msg);
            }
            return true;
        }

        // 성장 수치를 정할 근거. 잔액과 누계를 남기므로 앞 기록과의 차이가 한 항해의 유입이다. 개발판에서만 남는다.
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ReportVoyage()
        {
            var tiers = new int[3];
            for (int i = 0; i < run.Registered.Length; i++)
            {
                tiers[i / 60] += run.Registered[i] ? 1 : 0;
            }
            int shards = 0;
            Array.ForEach(run.Shards, count => shards += count);
            int ads = 9;
            Array.ForEach(run.Ads, left => ads -= left);
            Debug.Log($"[TurnVoyage] run={run.SettlementId} difficulty={run.Difficulty} reached={run.Reached} " +
                $"cleared={(run.Cleared ? 1 : 0)} defeated={(run.Defeated ? 1 : 0)} gold={run.SettledGold} " +
                $"earned={run.Earned} milestone={run.MilestoneBonus} gems={run.Coins} materials={run.Materials} " +
                $"gear={run.Inventory.Count} levels={string.Join("/", run.Levels)} shards={shards} " +
                $"t1={tiers[0]} t2={tiers[1]} t3={tiers[2]} ads={ads}");
        }

        private void Sail(int seed)
        {
            Realtime.Element element = run.TutorialDone ? (Realtime.Element)vElement : run.StarterElement;
            Done(run.Start(run.SailSeed(seed), vDifficulty, vWeapon, element));
        }

        private void BeginBattle()
        {
            var weapons = new TurnWeapon[run.Weapons.Count];
            for (int i = 0; i < weapons.Length; i++)
            {
                VoyageWeapon w = run.Weapons[i];
                weapons[i] = new TurnWeapon(w.Code, w.Element, w.Charge, w.Tuned);
            }
            var bonuses = new TurnBonuses
            {
                ExtraMoves = run.ExtraMoves, AttackPercent = run.AttackPercent, StartArmor = run.StartArmor,
                EarthCapBonus = run.EarthCapBonus, FeverKeep = run.FeverKeep, SkillKeep = run.SkillKeep,
                Shuffles = run.Shuffles, PermanentRevives = run.PermanentRevives,
                ConsumableRevives = run.ConsumableRevives, KeepArmor = run.KeepArmor,
                WaterBonus = run.WaterBonus, FireBonus = run.FireBonus, LightningBonus = run.LightningBonus,
                FeverExtra = run.FeverExtra, ChainDouble = run.ChainDouble,
                FirstMoveLoss = run.NextMoveLoss, EnemyHp = run.NextEnemyHp
            };
            battle = TurnBattle.Create(unchecked(run.Seed ^ run.Floor * 73939 ^ run.Branch * 29), run.Difficulty,
                run.Floor, FightKind(run.Stop), run.Hp, run.MaxHp, weapons, run.Potions, run.Fever + run.StartFever, false, bonuses,
                run.EnemyRule, run.FoeRole);
            carriedRevives = run.ConsumableRevives;
            paused = false;
            ResetFightView();
        }

        private static TurnFight FightKind(StopKind stop) => stop switch
        {
            StopKind.Elite => TurnFight.Elite,
            StopKind.Special => TurnFight.Special,
            StopKind.Boss => TurnFight.Boss,
            _ => TurnFight.Normal
        };

        private void FinishBattle()
        {
            Chime(battle.Won ? Sfx.Win : Sfx.Lose);
            if (battle.Training)
            {
                FinishTraining();
                return;
            }
            SettleBattle();
        }

        private void SettleBattle()
        {
            bool won = battle.Won;
            vOption = 0;
            vPack = -1;
            vRelic = -1;
            vPayout.Clear();
            // 전투 중에 업데이트로 최대 HP가 낮아졌을 수 있다.
            run.Hp = Mathf.Min(battle.Hp, run.MaxHp);
            run.Fever = battle.Fever;
            run.Potions = (int[])battle.Potions.Clone();
            for (int i = 0; i < run.Weapons.Count; i++)
            {
                run.Weapons[i].Charge = battle.Weapons[i].Charge;
            }
            run.ConsumeRevives(carriedRevives - battle.Bonuses.ConsumableRevives);
            battle = null;
            paused = false;
            Done(won ? run.Win() : run.Settle(true));
        }

        private void SuspendFight()
        {
            paused = true;
            SaveGame();
            Go(Leaf.Continue);
        }

        private void OnApplicationPause(bool background)
        {
            if (background && run != null)
            {
                // 이탈 전에 시작한 누름은 복귀 뒤의 Up 으로 완성하지 않는다.
                ClearFightTouch();
                vHeld = false;
                vPinching = false;
                VEndSlide();
                if (battle != null)
                {
                    paused = true;
                }
                SaveGame();
            }
        }

        private void OnApplicationFocus(bool focused)
        {
#if !TURN_FLOW_REVIEW
            if (!focused)
            {
                OnApplicationPause(true);
            }
#endif
        }

        private void OnApplicationQuit()
        {
            if (run != null)
            {
                SaveGame();
            }
        }

        private void OnDestroy()
        {
            ReleaseFightView();
            sounds?.Dispose();
        }
    }
}
