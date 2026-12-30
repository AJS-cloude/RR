using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly string[] FightActions = { "Heal", "Defend", "Buff", "Weaken", "Attack", "Heavy", "Attack", "Summon" };
        // 전용 그림이 오기 전의 임시 구분. 순서는 TurnRole이며, 전사·사수 그림에 색조를 입히고 폭뢰낭은 e3 시트를 쓴다.
        // 폭풍방패는 보스 그림에 색조만 입힌다.
        private static readonly int[] RoleSprites = { 0, 0, 0, 1, 3, 0, 0, 1, 1, 2, 2, 2, 2, 0, 2, 2, 2 };
        private static readonly Color[] RoleTints =
        {
            Color.white, new(0.45f, 0.55f, 1f), new(1f, 0.6f, 0.25f), new(0.6f, 0.9f, 1f), Color.white,
            new(0.75f, 0.6f, 0.45f), new(0.6f, 0.95f, 0.55f), new(1f, 0.85f, 0.4f),
            new(0.8f, 0.6f, 1f), new(0.6f, 0.75f, 0.85f), new(1f, 0.6f, 0.25f), new(0.55f, 0.85f, 0.45f),
            new(0.75f, 0.55f, 0.75f),
            new(0.55f, 0.75f, 1f),
            new(1f, 0.95f, 0.4f), new(0.7f, 0.45f, 0.4f), new(1f, 0.4f, 0.4f)
        };
        // 고정 피해와 반사는 전용 아이콘이 없어 공격·반격 아이콘에 색을 입힌다.
        private static readonly Color FixedTint = new(0.85f, 0.55f, 1f);
        private static readonly Color ReflectTint = new(0.55f, 0.9f, 1f);
        // 적은 규루 오른쪽에 한 줄로 서고 한 마리가 세로 열 하나를 쓴다. 소환을 합쳐도 최대 셋이다.
        private const float EnemyAreaLeft = 228;
        private const float EnemyAreaRight = 596;

        private float EnemyColumnWidth => (EnemyAreaRight - EnemyAreaLeft) / FightEnemies.Length;
        // 규루의 발과 같은 높이다.
        private float EnemyGround => 56 + FieldHeight * (65f / 96f);
        // 피해 요약과 안내 문구 띠의 위쪽.
        private float FightNoticeY => 56 + FieldHeight - 35;

        // 소환병이 둘인 보스·정예전은 본체를 가운데에 세운다.
        private int EnemyColumn(int i)
        {
            bool centered = FightEnemies.Length == 3 &&
                (FightEnemies[0].Boss || FightEnemies[0].Elite || FightEnemies[0].SemiElite);
            return centered && i < 2 ? 1 - i : i;
        }

        private Vector2 EnemyCenter(int i) => new(EnemyAreaLeft + (EnemyColumn(i) + 0.5f) * EnemyColumnWidth,
            EnemyGround - FightEnemySize(i) * 0.3f);

        private float FightEnemySize(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            if (!enemy.Elite && !enemy.Boss)
            {
                float normal = FightEnemies.Length == 3 ? 116 : 129;
                // 준정예는 일반 적보다 크게, 정예보다 작게 세운다.
                return enemy.SemiElite ? Mathf.Min(normal * 1.12f, FieldHeight * 0.55f) : normal;
            }
            return Mathf.Min(158, FieldHeight * 0.55f);
        }

        // 적 발밑의 HP 바. 타격 흔들림은 따라가지 않는다.
        private Rect FightEnemyLifeRect(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            float width = Mathf.Min(EnemyColumnWidth - 16, enemy.Boss ? 128 : enemy.Elite ? 116 : 100);
            return new Rect(EnemyCenter(i).x - width / 2, EnemyGround + 6, width, 20);
        }

        private void DrawFightEnemyLife(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            Rect bar = FightEnemyLifeRect(i);
            FightBox(bar, enemy.Elite || enemy.Boss ? FightGold : FightInk);
            FightGauge(new Rect(bar.x + 2, bar.y + 2, bar.width - 4, bar.height - 4), "LifeFill",
                enemy.Hp / (float)enemy.MaxHp);
            FightText(new Rect(bar.x, bar.y - 2, bar.width, bar.height + 4), $"{enemy.Hp}/{enemy.MaxHp}", 19, FightCream);
        }

        // 위의 배속·일시정지 판정(y 80까지) 아래부터 HP 바 밑까지의 세로 열이다.
        private Rect EnemyTouchRect(int i)
        {
            float left = EnemyAreaLeft + EnemyColumn(i) * EnemyColumnWidth;
            return Rect.MinMaxRect(left, FightPauseHit.yMax, left + EnemyColumnWidth, EnemyGround + 44);
        }

        // 머리 위의 다음 행동 칸.
        private Rect EnemyIntentRect(int i)
        {
            Vector2 center = EnemyCenter(i);
            float width = Mathf.Min(EnemyColumnWidth - 4, 118);
            return new Rect(center.x - width / 2, center.y - FightEnemySize(i) * 0.3f - 64, width, 60);
        }

        // 다음 행동 칸 바로 아래의 짧은 표시. 첫 줄은 속성 능력, 둘째 줄은 탄을 줄이는 공격 예고다.
        private Rect EnemyWardRect(int i, int line)
        {
            float width = Mathf.Min(EnemyColumnWidth - 2, 150);
            return new Rect(EnemyCenter(i).x - width / 2, EnemyIntentRect(i).yMax - 2 + line * 19, width, 19);
        }

        private void DrawFightWard(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            if (enemy.Ward != "")
            {
                FightBox(EnemyWardRect(i, 0), FightInk, 6);
                FightText(EnemyWardRect(i, 0), enemy.Ward, 15, FightAqua);
            }
            bool attacking = !enemy.Cancelled && !enemy.Disabled && enemy.Groggy == 0 &&
                (enemy.Action == TurnAction.Attack || enemy.Action == TurnAction.Heavy);
            if (enemy.AmmoBurn > 0 && attacking)
            {
                FightBox(EnemyWardRect(i, 1), FightInk, 6);
                FightText(EnemyWardRect(i, 1), $"공격 시 탄 -{enemy.AmmoBurn}%", 15, FightCoral);
            }
        }

        // 1회 안내 띠는 전장 밖에 둔다. 무기 안내(upper)는 무기 줄이 보이게 상태 칸에, 나머지는 무기 줄에 놓는다.
        private Rect FightStoryRect(int lines, bool upper)
        {
            float height = lines * FightStoryRow(lines) + 2;
            return new Rect(4, (upper ? 318 : 409) + FightUpperShift, 592, height);
        }

        private static float FightStoryRow(int lines) => lines > 2 ? 25 : 28;

        // 그림의 오른쪽, HP 바 바로 위.
        private Rect EnemyTraitRect(int i) => new(EnemyCenter(i).x + Mathf.Min(EnemyColumnWidth / 2, 80) - 41,
            FightEnemyLifeRect(i).y - 46, 41, 44);

        private void DrawFightEnemy(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            bool hit = (fightImpact?.Enemy == i || ReleaseDamage(i) > 0) && ImpactAge < 0.3f;
            if (fightEvent?.Kind == Kind.Death && fightEvent.Enemy == i && enemy.Role == TurnRole.SparkSac &&
                fightEvent.Text == "폭발")
            {
                FightSprite(fightImpacts[(int)Realtime.Element.Lightning], fightElapsed, EnemyCenter(i),
                    FightEnemySize(i) * 1.3f);
                return;
            }
            if (!enemy.Alive && !hit)
            {
                return;
            }
            Vector2 center = EnemyCenter(i);
            float size = FightEnemySize(i);
            bool acting = fightEvent?.Kind == Kind.EnemyAction && fightEvent.Enemy == i;
            if (!fightCalm)
            {
                if (hit)
                {
                    center.x += Mathf.Sin(Mathf.PI * ImpactAge / 0.3f) * 8;
                }
                if (acting)
                {
                    center.x -= Mathf.Sin(Mathf.PI * FightFraction) * 26;
                }
            }
            if (enemy.Elite || enemy.Enhanced || enemy.Phase == 3)
            {
                FightPicture(FightImage(enemy.Phase == 3 ? "FeverAura" : "EliteAura"), FightCenter(center, size));
            }
            Color previous = GUI.color;
            if (!enemy.Alive)
            {
                GUI.color = new Color(1, 1, 1, Mathf.Clamp01(1 - ImpactAge / 0.3f));
            }
            if (enemy.Boss)
            {
                if (enemy.Phase == 3)
                {
                    GUI.color *= new Color(1, 0.67f, 0.63f);
                }
                GUI.color *= RoleTints[(int)enemy.Role];
                GUI.DrawTextureWithTexCoords(FightCenter(center, size), Art("Enemies/Turn1219/TideCrown"),
                    new Rect(enemy.Phase > 1 ? 0.5f : 0, 0, 0.5f, 1), true);
            }
            else
            {
                int sprite = enemy.Name == "사수" ? 1 : 0;
                if (enemy.Enhanced || enemy.Elite)
                {
                    sprite = 2;
                }
                if (enemy.Role != TurnRole.None)
                {
                    sprite = RoleSprites[(int)enemy.Role];
                    GUI.color *= RoleTints[(int)enemy.Role];
                }
                FightSprite(hit ? fightHurt[sprite] : fightWait[sprite], hit ? ImpactAge : fightPoseClock, center, size);
                if (enemy.Enhanced)
                {
                    Vector2 wand = center + Vector2.left * size * 0.22f;
                    Matrix4x4 old = GUI.matrix;
                    RotateFightImage(wand, -38);
                    FightPicture(fightGear.WeaponIcon((int)Realtime.WeaponKind.Staff), FightCenter(wand, size * 0.54f));
                    GUI.matrix = old;
                }
            }
            GUI.color = previous;
            if (enemy.Alive && (fightEvent?.Target ?? battle.Target) == i)
            {
                float frame = enemy.Boss ? size * 0.9f : size * 0.76f;
                frame = Mathf.Min(frame, EnemyColumnWidth - 4);
                if (FightEnemies.Length == 1)
                {
                    frame = size * 0.92f;
                }
                FightPicture(FightImage("Target"), FightCenter(center, frame));
                // HP 바와 숫자를 가리지 않게 바의 아래에 둔다.
                Rect bar = FightEnemyLifeRect(i);
                FightPicture(FightImage("Selected"), new Rect(bar.center.x - 11, bar.yMax + 2, 22, 14));
            }
        }

        private static string FightTrait(TurnEnemy enemy)
        {
            if (enemy.Effects.Count > 0)
            {
                return enemy.Effects[0].Type.ToString();
            }
            if (enemy.Thorns > 0)
            {
                return "Thorns";
            }
            if (enemy.Reflection > 0 || enemy.Counter > 0)
            {
                return "Counter";
            }
            if (enemy.Explosion > 0 || enemy.Role == TurnRole.SparkSac)
            {
                return "Skull";
            }
            if (enemy.Role == TurnRole.ShieldKeeper)
            {
                return "Defend";
            }
            if (enemy.Role == TurnRole.Drummer)
            {
                return "Buff";
            }
            if (System.Array.Exists(enemy.Resist, r => r == 100))
            {
                return "Immune";
            }
            if (enemy.Shield > 0 || enemy.Reduction > 0)
            {
                return "Shield";
            }
            return System.Array.Exists(enemy.Resist, r => r > 0) ? "Resist" : "";
        }

        // 머리 위에 띄우는 짧은 값. 이름과 자세한 설명은 적 상세 창에 있다.
        private static string FightIntentValue(TurnEnemy enemy)
        {
            if (enemy.Groggy > 0)
            {
                return "그로기";
            }
            if (enemy.Cancelled || enemy.Disabled)
            {
                return "취소";
            }
            string times = enemy.Strikes > 1 ? "×" + enemy.Strikes : "";
            switch (enemy.Action)
            {
                case TurnAction.Attack when enemy.ChargeBonus > 0:
                    // 첫 타만 커서 타격당 수치 대신 총합을 적는다.
                    return (enemy.Damage * enemy.Strikes + enemy.ChargeBonus).ToString();
                case TurnAction.Attack:
                case TurnAction.Heavy:
                    return enemy.Damage + times;
                case TurnAction.Fixed:
                    return enemy.Amount + times;
                case TurnAction.Guard when enemy.Role == TurnRole.ShieldKeeper:
                    // 받는 방어가 적마다 달라 수치 대신 대상을 적는다.
                    return "전원";
                case TurnAction.Heal:
                case TurnAction.Guard:
                case TurnAction.Boost:
                    return "+" + enemy.Amount;
                default:
                    return enemy.Intent;
            }
        }

        private void DrawFightForecast(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            Rect panel = EnemyIntentRect(i);
            bool cancelled = enemy.Cancelled || enemy.Disabled || enemy.Groggy > 0;
            bool due = !cancelled && enemy.Ready == 1 && (enemy.Action == TurnAction.Attack ||
                enemy.Action == TurnAction.Heavy || enemy.Action == TurnAction.Fixed);
            bool chosen = (fightEvent?.Target ?? battle.Target) == i;
            string frame = due ? "IntentNow" : "Intent";
            FightFrame(cancelled ? "IntentSafe" : frame, panel, 13);
            if (chosen)
            {
                FightBox(new Rect(panel.x + 9, panel.y + 1, panel.width - 18, 2), FightGold);
                FightBox(new Rect(panel.x + 9, panel.yMax - 3, panel.width - 18, 2), FightGold);
            }
            bool bomb = enemy.Role == TurnRole.SparkSac;
            string action = enemy.Strikes > 1 ? "Multi" : bomb ? "Skull" : FightActions[(int)enemy.Action];
            string value = FightIntentValue(enemy);
            float width = FightTextWidth(value, 24) + 4;
            float left = panel.center.x - (28 + 4 + width) / 2;
            Color tint = GUI.color;
            if (!cancelled && enemy.Action == TurnAction.Fixed)
            {
                GUI.color *= FixedTint;
            }
            FightIcon(cancelled ? "Cancel" : action, left, panel.y + 5, 28);
            GUI.color = tint;
            Color ink = cancelled ? FightAqua : due ? FightCoral : FightCream;
            FightText(new Rect(left + 32, panel.y + 3, width, 32), value, 24, ink);
            if (due)
            {
                FightIcon("DueNow", panel.xMax - 16, panel.y - 4, 18);
            }
            int order = fightEvent?.Order(i) ?? battle.Order(i);
            FightIcon("Order", panel.x + 8, panel.y + 35, 22);
            FightText(new Rect(panel.x + 8, panel.y + 35, 22, 22), order > 0 ? order.ToString() : "–", 17, FightCream);
            string timing = enemy.Ready == 0 ? "발동" : $"{enemy.Ready}턴";
            if (enemy.Weakened)
            {
                timing += " 약화";
            }
            // 폭뢰낭은 멈춰 있어도 남은 턴을 지키므로 계속 보인다.
            if (!cancelled || bomb)
            {
                FightText(new Rect(panel.x + 30, panel.y + 34, panel.width - 36, 24), timing, 20,
                    enemy.Weakened ? FightAqua : FightCream);
            }
            if (enemy.Boss)
            {
                FightText(new Rect(panel.x - 8, panel.y - 24, panel.width + 16, 22), $"{enemy.Name} {enemy.Phase}단계", 18,
                    FightGold);
            }
            DrawFightWard(i);
            string trait = FightTrait(enemy);
            if (!string.IsNullOrEmpty(trait))
            {
                Rect box = EnemyTraitRect(i);
                FightBox(new Rect(box.x + 5, box.y + 7, 31, 31), FightInk, 6);
                bool reflect = enemy.Effects.Count == 0 && enemy.Thorns == 0 && enemy.Reflection > 0;
                if (reflect)
                {
                    GUI.color *= ReflectTint;
                }
                FightIcon(trait, box.x + 7, box.y + 9, 27);
                GUI.color = tint;
                if (enemy.Effects.Count > 0 || reflect)
                {
                    string note = reflect ? $"{enemy.Reflection}%" : $"{enemy.Effects[0].Turns}턴";
                    FightText(new Rect(box.x, box.yMax - 10, box.width, 18), note, 13, FightCream);
                }
            }
        }

        // 조작 안내(FightGuide)가 끝난 뒤 첫 전투가 끝날 때까지의 문구 열쇠. 없으면 null이다.
        private string FightTutorialKey()
        {
            if (battle.TutorialStep != 3 || battle.Turn == 1 || battle.InFever || battle.Training)
            {
                return null;
            }
            return battle.Turn == 2 ? "fight.after" : "fight.finish";
        }

        private string FightInstruction()
        {
            string key = FightTutorialKey();
            if (key != null)
            {
                return StoryBook.Line(key, 1);
            }
            if (!string.IsNullOrEmpty(battle.BossHint))
            {
                return battle.BossHint;
            }
            if (battle.InFever)
            {
                return "효과와 공격은 FEVER가 끝날 때 한꺼번에";
            }
            if (!string.IsNullOrEmpty(battle.PlayerStatus))
            {
                return battle.PlayerStatus;
            }
            if (battle.Target < 0)
            {
                return "교환마다 무작위 조준  ·  적을 눌러 지정";
            }
            return "";
        }

        // 안내 문구의 {0}은 이 전투의 FEVER 초다. StoryBook의 배열은 캐시이므로 고치지 않고 새 문자열을 만든다.
        private string FillFever(string line) => line.Replace("{0}", battle.FeverLength.ToString());

        // 글자를 줄여 넣으면 단어 중간에서 줄이 넘어갈 수 있어, 20으로 한 줄에 안 들어가는 안내는 띄어쓰기에서 나눈다.
        // 문장이 끝난 곳을 먼저 고른다. 여유 8은 화면 배율에 따른 글자 폭 오차다.
        private string[] FightStoryRows(string[] story)
        {
            if (story.Length < 2 || FightTextWidth(story[1], 20) <= FightStoryRect(2, false).width - 20)
            {
                return story;
            }
            string guide = story[1];
            int cut = -1;
            int best = int.MaxValue;
            for (int i = 1; i < guide.Length - 1; i++)
            {
                if (guide[i] != ' ')
                {
                    continue;
                }
                int score = Mathf.Abs(i * 2 - guide.Length) - (guide[i - 1] is '.' or ',' ? 8 : 0);
                if (score < best)
                {
                    best = score;
                    cut = i;
                }
            }
            return cut < 0 ? story : new[] { story[0], guide.Substring(0, cut), guide.Substring(cut + 1) };
        }

        // DrawFightNotices가 정하고 DrawFightTip이 상태 칸·무기 줄 위에 그린다.
        private string[] fightTipRows;

        private void DrawFightTip()
        {
            if (fightTipRows == null || !(fightTipStrip is Rect strip))
            {
                return;
            }
            int lines = fightTipRows.Length;
            float row = FightStoryRow(lines);
            FightBox(strip, FightInk, 6);
            for (int i = 0; i < lines; i++)
            {
                Color color = lines > 1 && i == 0 ? FightGold : FightCream;
                // 좁은 폭에 맞게 글자를 줄인다. 문구는 자르지 않는다.
                // 두 줄 이상인 안내의 첫 줄은 규루의 말이다.
                string text = lines > 1 && i == 0 ? VSpoken("speaker.gyuru", fightTipRows[i]) : fightTipRows[i];
                FightText(new Rect(strip.x + 6, strip.y + 1 + i * row, strip.width - 12, row), text, 20, color);
            }
        }

        private void DrawFightNotices()
        {
            fightTipRows = null;
            fightTipStrip = null;
            // 조작 안내 중에는 안내 칸 하나에만 문구를 보인다.
            if (FightLessonNow != FightLesson.None)
            {
                return;
            }
            float y = FightNoticeY;
            bool summary = fightHits > 0;
            string message = fightNoticeUntil > fightClock ? fightNotice : "";
            // 첫 항해의 지속 문구는 지시 한 줄만 전장 아래 끝에 넓게 둔다. 실패 문구가 있으면 그쪽이 먼저다.
            bool tutorial = false;
            if (!FightAnimating)
            {
                tutorial = string.IsNullOrEmpty(message) && FightTutorialKey() != null;
                if (!string.IsNullOrEmpty(battle.BossHint) || string.IsNullOrEmpty(message))
                {
                    message = FightInstruction();
                }
                StoryTip? tip = FightTip();
                if (tip.HasValue && FightOverlay == FightPopup.None)
                {
                    // 줄 나눔은 값을 채운 문구의 폭으로 정한다.
                    string[] rows = FightStoryRows(System.Array.ConvertAll(StoryBook.Lines(TipKey(tip.Value)), FillFever));
                    if (rows.Length > 0)
                    {
                        fightTipRows = rows;
                        fightTipStrip = FightStoryRect(rows.Length,
                            tip.Value == StoryTip.Empty || tip.Value == StoryTip.Skill);
                        // 강타 예고의 남은 턴 문구는 남긴다.
                        if (string.IsNullOrEmpty(battle.BossHint))
                        {
                            message = "";
                        }
                    }
                }
            }
            if (summary)
            {
                FightBox(new Rect(14, y, 151, 30), FightInk, 5);
                FightText(new Rect(19, y, 141, 29), $"{fightDamage} 피해 / {fightHits}타", 17, FightGold);
            }
            if (!string.IsNullOrEmpty(message))
            {
                float x = summary ? 174 : tutorial ? 4 : 50;
                float w = summary ? 411 : tutorial ? 592 : 500;
                FightBox(new Rect(x, y, w, 30), FightInk, 5);
                FightText(new Rect(x + 8, y, w - 16, 29), message, 18, FightCream);
            }
        }
    }
}
