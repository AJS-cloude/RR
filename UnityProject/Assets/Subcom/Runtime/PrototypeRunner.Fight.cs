using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private const float BattleFootY = 231;
        private static readonly Color BattleInk = new Color32(12, 29, 46, 255);
        private static readonly Color BattlePanel = new Color32(23, 53, 77, 255);
        private static readonly Color BattleBorder = new Color32(61, 96, 119, 255);
        private static readonly Color BattleGold = new Color32(255, 210, 139, 255);
        private static readonly Color BattleMint = new Color32(128, 229, 196, 255);
        private static readonly Color BattleWhite = new Color32(255, 246, 227, 255);
        private static readonly Color BattleDim = new Color32(154, 184, 202, 255);
        private readonly List<EnemyState> visibleEnemies = new List<EnemyState>(4);
        private System.Guid manualHintBattle;

        private void DrawFight()
        {
            DrawBattleHeader();
            bool interactive = battleModel.CanMatch;
            DrawField();
            DrawTraitBadges();
            int stage = ShowingFinalImpact ? lastStage : run?.Stage ?? 1;
            bool shortBattle = run != null && run.FirstVoyage && stage <= 2;
            if (shortBattle)
            {
                DrawVoyageMeters();
            }
            else
            {
                DrawSlots();
                DrawMeters(interactive);
            }
            DrawPuzzleArea();
            if (shortBattle)
            {
                DrawReloadSpark();
            }
            DrawBattleFooter(interactive);
            if (battleModel.IsPaused)
            {
                DrawPause();
            }
            else if (interactive)
            {
                HandleInput();
            }
        }

        private static void TintedArt(Texture2D texture, float x, float y, float size, Color tint)
        {
            TintedPicture(texture, x, y, size, size, tint);
        }

        private static bool BattleTap(float x, float y, float w, float h, bool enabled)
        {
            return enabled && GUI.Button(new Rect(x, y, w, h), GUIContent.none, GUIStyle.none);
        }

        private void DrawBattleHeader()
        {
            Box(0, 0, 600, 74, BattleInk, 0);
            int stage = ShowingFinalImpact ? lastStage : run?.Stage ?? 1;
            Text(10, 10, 95, 52, $"{stage}단계", 22, BattleGold, true);
            Box(109, 24, 2, 26, BattleBorder, 0);
            bool boss = run != null && (ShowingFinalImpact ? lastNode : run.Node) == NodeKind.Boss;
            string wave = boss ? "보스전" : $"웨이브  {battleModel.WaveNumber} / {battleModel.WaveCount}";
            Text(116, 10, 161, 52, wave, 21, BattleWhite, true);
            Element theme = run?.Element ?? Element.Fire;
            Rune(theme, 291, 16, 42);
            Text(334, 10, 82, 52, ElementName(theme) + " 속성", 19, ElementColors[(int)theme], true);

            bool speedLocked = battleModel.FirstBoss || battleModel.Phase == BattlePhase.Countdown;
            Slice(speedMultiplier == 1 ? uiArt.Navy : uiArt.Teal, 429, 12, 88, 50);
            Picture(speedLocked ? uiArt.Lock : battleArt.Speed, 436, 22, 31, 31);
            Text(468, 11, 44, 50, speedMultiplier == 1 ? "1×" : "2×", 22, BattleWhite, true);
            if (BattleTap(426, 5, 95, 64, battleModel.CanMatch && !speedLocked))
            {
                speedMultiplier = speedMultiplier == 1 ? 2 : 1;
            }

            Medallion(558, 37, 54, BattlePanel, BattleGold);
            TintedArt(battleArt.Pause, 541, 20, 34, BattleWhite);
            if (BattleTap(524, 3, 70, 68, !battleModel.IsPaused && !battleModel.IsFinished))
            {
                SetPaused(true);
            }
        }

        private void DrawField()
        {
            Element theme = run?.Element ?? Element.Fire;
            Texture2D field = GetPixel84Field(theme);
            if (field != null)
            {
                Picture(field, 0, 74, 600, 230, ScaleMode.StretchToFill);
            }
            else
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    Picture(battleArt.Scenery[3 * (int)theme + layer], 0, 74, 600, 230, ScaleMode.StretchToFill);
                }
                Box(0, 74, 600, 230, new Color32(8, 24, 48, 46), 0);
            }

            DrawFootShadow(102, BattleFootY, 1.52f);
            DrawMotionHero(102, BattleFootY, 1.52f);
            if (battleModel.Phase == BattlePhase.Countdown)
            {
                if (!battleModel.IsPaused)
                {
                    DrawCountdown();
                }
                return;
            }

            DrawEnemies();
            DrawFinishingImpacts();
            if (motionTime < hitEffectEndTime)
            {
                Box(0, 74, 600, 230, new Color(1, 0, 0, .18f), 0);
            }

            if (battleModel.Enemies.Count == 0 && !HasFinishingImpacts && !battleModel.IsFinished)
            {
                Slice(uiArt.Navy, 269, 147, 252, 52);
                Text(269, 147, 252, 52, "다음 적 접근 중", 21, BattleWhite, true);
            }

            // 표시는 접촉 거리에서도 두 캐릭터가 겹치지 않게 합니다. 판정은 모델 좌표를 유지합니다.
            for (int i = 0; i < battleModel.Weapons.Count; i++)
            {
                WeaponDefinition weapon = battleModel.Weapons[i];
                float x = EnemyFootX(weapon.Range);
                Box(x - 6, 295 - i * 2, 12, 3, ElementColors[(int)weapon.Element], 1);
            }
        }

        private void DrawCountdown()
        {
            // 전투 모델의 남은 시간만 읽어 일시정지와 소환 시점을 일치시킵니다.
            float remaining = battleModel.CountdownRemaining;
            int count = Mathf.CeilToInt(remaining);
            float pulse = 1 - Mathf.SmoothStep(0, 1, (count - remaining) * 3);
            float diameter = 184 + 14 * pulse;
            TintedArt(battleArt.Compass, 300 - diameter / 2, 178 - diameter / 2, diameter, BattleGold);
            Medallion(300, 178, 133, BattleInk, BattleGold);
            Text(240, 118, 120, 120, count.ToString(), 82 + Mathf.RoundToInt(12 * pulse), BattleWhite, true);
            Slice(uiArt.Navy, 212, 251, 176, 45);
            Text(212, 251, 176, 45, "전투 준비", 21, BattleGold, true);
        }

        private void DrawFootShadow(float x, float y, float scale)
        {
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, .68f);
            Picture(battleArt.Shadow, x - 33 * scale, y - 3 * scale, 66 * scale, 7 * scale);
            GUI.color = old;
        }

        private static float EnemyFootX(float distance)
        {
            return Mathf.Lerp(270, 511, Mathf.InverseLerp(1, 10, distance));
        }

        private int EnemySprite(EnemyState enemy)
        {
            if (run != null && run.Node == NodeKind.Boss)
            {
                return 3;
            }
            if (enemy.Definition.Id.StartsWith("강화", System.StringComparison.Ordinal))
            {
                return 2;
            }
            return enemy.Definition.Range > 1 ? 1 : 0;
        }

        private static float EnemyScale(int sprite)
        {
            if (sprite == 3)
            {
                return 1.65f;
            }
            return sprite == 2 ? 1.54f : 1.4f;
        }

        private void DrawEnemies()
        {
            visibleEnemies.Clear();
            foreach (EnemyState enemy in battleModel.Enemies)
            {
                int pos = visibleEnemies.Count;
                while (pos > 0 && visibleEnemies[pos - 1].Distance > enemy.Distance)
                {
                    pos--;
                }
                visibleEnemies.Insert(pos, enemy);
            }

            // 가까운 적부터 자리를 잡습니다. 같은 칸에 모인 적도 별개로 피격 효과를 받습니다.
            int count = visibleEnemies.Count;
            float gap = Mathf.Min(91, 261f / Mathf.Max(1, count - 1));
            float previousX = 0;
            for (int i = 0; i < count; i++)
            {
                EnemyState enemy = visibleEnemies[i];
                int sprite = EnemySprite(enemy);
                float x = Mathf.Clamp(EnemyFootX(enemy.Distance), previousX + gap, 520 - (count - i - 1) * gap);
                previousX = x;
                float scale = EnemyScale(sprite);
                DrawFootShadow(x, BattleFootY, scale);
                DrawMotionEnemy(enemy, sprite, x, BattleFootY, scale);
                DrawEnemyStatus(enemy, sprite, x, count == 1 ? 120 : gap - 4);
            }
        }

        private void DrawEnemyStatus(EnemyState enemy, int sprite, float x, float width)
        {
            float left = x - width / 2;
            Box(left, 241, width, 44, new Color32(6, 20, 36, 228), 8);
            Rune(enemy.Definition.Element, left + 3, 244, 29);
            Text(left + 31, 242, width - 34, 30, Mathf.CeilToInt(enemy.Hp).ToString(), 18,
                sprite >= 2 ? BattleGold : BattleWhite, true);
            Bar(left + 5, 274, width - 10, enemy.Hp / enemy.Definition.MaxHp, Coral, 6,
                sprite == 3 ? uiArt.BossHealth : uiArt.EnemyHealth);
            if (sprite >= 2)
            {
                Picture(sprite == 3 ? battleArt.Boss : battleArt.Elite, left - 21, 218, 40, 40);
            }
        }

        private void DrawSlots()
        {
            Box(0, 304, 600, 268, BattleInk, 0);
            for (int i = 0; i < 6; i++)
            {
                int x = 14 + i * 97;
                if (i >= battleModel.Weapons.Count)
                {
                    ArtSlot(x, 313, 87, 77);
                    TintedArt(battleArt.EmptySlot, x + 27, 335, 33, BattleBorder);
                    continue;
                }

                WeaponDefinition weapon = battleModel.Weapons[i];
                int code = run != null && i < run.Equipped ? run.Weapons[i].Code : (int)weapon.Kind;
                Color color = ElementColors[(int)weapon.Element];
                float ready = 1 - battleModel.Cooldown(i) / weapon.Interval;
                ArtSlot(x, 313, 87, 77, i == 0);
                Picture(equipmentArt.WeaponIcon(code), x + 9, 313, 64, 64);
                Rune(weapon.Element, x + 53, 349, 30);
                Bar(x + 10, 377, 67, ready, color, 5);
            }
        }

        private void Meter(float y, Texture2D icon, string label, string value, float fraction, Color color, float offset = 0)
        {
            TintedArt(icon, offset + 17, y + 1, 30, color);
            Text(offset + 48, y, 64, 31, label, 17, BattleWhite, true);
            Text(offset + 132, y, 135, 31, value, 18, BattleWhite, true);
            Bar(offset + 21, y + 35, 239, fraction, color, 10, icon == battleArt.Health ? uiArt.Health : uiArt.Magic);
        }

        private void DrawMeters(bool interactive)
        {
            Meter(399, battleArt.Health, "HP", $"{Mathf.CeilToInt(battleModel.Hp)} / {battleModel.MaxHp:0.#}",
                battleModel.Hp / battleModel.MaxHp, Coral);
            int ammo = battleModel.Ammo.Count;
            string value = ammo == 0 ? "충전 필요" : $"{ammo} / {battleModel.Ammo.Capacity}";
            Meter(452, battleArt.Ammo, "총알", value, (float)ammo / battleModel.Ammo.Capacity, BattleGold);

            for (int i = 0; i < 3; i++)
            {
                int x = 284 + i * 103;
                bool has = run != null && i < run.Potions.Count;
                ArtSlot(x, 400, 94, 75);
                if (!has)
                {
                    TintedArt(battleArt.EmptySlot, x + 32, 422, 30, BattleBorder);
                    continue;
                }
                int type = RunProgress.PotionType(run.Potions[i]);
                string potion = RunProgress.PotionNames[type];
                Picture(battleArt.Potions[type], x + 23, 402, 48, 48);
                Text(x, 448, 94, 24, potion, 15, BattleWhite, true);
                if (BattleTap(x, 400, 94, 75, interactive))
                {
                    statusMessage = run.Drink(i) ? potion + " 포션 사용" : "지금은 사용할 수 없습니다";
                    break;
                }
            }
            Picture(battleArt.Shield, 302, 481, 24, 24);
            Text(328, 478, 88, 30, $"방어 {battleModel.Defense:P0}", 15, BattleDim);
            Text(447, 478, 123, 30, $"공격 {battleModel.Shots}회", 15, BattleDim);

            TintedPicture(uiArt.Track, 16, 505, 568, 13, BattleDim, ScaleMode.StretchToFill);
            if (battleModel.StrikeWarning)
            {
                DrawStrikeWarning();
                return;
            }
            if (motionTime - lastStrikeTime < 1.5f)
            {
                Center(513, lastStrikeMessage, 25, BattleGold);
                return;
            }
            for (int i = 0; i < 5; i++)
            {
                Rune((Element)i, i * 116 + 15, 519, 39);
                Text(i * 116 + 54, 515, 69, 48, $"+{battleModel.DamageBonus((Element)i):0.#}%", 18, ElementColors[i], true);
            }
        }

        private void DrawTraitBadges()
        {
            bool pierce = battleModel.PierceReady || motionTime - lastPierceTime < 1.2f;
            bool guard = battleModel.GuardReady || motionTime - lastGuardTime < 1.2f;
            if (pierce)
            {
                Box(6, 245, 97, 38, BattleInk);
                for (int i = 0; i < 2; i++)
                {
                    float y = 258 + i * 12;
                    Line(new Vector2(13, y), new Vector2(34, y), 2, BattleGold);
                    Line(new Vector2(28, y - 4), new Vector2(34, y), 2, BattleGold);
                    Line(new Vector2(28, y + 4), new Vector2(34, y), 2, BattleGold);
                }
                Text(36, 245, 67, 38, battleModel.PierceReady ? "관통 준비" : "관통!", 18, BattleGold, true);
            }
            if (guard)
            {
                int x = pierce ? 105 : 6;
                Box(x, 245, 97, 38, BattleInk);
                TintedArt(battleArt.Shield, x + 4, 251, 26, BattleMint);
                Text(x + 30, 245, 67, 38, battleModel.GuardReady ? "방어 준비" : "막음!", 18, BattleMint, true);
            }
        }

        private void DrawStrikeWarning()
        {
            Box(14, 515, 572, 50, new Color32(99, 35, 44, 255));
            Text(21, 515, 160, 50, $"강타 {battleModel.StrikeSeconds:0.0}초", 23, BattleGold, true);
            if (battleModel.StrikeFallback)
            {
                Text(185, 515, 390, 50, $"3매치 {battleModel.StrikeProgress}/2   ·   강타 취소", 22, BattleWhite, true);
                return;
            }
            DrawRunePattern(220, 540, true, 17);
            Text(256, 515, 151, 50, "직선 4개 취소", 20, BattleWhite, true);
            DrawRunePattern(443, 540, false, 17);
            Text(463, 515, 116, 50, "2×2 방어", 20, BattleWhite, true);
        }

        private void DrawBattleFooter(bool interactive)
        {
            bool available = interactive && !isResolvingBoard;
            Slice(available ? uiArt.Navy : uiArt.Disabled, 468, 1148, 115, 45);
            Picture(battleArt.Hint, 481, 1154, 33, 33);
            Text(516, 1149, 57, 43, "힌트", 17, available ? BattleGold : BattleDim, true);
            if (BattleTap(461, 1144, 127, 54, available) && puzzleBoard.TryFindMove(out int from, out int to))
            {
                if (manualHintBattle != battleModel.BattleId)
                {
                    manualHintBattle = battleModel.BattleId;
                    ObserveVoyage("hint_manual");
                }
                selectedTileIndex = from;
                statusMessage = $"{from / puzzleBoard.Width + 1}행 {from % puzzleBoard.Width + 1}열  →  {to / puzzleBoard.Width + 1}행 {to % puzzleBoard.Width + 1}열";
            }
            string message = battleModel.Phase == BattlePhase.Countdown ? "카운트가 끝나면 적이 나타납니다" : statusMessage;
            Text(8, 1143, 446, 55, message, 18, BattleDim);
        }

        private void DrawPause()
        {
            Box(0, 0, 600, 1200, new Color(.025f, .05f, .09f, .8f), 0);
            Slice(uiArt.Modal, 26, 251, 548, 666);
            TintedArt(battleArt.Compass, 232, 265, 136, BattleGold);
            Medallion(300, 333, 80, BattlePanel, BattleGold);
            TintedArt(battleArt.Pause, 277, 310, 46, BattleGold);
            Center(395, confirmAbandon ? "전투를 포기할까요?" : "일시정지", 33, BattleWhite);
            if (confirmAbandon)
            {
                ExitWarning();
            }
            else
            {
                Center(475, "퍼즐과 전투가 모두 멈췄습니다", 22, BattleDim);
            }
            Picture(battleArt.Divider, 87, 563, 426, 29);
            if (Button(62, 631, 476, 91, confirmAbandon ? "취소" : "계속하기", BattleGold))
            {
                if (confirmAbandon)
                {
                    confirmAbandon = false;
                }
                else
                {
                    SetPaused(false);
                }
                return;
            }
            TintedArt(battleArt.Resume, 94, 657, 34, BattleInk);
            bool exit = Button(62, 754, 476, 88, confirmAbandon ? "메인으로 나가기" : "포기");
            TintedArt(uiArt.HomeIcon, 94, 781, 34, BattleWhite);
            if (exit)
            {
                if (confirmAbandon)
                {
                    battleModel.Abandon();
                }
                else
                {
                    confirmAbandon = true;
                }
            }
        }

        private Vector2 GetTilePosition(int index) => new Vector2(
            BoardX + index % puzzleBoard.Width * TileSize, BoardY + index / puzzleBoard.Width * TileSize);

        private void DrawTile(float x, float y, int color, float scale = 1, bool highlight = false)
        {
            if (color < 0)
            {
                return;
            }
            Picture(highlight ? uiArt.Focus : uiArt.Socket, x + 2, y + 2, TileSize - 4, TileSize - 4);
            if (highlight)
            {
                Picture(uiArt.Frame, x, y, TileSize, TileSize);
            }
            float size = TileSize * .87f * scale;
            float pad = (TileSize - size) / 2;
            Rune(ElementRules.FromTileColor(color), x + pad, y + pad, size);
        }

        private void DrawPuzzleArea()
        {
            Slice(uiArt.Board, BoardX - 6, BoardY - 6, BoardWidth + 12, BoardHeight + 12);
            if (animationPhase == BoardAnimationPhase.Fall && tileFalls != null)
            {
                GUI.BeginGroup(new Rect(BoardX, BoardY, BoardWidth, BoardHeight));
                foreach (TileFall fall in tileFalls)
                {
                    DrawTile(fall.X * TileSize, Mathf.Lerp(fall.FromY, fall.ToY, Mathf.SmoothStep(0, 1, animationProgress)) * TileSize, fall.Color);
                }

                GUI.EndGroup();
            }
            else
            {
                for (int y = 0; y < puzzleBoard.Rows; y++)
                {
                    for (int x = 0; x < puzzleBoard.Width; x++)
                    {
                        int tileIndex = y * puzzleBoard.Width + x;
                        Vector2 position = GetTilePosition(tileIndex);
                        if ((animationPhase == BoardAnimationPhase.Swap || animationPhase == BoardAnimationPhase.Return) && (tileIndex == swapFromIndex || tileIndex == swapToIndex))
                        {
                            float swapProgress = animationPhase == BoardAnimationPhase.Swap ? animationProgress : 1 - animationProgress;
                            position = Vector2.Lerp(position, GetTilePosition(tileIndex == swapFromIndex ? swapToIndex : swapFromIndex), Mathf.SmoothStep(0, 1, swapProgress));
                        }

                        float shrink = animationPhase == BoardAnimationPhase.Clear && matchedTileIndices.Contains(tileIndex) ? 1 - animationProgress * .8f : 1;
                        DrawTile(position.x, position.y, puzzleBoard[x, y], shrink, selectedTileIndex == tileIndex);
                    }
                }
            }

            if (!battleModel.CanMatch)
            {
                Box(BoardX, BoardY, BoardWidth, BoardHeight, new Color(0, 0, 0, .28f));
            }
            else if (!isResolvingBoard && hintFromIndex >= 0 && hintToIndex >= 0 && battleModel.AcceptedMatches == 0)
            {
                Vector2 from = GetTilePosition(hintFromIndex);
                Vector2 to = GetTilePosition(hintToIndex);
                TintedArt(uiArt.Frame, from.x, from.y, TileSize, BattleGold);
                TintedArt(uiArt.Frame, to.x, to.y, TileSize, BattleGold);
                Vector2 center = new Vector2(TileSize / 2, TileSize / 2);
                Vector2 cursor = Vector2.Lerp(from, to, motionTime % 1) + center;
                TintedArt(uiArt.Spark, cursor.x - 17, cursor.y - 17, 34, BattleWhite);
            }
        }
    }
}
