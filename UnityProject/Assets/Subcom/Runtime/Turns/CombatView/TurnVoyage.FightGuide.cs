using UnityEngine;

namespace Subcom.Turns
{
    // 첫 전투의 조작 안내. 순서는 모델의 TutorialStep을 따르고, 무기·예상 피해 확인만 화면에서 끼워 넣는다.
    public sealed partial class TurnVoyage
    {
        // 화면에 보이는 순서다. 번호가 '1 / 6'의 앞자리가 된다.
        private enum FightLesson
        {
            None, Weapon, Target, Water, Forecast, Wind, Free
        }

        private static readonly string[] FightLessonKeys =
            { "", "fight.weapon", "fight.target", "fight.water", "fight.forecast", "fight.wind", "fight.free" };

        // 모델을 바꾸지 않는 확인 단계라 저장하지 않는다. 전투를 다시 열면 한 번 더 안내한다.
        private bool fightWeaponSeen;
        private bool fightForecastSeen;

        /// <summary>지금 눌러야 하는 단계. 연출 중이거나 창이 열려 있으면 None이다.</summary>
        private FightLesson FightLessonNow
        {
            get
            {
                if (!FightReady || battle.InFever || battle.FeverPrompt)
                {
                    return FightLesson.None;
                }
                return battle.TutorialStep switch
                {
                    0 => fightWeaponSeen ? FightLesson.Target : FightLesson.Weapon,
                    1 => FightLesson.Water,
                    2 => fightForecastSeen ? FightLesson.Wind : FightLesson.Forecast,
                    3 when battle.Turn == 1 => FightLesson.Free,
                    _ => FightLesson.None
                };
            }
        }

        private static bool OnBoard(FightLesson lesson) =>
            lesson == FightLesson.Water || lesson == FightLesson.Wind || lesson == FightLesson.Free;

        private Rect FightLessonRect(FightLesson lesson)
        {
            switch (lesson)
            {
                case FightLesson.Weapon:
                    Rect slot = FightWeaponRect(0);
                    slot.y += FightUpperShift;
                    return slot;
                case FightLesson.Target:
                    return EnemyTouchRect(0);
                case FightLesson.Forecast:
                    Rect status = FightStatusRect;
                    status.y += FightUpperShift;
                    return status;
                default:
                    Rect pair = FightPairRect();
                    pair.position += FightBoardRect.position;
                    return pair;
            }
        }

        // 바꿀 두 칸을 묶은 영역. 판 안의 좌표다.
        private Rect FightPairRect()
        {
            Rect first = FightCellRect(battle.HintA);
            Rect second = FightCellRect(battle.HintB);
            return Rect.MinMaxRect(Mathf.Min(first.x, second.x), Mathf.Min(first.y, second.y),
                Mathf.Max(first.xMax, second.xMax), Mathf.Max(first.yMax, second.yMax));
        }

        // 안내한 곳과 일시정지가 아니면 누름을 버리고 다시 알려 준다.
        private bool FightLessonBlocks(Vector2 point)
        {
            FightLesson lesson = FightLessonNow;
            if (lesson == FightLesson.None || FightPauseHit.Contains(point) || FightLessonRect(lesson).Contains(point))
            {
                return false;
            }
            RemindFightLesson();
            return true;
        }

        private void RemindFightLesson()
        {
            Chime(Sfx.Invalid);
            FightMessage(StoryBook.Line(OnBoard(FightLessonNow) ? "fight.hintOnly" : "fight.brightOnly"));
        }

        // 두 칸 중 하나에서 다른 쪽으로 끌면 모델이 받을 수 있는 교환이라도 막는다.
        private bool FightLessonBlocksSwap(int from, int to)
        {
            if (!OnBoard(FightLessonNow) || (from == battle.HintA && to == battle.HintB) ||
                (from == battle.HintB && to == battle.HintA))
            {
                return false;
            }
            ClearFightTouch();
            RemindFightLesson();
            return true;
        }

        /// <summary>판 밖의 단계를 처리했으면 true. 판 위의 단계는 평소의 룬 교환으로 처리한다.</summary>
        private bool HandleFightLesson(Vector2 point)
        {
            FightLesson lesson = FightLessonNow;
            if (lesson == FightLesson.None || OnBoard(lesson) || !FightLessonRect(lesson).Contains(point))
            {
                return false;
            }
            // 잘못 눌렀을 때의 문구가 다음 단계의 지시를 가리지 않게 지운다.
            fightNoticeUntil = 0;
            switch (lesson)
            {
                case FightLesson.Weapon:
                    fightWeaponSeen = true;
                    ShowFightDetails(FightPopup.Weapon);
                    break;
                case FightLesson.Target:
                    FightSelect(0);
                    break;
                case FightLesson.Forecast:
                    fightForecastSeen = true;
                    ShowFightDetails(FightPopup.Status);
                    break;
            }
            return true;
        }

        private void DrawFightGuide()
        {
            // 안내로 연 창은 닫는 버튼까지 알려 준다.
            if (battle.TutorialStep >= 0 && battle.TutorialStep < 3 &&
                (FightOverlay == FightPopup.Weapon || FightOverlay == FightPopup.Status))
            {
                GuideMark(FightDialogClose);
                return;
            }
            FightLesson lesson = FightLessonNow;
            if (lesson == FightLesson.None)
            {
                return;
            }
            Rect spot = FightLessonRect(lesson);
            GuideDim(spot, 1200 + FightExtraHeight);
            GuideRim(spot);
            // 일시정지는 안내 중에도 누를 수 있으므로 딤 위에 다시 그린다.
            DrawFightPause();
            string key = FightLessonKeys[(int)lesson];
            // 앞선 교환의 연쇄 문구가 남아 지시를 가리지 않게, 잘못 눌렀을 때의 문구만 대신 보인다.
            bool notice = fightNoticeUntil > fightClock &&
                (fightNotice == StoryBook.Line("fight.hintOnly") || fightNotice == StoryBook.Line("fight.brightOnly"));
            GuidePanel(spot, !OnBoard(lesson), StoryBook.Line(key), notice ? fightNotice : StoryBook.Line(key, 1),
                $"{(int)lesson} / {FightLessonKeys.Length - 1}");
        }

        private Rect? FightGuideHover(Vector2 point)
        {
            FightLesson lesson = FightLessonNow;
            if (lesson == FightLesson.None || FightPauseHit.Contains(point))
            {
                return FightHoverArea(point);
            }
            Rect spot = FightLessonRect(lesson);
            return spot.Contains(point) ? spot : (Rect?)null;
        }
    }
}
