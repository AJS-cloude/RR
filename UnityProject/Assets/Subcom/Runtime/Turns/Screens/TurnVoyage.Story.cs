using System;
using UnityEngine;

namespace Subcom.Turns
{
    /// <summary>처음 만난 상황의 1회 안내, 첫 메인 설명 카드, 새 기록의 시작 속성을 연결한다.</summary>
    public sealed partial class TurnVoyage
    {
        // 카드 번호는 저장하지 않는다. 마지막 카드 전에 끝내면 처음부터 다시 본다.
        private int vCard;

        // 첫 항해를 마치기 전의 메인에서만 연다. 문구를 읽지 못하면 열지 않아 진행이 막히지 않는다.
        private bool PortCardOpen => !run.TutorialDone && !run.Active && !vReadOnly && !run.Seen(StoryTip.Port) &&
            StoryBook.Lines("port.card").Length > 0;

        // 카드가 설명하는 메인의 자리. 첫 카드는 인사말이라 가리키는 곳이 없다.
        private static readonly Rect[] PortCardAreas =
            { default, VPortGearButton, VPortBookButton, new(290, 8, 298, 80) };

        // 아래 화면의 버튼을 모두 거두고 카드의 '다음'만 누를 수 있게 한다.
        private void VPortCard()
        {
            string[] cards = StoryBook.Lines("port.card");
            vCard = Math.Min(vCard, cards.Length - 1);
            vActions.Clear();
            GuideDim(vCard < PortCardAreas.Length ? PortCardAreas[vCard] : default, 1200);
            VP(24, 540, 552, 300, VInk, VGold);
            string[] rows = cards[vCard].Split('\n');
            for (int i = 0; i < rows.Length; i++)
            {
                VT(40, 556 + i * 50, 520, 48, rows[i], 23, i == 0 ? VGold : VWhite);
            }
            var next = new Rect(100, 744, 400, 84);
            VB(next.x, next.y, next.width, next.height, $"다음   {vCard + 1} / {cards.Length}", null, true);
            VLink(next.x, next.y, next.width, next.height, "안내카드", VNextCard);
            GuideMark(next);
        }

        private void VNextCard()
        {
            if (++vCard >= StoryBook.Lines("port.card").Length)
            {
                vCard = 0;
                run.MarkSeen(StoryTip.Port);
                SaveGame();
            }
            // 연타가 다음 카드나 그 아래 버튼을 바로 넘기지 않게 한다.
            vHeld = false;
            vTapLock = vClock + VTapGuard;
        }

        private static string TipKey(StoryTip tip) => "tip." + tip.ToString().ToLowerInvariant();

        // 말풍선 앞에 화자 이름을 붙인다. 상점 안내만 상인의 말이다. 이름을 읽지 못하면 문구만 보인다.
        private static string VSpoken(string speakerKey, string line)
        {
            string name = StoryBook.Line(speakerKey);
            return name.Length == 0 || line.Length == 0 ? line : name + " · " + line;
        }

        private static string VSpoken(string tipKey, int index) =>
            VSpoken(tipKey == "tip.shop" ? "speaker.shop" : "speaker.gyuru", StoryBook.Line(tipKey, index));

        // 그리기와 '본 것' 기록이 같은 판정을 쓴다. 지금 화면에 보이는 안내만 돌려준다.
        private StoryTip? VTip()
        {
            if (vCover || leaf != Leaf.Main)
            {
                return null;
            }
            if (battle != null)
            {
                return FightTip();
            }
            StoryTip tip;
            switch (run.Phase)
            {
                case VoyagePhase.Shop:
                    tip = StoryTip.Shop;
                    break;
                case VoyagePhase.Rest:
                    tip = run.BeforeBoss ? StoryTip.Gate : StoryTip.Rest;
                    break;
                case VoyagePhase.Event:
                    tip = StoryTip.Event;
                    break;
                case VoyagePhase.Relic:
                    tip = StoryTip.Relic;
                    break;
                case VoyagePhase.Claim when run.Pending.Kind == ProductKind.Weapon:
                    tip = StoryTip.Full;
                    break;
                case VoyagePhase.Result when run.Defeated:
                    tip = StoryTip.Lose;
                    break;
                // 문구가 다음 난이도의 해금을 말하므로 이번 정산에서 새로 열린 완주에서만 보인다.
                case VoyagePhase.Result when run.OpenedDifficulty:
                    tip = StoryTip.Clear;
                    break;
                case VoyagePhase.Map when run.TutorialDone && !vMapPreview:
                    tip = StoryTip.Map;
                    break;
                default:
                    return null;
            }
            return Unseen(tip);
        }

        // 문구를 읽지 못한 안내는 띄우지 않는다. 띄우지 않은 안내는 '본 것'으로 저장되지 않는다.
        private StoryTip? Unseen(StoryTip tip) =>
            run.Seen(tip) || !Array.Exists(StoryBook.Lines(TipKey(tip)), text => !string.IsNullOrEmpty(text))
                ? (StoryTip?)null
                : tip;

