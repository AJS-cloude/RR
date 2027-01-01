using UnityEngine;

namespace Subcom.Turns
{
    // 전투 화면의 호버 영역. 누르기 판정(FightInput)과 함께 바꾼다.
    public sealed partial class TurnVoyage
    {
        private void DrawFightHover(Vector2 point)
        {
            Rect? area = FightGuideHover(point);
            DrawHover(area, area == FightHelpRect ? FightHelpCorner : 6);
        }

        // 지금 누를 수 있는 것의 표시 영역. 찾을 때는 HandleFightTap·HandleFightDialog와 같은 판정을 쓰고,
        // 판정이 그림보다 넓은 버튼(머리줄, 무기 칸)은 그린 자리를 돌려준다.
        private Rect? FightHoverArea(Vector2 point)
        {
            if (FightOverlay != FightPopup.None)
            {
                return FightDialogHover(point);
            }
            if (FightPauseHit.Contains(point))
            {
                return FightPauseRect;
            }
            if (FightSpeedHit.Contains(point))
            {
                return FightSpeedRect;
            }
            if (!FightReady || FightTipCovers(point))
            {
                return null;
            }
            if (FightHelpHit.Contains(point))
            {
                return FightHelpRect;
            }
            if (!battle.FeverPrompt && FightBoardRect.Contains(point))
            {
                Rect cell = FightCellRect(FightCell(point));
                cell.position += FightBoardRect.position;
                return cell;
            }
            for (int i = 0; i < battle.Enemies.Length; i++)
            {
                if (battle.Enemies[i].Alive && EnemyTouchRect(i).Contains(point))
                {
                    return EnemyTouchRect(i);
                }
            }
            Rect? area = null;
            float shift = FightUpperShift;
            Vector2 local = point - new Vector2(0, shift);
            if (FightStatusRect.Contains(local))
            {
                area = FightStatusRect;
            }
            for (int i = 0; i < battle.Weapons.Length; i++)
            {
                if (FightWeaponRect(i).Contains(local))
                {
                    area = FightWeaponFrame(i);
                }
            }
            if (FightFeverRect.Contains(local) && battle.CanFever)
            {
                area = FightFeverRect;
            }
            if (FightShuffleRect.Contains(local) && battle.Shuffles > 0)
            {
                area = FightShuffleRect;
            }
            if (!area.HasValue)
            {
                // 판 아래 줄은 위쪽 표시와 내려가는 양이 다르다.
                shift = FightExtraHeight;
                local = point - new Vector2(0, shift);
            }
            if (FightEndRect.Contains(local) && battle.CanEnd)
            {
                area = FightEndRect;
            }
            for (int i = 0; i < battle.Potions.Length; i++)
            {
                if (FightPotionRect(i).Contains(local) && battle.Potions[i] >= 0 && !battle.InFever)
                {
                    area = FightPotionRect(i);
                }
            }
            if (area.HasValue)
            {
                Rect moved = area.Value;
                moved.y += shift;
                return moved;
            }
            return null;
        }

        private Rect? FightDialogHover(Vector2 point)
        {
            FightPopup popup = FightOverlay;
            if (popup == FightPopup.Pause)
            {
                for (int i = 1; i <= (tripleUnlocked ? 3 : 2); i++)
                {
                    if (FightRateRect(i).Contains(point))
                    {
                        return FightRateRect(i);
                    }
                }
                if (FightCalmRect.Contains(point))
                {
                    return FightCalmRect;
                }
                if (FightSuspendRect.Contains(point) && !battle.Finished)
                {
                    return FightSuspendRect;
                }
                if (FightDialogRight.Contains(point) && battle.Finished)
                {
                    return null;
                }
            }
            if (popup == FightPopup.Fever && FightPauseHit.Contains(point))
            {
                return FightPauseRect;
            }
            if (popup == FightPopup.Pause || popup == FightPopup.Fever || popup == FightPopup.End ||
                popup == FightPopup.Potion)
            {
                if (FightDialogLeft.Contains(point))
                {
                    return FightDialogLeft;
                }
                bool usable = popup != FightPopup.Potion || battle.CanUsePotion(fightDetail);
                return FightDialogRight.Contains(point) && usable ? FightDialogRight : (Rect?)null;
            }
            return FightCloseRect.Contains(point) ? FightCloseRect : (Rect?)null;
        }
    }
}
