using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private void DrawFight()
        {
            if (battleModel.IsPaused)
            {
                DrawPause();
                return;
            }

            int stage = run?.Stage ?? 1;
            Text(0, 9, 327, 63, $"{stage}단계   ·   웨이브  {battleModel.WaveNumber}/{battleModel.WaveCount}", 25, null, true);
            if (Button(330, 8, 103, 65, speedMultiplier == 1 ? "1×" : "2×"))
            {
                speedMultiplier = speedMultiplier == 1 ? 2 : 1;
            }
            if (Button(443, 8, 149, 65, "일시정지", null, !battleModel.IsFinished, 23))
            {
                SetPaused(true);
                return;
            }

            DrawField();
            DrawMeters();
            DrawSlots();
            DrawPuzzleArea();
            HandleInput();
            if (Button(459, 1142, 123, 56, "힌트", null, !isResolvingBoard && battleModel.CanMatch, 22) &&
                puzzleBoard.TryFindMove(out int from, out int to))
            {
                selectedTileIndex = from;
                statusMessage = $"{from / puzzleBoard.Width + 1}행 {from % puzzleBoard.Width + 1}열  →  {to / puzzleBoard.Width + 1}행 {to % puzzleBoard.Width + 1}열";
            }
            Text(8, 1142, 444, 52, statusMessage, 20, Faint);
        }

        private void DrawField()
        {
            int theme = (int)(run?.Element ?? Element.Fire);
            if (art != null)
            {
                for (int layer = 0; layer < 3; layer++)
                {
                    Picture(art.Scenery[3 * theme + layer], 0, 78, 600, 203, ScaleMode.StretchToFill);
                }
                Picture(art.Heroes[(int)(Time.time * 9) % art.Heroes.Length], 7, 98, 112, 112);
            }
            if (Time.time < hitEffectEndTime)
            {
                Box(0, 78, 600, 203, new Color(1, 0, 0, .23f), 0);
            }

            for (int i = 0; i < battleModel.Weapons.Count; i++)
            {
                WeaponDefinition weapon = battleModel.Weapons[i];
                for (int dash = 0; dash < 4; dash++)
                {
                    Box(66 + weapon.Range * 46, 151 + dash * 14, 3, 8, ElementColors[(int)weapon.Element], 0);
                }
            }

            DrawEnemies();
            if (Time.time < shotEffectEndTime)
            {
                Line(new Vector2(87, 155), new Vector2(66 + shotTargetDistance * 46, 164), 5, ElementColors[(int)shotElement]);
            }
            if (battleModel.Enemies.Count == 0)
            {
                Box(166, 119, 310, 61, Panel);
                Text(166, 119, 310, 61, "다음 적 접근 중", 24);
            }
        }

        // 사거리는 모델 좌표로 유지하고 같은 위치에 몰린 적은 선두 체력과 수로 표시합니다.
        private readonly System.Collections.Generic.List<EnemyState> visibleEnemies = new System.Collections.Generic.List<EnemyState>(4);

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
            for (int i = 0; i < visibleEnemies.Count; i++)
            {
                EnemyState enemy = visibleEnemies[i];
                int members = 1;
                while (i + 1 < visibleEnemies.Count && visibleEnemies[i + 1].Distance - enemy.Distance < 2.25f)
                {
                    members++;
                    i++;
                }
                EnemyDefinition def = enemy.Definition;
                bool boss = run != null && run.Node == NodeKind.Boss;
                bool elite = def.Id.StartsWith("강화");
                float x = Mathf.Clamp(66 + enemy.Distance * 46, 111, 528);
                float baseY = 210;
                float size = boss ? 124 : 88;
                if (elite)
                {
                    size = 108;
                }
                int sprite = def.Range > 1 ? 1 : 0;
                if (boss || elite)
                {
                    sprite = boss ? 3 : 2;
                }
                if (members > 1)
                {
                    Picture(art?.Enemies[sprite], x + 18 - size / 2, baseY - size - 9, size, size);
                    Box(x + 20, 85, 49, 38, Ink);
                    Text(x + 20, 85, 49, 38, $"×{members}", 21, Gold, true);
                }
                Picture(art?.Enemies[sprite], x - size / 2, baseY - size, size, size);
                Bar(x - 38, baseY - 4, 76, enemy.Hp / def.MaxHp, Coral, 9);
                Box(x - 49, baseY + 8, 98, 38, Ink, 7);
                Rune(def.Element, x - 47, baseY + 11, 32);
                Text(x - 17, baseY + 9, 64, 35, Mathf.CeilToInt(enemy.Hp).ToString(), 19, elite ? Gold : Color.white);
                if (elite)
                {
                    Icon(9, x - 19, 80, 38);
                }
            }
        }

        private void DrawMeters()
        {
            Box(0, 281, 600, 283, Panel, 0);
            Text(5, 282, 290, 49, $"체력  {Mathf.CeilToInt(battleModel.Hp)} / {battleModel.MaxHp:0.#}", 25, null, true);
            Text(303, 282, 290, 49, $"총알  {battleModel.Ammo.Count} / {battleModel.Ammo.Capacity}", 25, Gold, true);
            Bar(19, 331, 265, battleModel.Hp / battleModel.MaxHp, Coral);
            Bar(315, 331, 265, (float)battleModel.Ammo.Count / battleModel.Ammo.Capacity, Gold);
            for (int i = 0; i < 3; i++)
            {
                bool has = run != null && i < run.Potions.Count;
                int x = 17 + 137 * i;
                int type = has ? run.Potions[i] % 7 : 0;
                string potion = has ? RunProgress.PotionNames[type] : "포션";
                bool clicked = Button(x, 356, 129, 67, has ? "" : "빈 칸", null, has, 20);
                if (has)
                {
                    Picture(art?.Potions[type], x + 4, 366, 45, 45);
                    Text(x + 48, 356, 77, 61, potion, 20, null, true);
                }
                if (clicked)
                {
                    statusMessage = run.Drink(i) ? potion + " 포션 사용" : "지금은 사용할 수 없습니다";
                }
            }
            Text(426, 353, 169, 36, $"방어 {battleModel.Defense:P0}", 20, Faint);
            Text(426, 389, 169, 35, $"공격 {battleModel.Shots}회", 20, Faint);
        }

        private void DrawSlots()
        {
            for (int i = 0; i < 6; i++)
            {
                int x = 13 + i * 97;
                Box(x, 431, 89, 71, Ink, 9);
                if (i >= battleModel.Weapons.Count)
                {
                    Text(x, 431, 89, 71, "–", 23, Slate);
                    continue;
                }
                WeaponDefinition weapon = battleModel.Weapons[i];
                Color color = ElementColors[(int)weapon.Element];
                string name = Gear.Names[(int)weapon.Kind];
                // 전투 모델의 Kind는 티어를 구분하지 않으므로 출전 순서의 장비 코드를 씁니다.
                Texture2D icon = run != null && i < run.Equipped ? equipmentArt?.WeaponIcon(run.Weapons[i].Code) : null;
                float ready = 1 - battleModel.Cooldown(i) / weapon.Interval;
                if (icon != null)
                {
                    Picture(icon, x + 23, 430, 43, 43);
                    Text(x, 469, 89, 22, name, 16, color, true);
                    Bar(x + 5, 492, 79, ready, color, 6);
                }
                else
                {
                    Text(x, 432, 89, 46, name, name.Length > 4 ? 16 : 20, color, true);
                    Bar(x + 5, 482, 79, ready, color, 7);
                }
            }
            for (int i = 0; i < 5; i++)
            {
                Rune((Element)i, i * 119 + 9, 515, 39);
                Text(i * 119 + 48, 505, 74, 56, $"+{battleModel.DamageBonus((Element)i):0.#}%", 20, ElementColors[i]);
            }
        }

        private void DrawPause()
        {
            Picture(art?.Map, 0, 0, 600, 1200, ScaleMode.ScaleAndCrop);
            Box(0, 0, 600, 1200, new Color(.025f, .05f, .09f, .78f), 0);
            Box(19, 267, 562, 650, Panel, 26);
            Picture(art?.Divider, 80, 393, 440, 32);
            Center(324, confirmAbandon ? "전투를 포기할까요?" : "일시정지", 40, Gold);
            if (confirmAbandon)
            {
                ExitWarning();
            }
            else
            {
                Center(446, "퍼즐과 전투가 모두 멈췄습니다", 25, Faint);
            }
            if (Button(60, 620, 480, 95, confirmAbandon ? "취소" : "계속하기", Aqua))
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
            if (Button(60, 749, 480, 95, confirmAbandon ? "메인으로 나가기" : "포기"))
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
            Box(x + 2, y + 2, TileSize - 4, TileSize - 4, highlight ? Gold : Panel, 9);
            float size = TileSize * .93f * scale;
            float pad = (TileSize - size) / 2;
            Picture(art?.Tiles[color], x + pad, y + pad, size, size);
        }

        private void DrawPuzzleArea()
        {
            Box(BoardX - 5, BoardY - 5, BoardWidth + 10, BoardHeight + 10, Slate);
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
        }
    }
}
