using UnityEngine;
using Kind = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly string[] FightActions = { "Heal", "Defend", "Buff", "Weaken", "Attack", "Heavy", "Attack", "Summon" };
        private float EnemyRowHeight => Mathf.Min(106, (FieldHeight - 36) / FightEnemies.Length);

        private Vector2 EnemyCenter(int i)
        {
            int count = FightEnemies.Length;
            int row = i;
            if (count == 3 && (FightEnemies[0].Boss || FightEnemies[0].Elite))
            {
                row = i == 2 ? 2 : 1 - i;
            }
            float y = 56 + (FieldHeight - 36) / 2 + (row - (count - 1) / 2f) * EnemyRowHeight;
            return new Vector2(FightEnemies[i].Boss ? 271 : 289, y);
        }

        // 위의 배속·일시정지 판정(y 80까지)과 겹치지 않게 맨 윗줄의 위를 잘라 낸다.
        private Rect EnemyTouchRect(int i) => Rect.MinMaxRect(226,
            Mathf.Max(EnemyCenter(i).y - EnemyRowHeight / 2, FightPauseHit.yMax), 594,
            EnemyCenter(i).y + EnemyRowHeight / 2);

        private Rect FightForecastRect(int i)
        {
            float height = Mathf.Min(86, EnemyRowHeight - 4);
            return new Rect(371, EnemyCenter(i).y - height / 2, 219, height);
        }

        // 안내 띠는 특성 칸(x 331~)과 예보판(x 371~)의 왼쪽에 두고 전장 아래 끝에 맞춘다.
        private Rect FightStoryRect(int lines, bool raised)
        {
            float height = lines * FightStoryRow(lines) + 2;
            float bottom = 56 + FieldHeight - 5;
            return new Rect(4, bottom - height - (raised ? 32 : 0), 324, height);
        }

        private static float FightStoryRow(int lines) => lines > 2 ? 25 : 28;

        private Rect EnemyTraitRect(int i) => new(331, EnemyCenter(i).y - 22, 41, 44);

        private void DrawFightEnemy(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            bool hit = fightImpact?.Enemy == i && ImpactAge < 0.3f;
            if (!enemy.Alive && !hit)
            {
                return;
            }
            Vector2 center = EnemyCenter(i);
            float size = Mathf.Min(129, EnemyRowHeight * 1.32f);
            if (enemy.Elite || enemy.Boss)
            {
                size = FightEnemies.Length == 1 ? Mathf.Min(174, FieldHeight * 0.65f) : Mathf.Min(130, EnemyRowHeight * 1.1f);
            }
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
            FightBox(new Rect(center.x - size * 0.31f, center.y + size * 0.26f, size * 0.62f, 8),
                new Color(0.05f, 0.09f, 0.2f, 0.56f), 4);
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
                frame = Mathf.Min(frame, EnemyRowHeight - 4);
                if (FightEnemies.Length == 1)
                {
                    frame = size * 0.92f;
                }
                FightPicture(FightImage("Target"), FightCenter(center, frame));
                FightPicture(FightImage("Selected"), new Rect(center.x - 19, center.y + frame / 2 - 8, 38, 15));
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
            if (enemy.Counter > 0)
            {
                return "Counter";
            }
            if (enemy.Explosion > 0)
            {
                return "Skull";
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

        private void DrawFightForecast(int i)
        {
            TurnEnemy enemy = FightEnemies[i];
            float y = EnemyCenter(i).y;
            Rect panel = FightForecastRect(i);
            float height = panel.height;
            bool cancelled = enemy.Cancelled || enemy.Disabled;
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
            string action = enemy.Strikes > 1 ? "Multi" : FightActions[(int)enemy.Action];
            float first = y - height * 0.19f;
            float second = y + height * 0.19f;
            FightIcon(cancelled ? "Cancel" : action, 381, first - 12, 24);
            FightText(new Rect(408, first - 15, 111, 30), enemy.Intent, 18, due ? FightCoral : FightCream);
            if (due)
            {
                FightIcon("DueNow", 520, first - 9, 18);
            }
            string timing = enemy.Ready == 0 ? "발동" : $"{enemy.Ready}턴";
            if (cancelled)
            {
                timing = "취소";
            }
            FightText(new Rect(537, first - 15, 43, 30), timing, 18, cancelled ? FightAqua : FightCream);
            int order = fightEvent?.Order(i) ?? battle.Order(i);
            FightIcon("Order", 381, second - 12, 24);
            FightText(new Rect(381, second - 12, 24, 24), order > 0 ? order.ToString() : "–", 16, FightCream);
            string name = enemy.Boss ? $"{enemy.Name} {enemy.Phase}" : enemy.Name;
            FightText(new Rect(406, second - 15, 85, 30), name, 17, FightCream);
            FightText(new Rect(491, second - 15, 88, 30), $"HP {enemy.Hp}", 17, FightAqua);
            string trait = FightTrait(enemy);
            if (!string.IsNullOrEmpty(trait))
            {
                Rect box = EnemyTraitRect(i);
                FightBox(new Rect(box.x + 5, box.y + 7, 31, 31), FightInk, 6);
                FightIcon(trait, box.x + 7, box.y + 9, 27);
                if (enemy.Effects.Count > 0)
                {
                    FightText(new Rect(box.x, box.yMax - 10, box.width, 18), $"{enemy.Effects[0].Turns}턴", 13, FightCream);
                }
            }
        }

        // 조작 안내(FightGuide)가 끝난 뒤 첫 전투가 끝날 때까지의 문구 열쇠. 없으면 null이다.
        private string FightTutorialKey()
        {
            if (battle.TutorialStep != 3 || battle.Turn == 1 || battle.InFever)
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
                return "해로운 효과 면역  ·  반격과 가시 피해 주의";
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

        // 글자를 줄여 넣으면 단어 중간에서 줄이 넘어갈 수 있어, 18로 한 줄에 안 들어가는 안내는 띄어쓰기에서 나눈다.
        // 문장이 끝난 곳을 먼저 고른다. 여유 8은 화면 배율에 따른 글자 폭 오차다.
        private string[] FightStoryRows(string[] story)
        {
            if (story.Length < 2 || FightTextWidth(story[1], 18) <= FightStoryRect(2, false).width - 20)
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

        private void DrawFightNotices()
        {
            // 조작 안내 중에는 안내 칸 하나에만 문구를 보인다.
            if (FightLessonNow != FightLesson.None)
            {
                return;
            }
            float y = 56 + FieldHeight - 35;
            bool summary = fightHits > 0;
            string message = fightNoticeUntil > fightClock ? fightNotice : "";
            // 규루의 말과 안내 두 줄. 첫 전투의 유도 중에도 실패 문구와 결과 줄은 잠깐 먼저 보인다.
            string[] story = null;
            if (!FightAnimating)
            {
                StoryTip? tip = FightTip();
                string key = string.IsNullOrEmpty(message) ? FightTutorialKey() : null;
                if (tip.HasValue && FightOverlay == FightPopup.None)
                {
                    key = TipKey(tip.Value);
                }
                if (key != null)
                {
                    story = FightStoryRows(StoryBook.Lines(key));
                }
                if (!string.IsNullOrEmpty(battle.BossHint) || string.IsNullOrEmpty(message))
                {
                    message = FightInstruction();
                }
            }
            if (story != null && story.Length > 0)
            {
                int lines = story.Length;
                // 강타 예고의 남은 턴 문구는 가리지 않고 안내를 한 줄 위에 둔다.
                bool hint = !string.IsNullOrEmpty(battle.BossHint);
                Rect strip = FightStoryRect(lines, summary || hint);
                float row = FightStoryRow(lines);
                FightBox(strip, FightInk, 6);
                for (int i = 0; i < lines; i++)
                {
                    Color color = lines > 1 && i == 0 ? FightGold : FightCream;
                    // 좁은 폭에 맞게 글자를 줄인다. 문구는 자르지 않는다.
                    // 두 줄 이상인 안내의 첫 줄은 규루의 말이다.
                    string text = lines > 1 && i == 0 ? VSpoken("speaker.gyuru", story[i]) : story[i];
                    FightText(new Rect(strip.x + 6, strip.y + 1 + i * row, strip.width - 12, row), text, 18,
                        color);
                }
                if (!hint)
                {
                    message = "";
                }
            }
            if (summary)
            {
                FightBox(new Rect(14, y, 151, 30), FightInk, 5);
                FightText(new Rect(19, y, 141, 29), $"{fightDamage} 피해 / {fightHits}타", 17, FightGold);
            }
            if (!string.IsNullOrEmpty(message))
            {
                float x = summary ? 174 : 50;
                float w = summary ? 411 : 500;
                FightBox(new Rect(x, y, w, 30), FightInk, 5);
                FightText(new Rect(x + 8, y, w - 16, 29), message, 18, FightCream);
            }
        }
    }
}
