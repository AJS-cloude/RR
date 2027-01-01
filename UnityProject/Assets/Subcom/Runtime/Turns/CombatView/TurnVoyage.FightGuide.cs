using UnityEngine;

namespace Subcom.Turns
{
    // 첫 전투의 조작 안내. 순서는 모델의 TutorialStep을 따르고, 읽고 확인하는 단계만 화면에서 끼워 넣는다.
    // 당장 필요한 것만 다룬다. 스킬 모양·FEVER·강타 대응·특수 적은 처음 마주칠 때의 1회 안내가 맡는다.
    public sealed partial class TurnVoyage
    {
        // 화면에 보이는 순서다. 번호가 '1 / 7'의 앞자리가 된다.
        private enum FightLesson
        {
            None, Intent, Target, Runes, Water, Wind, EndTurn, Free, Fever
        }

        // 마지막 FEVER 단계는 훈련 섬에만 있다. 이전 저장의 안내 전투는 7단계다.
        private static readonly string[] FightLessonKeys =
        {
            "", "fight.intent", "fight.target", "fight.runes", "fight.water", "fight.wind", "fight.end", "fight.free",
            "fight.fever"
        };

        // 모델을 바꾸지 않는 확인 단계다. 훈련 섬만 저장해 이어 하고, 이전 안내 전투는 다시 열면 한 번 더 안내한다.
        private bool fightIntentSeen;
        private bool fightRunesSeen;
        private bool fightEndSeen;

        // 안내 중에만 보인다. 왼쪽 아래 소모품 자리이며, 안내 중에는 소모품을 쓸 수 없다.
        private Rect FightSkipRect => new(12, 1114 + FightExtraHeight, 200, 84);

        private void ResetFightLessons()
        {
            fightIntentSeen = false;
            fightRunesSeen = false;
            fightEndSeen = false;
        }

        /// <summary>지금 눌러야 하는 단계. 연출 중이거나 창이 열려 있으면 None이다.</summary>
        private FightLesson FightLessonNow
        {
            get
            {
                if (!FightReady || battle.InFever || battle.FeverPrompt)
                {
                    return FightLesson.None;
                }
                switch (battle.TutorialStep)
                {
                    case 0:
                        return fightIntentSeen ? FightLesson.Target : FightLesson.Intent;
                    case 1:
                        return fightRunesSeen ? FightLesson.Water : FightLesson.Runes;
                    case 2:
                        return FightLesson.Wind;
                    case 3 when battle.Turn == 1:
                        return fightEndSeen ? FightLesson.Free : FightLesson.EndTurn;
                    case 3 when battle.Training && battle.CanFever:
                        return FightLesson.Fever;
                    default:
                        return FightLesson.None;
                }
            }
        }

        private static bool OnBoard(FightLesson lesson) =>
            lesson == FightLesson.Water || lesson == FightLesson.Wind || lesson == FightLesson.Free;

        private Rect FightLessonRect(FightLesson lesson)
        {
            switch (lesson)
            {
                case FightLesson.Intent:
                    return FightIntentArea();
                case FightLesson.Target:
                    return EnemyTouchRect(0);
                case FightLesson.Runes:
                    return FightHelpHit;
                case FightLesson.Fever:
                    Rect fever = FightFeverRect;
                    fever.y += FightUpperShift;
                    return fever;
                case FightLesson.EndTurn:
                    Rect end = FightEndRect;
                    end.y += FightExtraHeight;
                    return end;
                default:
                    Rect pair = FightPairRect();
                    pair.position += FightBoardRect.position;
                    return pair;
            }
        }

        // 살아 있는 적의 머리 위 예고를 모두 묶는다.
        private Rect FightIntentArea()
        {
            Rect area = default;
            bool found = false;
            for (int i = 0; i < FightEnemies.Length; i++)
            {
                if (!FightEnemies[i].Alive)
                {
                    continue;
                }
                Rect intent = EnemyIntentRect(i);
                area = found ? Rect.MinMaxRect(Mathf.Min(area.x, intent.x), Mathf.Min(area.y, intent.y),
                    Mathf.Max(area.xMax, intent.xMax), Mathf.Max(area.yMax, intent.yMax)) : intent;
                found = true;
            }
            return area;
        }

        // 바꿀 두 칸을 묶은 영역. 판 안의 좌표다.
        private Rect FightPairRect()
        {
            Rect first = FightCellRect(battle.HintA);
            Rect second = FightCellRect(battle.HintB);
            return Rect.MinMaxRect(Mathf.Min(first.x, second.x), Mathf.Min(first.y, second.y),
                Mathf.Max(first.xMax, second.xMax), Mathf.Max(first.yMax, second.yMax));
        }

