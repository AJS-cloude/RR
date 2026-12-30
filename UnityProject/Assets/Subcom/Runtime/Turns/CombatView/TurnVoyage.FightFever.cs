using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    // FEVER 동안 쌓인 양의 표시와, 끝날 때 한 번에 보이는 일제 공격.
    public sealed partial class TurnVoyage
    {
        private const float ReleaseSeconds = 0.9f;
        private static readonly Rect FightHeldRect = new(6, 62, 216, 60);
        // 일제 공격 직전의 적. 적마다 받은 피해를 셈한다.
        private TurnEnemy[] fightReleaseBefore;
        private string fightReleaseNote;
        private int fightReleaseHp;

        // 모델이 FeverEnd와 Release 사이에 낸 타격 사건들은 하나씩 재생하지 않고 Release의 결과로 합친다.
        private List<TurnEvent> MergeFeverRelease(List<TurnEvent> events)
        {
            int start = events.FindIndex(x => x.Kind == Kind.FeverEnd);
            int end = events.FindIndex(x => x.Kind == Kind.Release);
            if (start < 0 || end < start)
            {
                return events;
            }
            fightReleaseBefore = events[start].Enemies;
            fightReleaseHp = events[start].PlayerHp;
            fightReleaseNote = "";
            for (int i = start + 1; i < end; i++)
            {
                TurnEvent step = events[i];
                bool told = step.Kind == Kind.Revive || step.Kind == Kind.Phase ||
                    (step.Kind == Kind.Status && step.Enemy >= 0 && step.Text.StartsWith("면역"));
                if (told)
                {
                    fightReleaseNote += (fightReleaseNote == "" ? "" : "  ·  ") + step.Text;
                }
            }
            List<TurnEvent> merged = events.GetRange(0, start + 1);
            merged.AddRange(events.GetRange(end, events.Count - end));
            return merged;
        }

        private void BeginFeverRelease(TurnEvent step)
        {
            fightImpact = null;
            fightImpactTime = fightPoseClock;
            fightHits = step.Hits;
            fightDamage = step.TotalDamage;
            Chime(Sfx.Shot);
            int lost = fightReleaseHp - step.PlayerHp;
            if (lost > 0)
            {
                fightHurtTime = fightPoseClock;
                haptics.Buzz(vClock);
            }
            string note = fightReleaseNote ?? "";
            if (lost > 0)
            {
                note = $"반격·가시  {lost}" + (note == "" ? "" : "  ·  " + note);
            }
            if (note != "")
            {
                FightMessage(note, 1.9f);
            }
        }

        private int ReleaseDamage(int i)
        {
            if (fightEvent?.Kind != Kind.Release || fightReleaseBefore == null || i >= fightReleaseBefore.Length)
            {
                return 0;
            }
            return fightReleaseBefore[i].Hp - FightEnemies[i].Hp;
        }

        private void DrawFightRelease()
        {
            if (fightEvent?.Kind != Kind.Release)
            {
                return;
            }
            for (int i = 0; i < FightEnemies.Length; i++)
            {
                int damage = ReleaseDamage(i);
                if (damage <= 0)
                {
                    continue;
                }
                Vector2 center = EnemyCenter(i);
                FightSprite(fightImpacts[WeaponEffect], ImpactAge, center, 130, fightWhiteImpact);
                float y = Mathf.Max(56, center.y - 43 - 30 * ImpactAge);
                FightText(new Rect(center.x - 60, y, 120, 37), $"−{damage}", 31, FightGold);
            }
        }

        private void DrawFightReleaseBanner()
        {
            if (fightEvent?.Kind != Kind.Release)
            {
                return;
            }
            FightBox(new Rect(121, FightBoardRect.y + 31, 358, 108), new Color(0.09f, 0.04f, 0.18f, 0.89f), 12);
            FightText(new Rect(121, FightBoardRect.y + 37, 358, 52), "일제 공격!", 42, FightGold);
            FightText(new Rect(121, FightBoardRect.y + 90, 358, 40), $"총 피해 {fightEvent.TotalDamage}", 28, FightCream);
        }

        // FEVER 중에는 공격 대신 쌓인 룬 수와 끝날 때의 공격 횟수를 보인다.
        private void DrawFightHeld()
        {
            if (!FightBurst || battle.Pending == null || battle.Pending.Count == 0)
            {
                return;
            }
            Rect box = FightHeldRect;
            FightBox(box, new Color(0.09f, 0.04f, 0.18f, 0.86f), 8);
            for (int i = 0; i < 5; i++)
            {
                float x = box.x + 4 + i * 42;
                FightIcon(VRunes[i], x, box.y + 5, 20);
                FightText(new Rect(x + 20, box.y + 3, 22, 24), battle.HeldRunes((Element)i).ToString(), 17, FightCream);
            }
            FightText(new Rect(box.x + 4, box.y + 31, box.width - 8, 26),
                $"공격 {battle.HeldAttacks}회  ·  스킬 {battle.HeldSkills}회", 17, FightGold);
        }
    }
}