        // 전투 안내는 입력할 수 있을 때만 보인다. FEVER 확인창에서는 FEVER 안내만 보인다.
        private StoryTip? FightTip()
        {
            // 훈련 중에는 처음 안내를 본 것으로 남기지 않는다. 실제 항해에서 보여 준다.
            if (battle.Training || FightAnimating || battle.Finished || FightLessonNow != FightLesson.None ||
                (battle.TutorialStep >= 0 && battle.TutorialStep < 3))
            {
                return null;
            }
            if (FightOverlay == FightPopup.Fever)
            {
                return Unseen(StoryTip.Fever);
            }
            if (FightOverlay != FightPopup.None)
            {
                return null;
            }
            if (!string.IsNullOrEmpty(battle.BossHint) && !battle.Enemies[0].Cancelled &&
                Unseen(StoryTip.Heavy).HasValue)
            {
                return StoryTip.Heavy;
            }
            if (battle.CanFever && Unseen(StoryTip.Fever).HasValue)
            {
                return StoryTip.Fever;
            }
            StoryTip? met = FightMetTip();
            if (met.HasValue)
            {
                return met;
            }
            if (!battle.InFever && Array.Exists(battle.Potions, id => id >= 0) && Unseen(StoryTip.Potion).HasValue)
            {
                return StoryTip.Potion;
            }
            // 가장 마지막 순서. 지정 없이 적이 둘 이상인 내 차례에 조준 규칙을 한 번 알린다.
            bool aimless = battle.TutorialStep < 0 && !battle.InFever && battle.Target < 0 &&
                Array.FindAll(battle.Enemies, e => e.Alive).Length >= 2;
            return aimless ? Unseen(StoryTip.Aim) : null;
        }

        // 2층부터 처음 겪는 상황. 첫 항해의 문구와 FEVER 조작을 가리지 않는다. 위에 있는 것을 먼저 보인다.
        private StoryTip? FightMetTip()
        {
            if (battle.TutorialStep >= 0 || battle.InFever)
            {
                return null;
            }
            return FightMet(StoryTip.Bomb, Array.Exists(battle.Enemies, e => e.Alive && e.Role == TurnRole.SparkSac)) ??
                FightMet(StoryTip.Storm, Array.Exists(battle.Enemies,
                    e => e.Alive && e.LightningBreak > 0 && e.LightningCut >= 100)) ??
                FightMet(StoryTip.Immune, Array.Exists(battle.Enemies,
                    e => e.Alive && (e.FireCut >= 100 || e.LightningCut >= 100))) ??
                FightMet(StoryTip.Phase, battle.Enemies[0].Boss && battle.Enemies[0].Phase > 1) ??
                FightMet(StoryTip.Elite, battle.Kind == TurnFight.Elite) ??
                FightMet(StoryTip.Special, battle.Kind == TurnFight.Special) ??
                FightMet(StoryTip.Debuff, !string.IsNullOrEmpty(battle.PlayerStatus)) ??
                FightMet(StoryTip.Shuffle, fightAutoShuffled) ??
                FightMet(StoryTip.Empty, Array.Exists(battle.Weapons, w => w.Capacity > 0 && w.Ammo == 0)) ??
                FightMet(StoryTip.Skill, Array.Exists(battle.Weapons, w => w.Required > 0));
        }

        private StoryTip? FightMet(StoryTip tip, bool met) => met ? Unseen(tip) : null;

        // 안내가 보이는 동안의 다음 입력에서 본 것으로 저장한다. 앱 일시정지·종료는 부르지 않는다.
        private void VNoteTip()
        {
            // 정보 팝업에 가린 안내는 읽은 것으로 치지 않는다. 첫 항해의 단계는 길에 들어갈 때 끝난다.
            if (vInfo != null || VGuideNow() != null)
            {
                return;
            }
            StoryTip? tip = VTip();
            if (tip.HasValue && run.MarkSeen(tip.Value))
            {
                SaveGame();
            }
        }

        private void VTipPanel(StoryTip tip, float x, float y, float w, float h)
        {
            string key = TipKey(tip);
            VP(x, y, w, h, VInk, VGold);
            VT(x + 12, y + 4, w - 24, h / 2 - 4, VSpoken(key, 0), 22, VGold);
            VT(x + 12, y + h / 2, w - 24, h / 2 - 4, StoryBook.Line(key, 1), 22, VWhite);
        }

        // 새 기록은 시작 속성을 한 번 정해 바로 저장한다. 이전 저장은 화염을 유지한다.
        private void VRollStarter()
        {
#if !TURN_FLOW_REVIEW
            if (run.RollStarter((Realtime.Element)UnityEngine.Random.Range(0, 5)))
            {
                SaveGame();
            }
#endif
        }
    }
}