        // 안내한 곳, 건너뛰기, 일시정지가 아니면 누름을 버리고 다시 알려 준다.
        private bool FightLessonBlocks(Vector2 point)
        {
            FightLesson lesson = FightLessonNow;
            if (lesson == FightLesson.None || FightPauseHit.Contains(point) || FightSkipRect.Contains(point) ||
                FightLessonRect(lesson).Contains(point))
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

        /// <summary>판 밖의 단계나 건너뛰기를 처리했으면 true. 판 위의 단계는 평소의 룬 교환으로 처리한다.</summary>
        private bool HandleFightLesson(Vector2 point)
        {
            FightLesson lesson = FightLessonNow;
            if (lesson != FightLesson.None && FightSkipRect.Contains(point))
            {
                if (battle.Training)
                {
                    Chime(Sfx.Tap);
                    FinishTraining();
                }
                else
                {
                    SkipFightGuide();
                }
                return true;
            }
            if (lesson == FightLesson.None || OnBoard(lesson) || !FightLessonRect(lesson).Contains(point))
            {
                return false;
            }
            // 잘못 눌렀을 때의 문구가 다음 단계의 지시를 가리지 않게 지운다.
            fightNoticeUntil = 0;
            switch (lesson)
            {
                case FightLesson.Target:
                    FightSelect(0);
                    break;
                case FightLesson.Runes:
                    fightRunesSeen = true;
                    ShowFightDetails(FightPopup.Help);
                    break;
                case FightLesson.Fever:
                    FightStartFever();
                    break;
                // 아래 둘은 확인만 한다. 턴 종료도 실제로 누르지 않는다.
                case FightLesson.Intent:
                    fightIntentSeen = true;
                    Chime(Sfx.Tap);
                    break;
                case FightLesson.EndTurn:
                    fightEndSeen = true;
                    Chime(Sfx.Tap);
                    break;
            }
            if (battle.Training)
            {
                SaveGame();
            }
            return true;
        }

        private void SkipFightGuide()
        {
            if (!battle.SkipTutorial())
            {
                return;
            }
            fightNoticeUntil = 0;
            ClearFightTouch();
            Chime(Sfx.Tap);
            SaveGame();
        }

        private void DrawFightGuide()
        {
            // 안내로 연 창은 닫는 버튼까지 알려 준다.
            if (battle.TutorialStep >= 0 && battle.TutorialStep < 3 && FightOverlay == FightPopup.Help)
            {
                GuideMark(FightCloseRect);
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
            // 일시정지와 건너뛰기는 안내 중에도 누를 수 있으므로 딤 위에 그린다.
            DrawFightPause();
            FightButton(FightSkipRect, battle.Training ? "훈련 건너뛰기" : "안내 건너뛰기", true, false);
            string key = battle.Training && lesson == FightLesson.Intent ? "fight.island" : FightLessonKeys[(int)lesson];
            int total = FightLessonKeys.Length - (battle.Training ? 1 : 2);
            // 앞선 교환의 연쇄 문구가 남아 지시를 가리지 않게, 잘못 눌렀을 때의 문구만 대신 보인다.
            bool notice = fightNoticeUntil > fightClock &&
                (fightNotice == StoryBook.Line("fight.hintOnly") || fightNotice == StoryBook.Line("fight.brightOnly"));
            // 판 위와 화면 아래 끝의 자리는 안내 칸을 위에 둔다.
            GuidePanel(spot, !OnBoard(lesson) && lesson != FightLesson.EndTurn, StoryBook.Line(key),
                notice ? fightNotice : StoryBook.Line(key, 1), $"{(int)lesson} / {total}");
        }

        private Rect? FightGuideHover(Vector2 point)
        {
            FightLesson lesson = FightLessonNow;
            if (lesson == FightLesson.None || FightPauseHit.Contains(point))
            {
                return FightHoverArea(point);
            }
            if (FightSkipRect.Contains(point))
            {
                return FightSkipRect;
            }
            Rect spot = FightLessonRect(lesson);
            if (!spot.Contains(point))
            {
                return null;
            }
            // 강조 테두리는 판정만큼 넓지만 호버는 평소처럼 버튼 그림에만 칠한다.
            return lesson == FightLesson.Runes ? FightHelpRect : spot;
        }
    }
}
