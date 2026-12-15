using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    // 레퍼런스에 따른 외형 변경은 이 파일에서 처리합니다.
    // 보드 좌표는 Input 파일의 클릭 판정과 공유합니다.
    public sealed partial class PrototypeRunner
    {
        private GUIStyle labelStyle;
        private GUIStyle smallLabelStyle;
        private GUIStyle buttonStyle;
        private Texture2D circleTexture;
        private readonly Color[] tileColors =
        {
            new Color(1, .24f, .38f),
            new Color(.2f, .65f, 1),
            new Color(.25f, .85f, .48f),
            new Color(.62f, .38f, .19f),
            new Color(1, .83f, .15f)
        };
        private readonly string[] tileSymbols =
        {
            "F",
            "W",
            "A",
            "E",
            "T"
        };
        private const float CanvasWidth = 600f;
        private const float CanvasHeight = 1000f;
        private float TileSize => Mathf.Min(540f / puzzleBoard.Width, 450f / puzzleBoard.Rows);
        private float BoardWidth => puzzleBoard.Width * TileSize;
        private float BoardHeight => puzzleBoard.Rows * TileSize;
        private float BoardX => (CanvasWidth - BoardWidth) / 2;
        private const float BoardY = 460f;
        private void InitializeStyles()
        {
            if (labelStyle != null)
            {
                return;
            }

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            labelStyle.normal.textColor = Color.white;
            smallLabelStyle = new GUIStyle(labelStyle)
            {
                fontSize = 18
            };
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 21
            };
            circleTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                    circleTexture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(31.5f - distance)));
                }
            }

            circleTexture.Apply();
        }

        private void DrawRectangle(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawCircle(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, circleTexture);
            GUI.color = Color.white;
        }

        private void DrawLabel(Rect rect, string content, bool useSmallStyle = false)
        {
            GUI.Label(rect, content, useSmallStyle ? smallLabelStyle : labelStyle);
        }

        private Vector2 GetTilePosition(int tileIndex) => new Vector2(BoardX + (tileIndex % puzzleBoard.Width) * TileSize, BoardY + (tileIndex / puzzleBoard.Width) * TileSize);
        private void DrawTile(float x, float y, int colorIndex, float scale = 1, bool highlight = false)
        {
            if (colorIndex < 0)
            {
                return;
            }

            float padding = TileSize * 0.08f;
            float inset = (1 - scale) * TileSize * 0.4f;
            DrawRectangle(new Rect(x + 2, y + 2, TileSize - 4, TileSize - 4), highlight ? Color.white : new Color(.12f, .1f, .18f));
            DrawCircle(new Rect(x + padding + inset, y + padding + inset, TileSize - 2 * (padding + inset), TileSize - 2 * (padding + inset)), tileColors[colorIndex]);
            DrawCircle(new Rect(x + padding * 2 + inset, y + padding * 1.6f + inset, TileSize * .22f, TileSize * .12f), new Color(1, 1, 1, .32f));
            DrawLabel(new Rect(x, y + TileSize * .2f, TileSize, TileSize * .6f), tileSymbols[colorIndex]);
        }

        private void DrawActor(float x, float y, bool enemy)
        {
            float bounce = Mathf.Sin(Time.time * 3) * 3;
            float lunge = Time.time < shotEffectEndTime && !enemy ? 12 : 0;
            x += lunge;
            y += bounce;
            DrawCircle(new Rect(x - 50, y + 84, 100, 20), new Color(0, 0, 0, .25f));
            Color body = enemy ? new Color(.3f, .61f, .14f) : new Color(.18f, .4f, .72f);
            DrawRectangle(new Rect(x - 27, y + 56, 20, 35), new Color(.22f, .18f, .17f));
            DrawRectangle(new Rect(x + 7, y + 56, 20, 35), new Color(.22f, .18f, .17f));
            DrawRectangle(new Rect(x - 35, y + 7, 70, 55), body);
            DrawCircle(new Rect(x - 31, y - 47, 62, 64), enemy ? new Color(.51f, .8f, .2f) : new Color(.96f, .75f, .5f));
            if (enemy)
            {
                DrawRectangle(new Rect(x - 30, y - 45, 12, 16), Color.white);
                DrawRectangle(new Rect(x + 18, y - 45, 12, 16), Color.white);
            }
            else
            {
                DrawRectangle(new Rect(x - 33, y - 49, 66, 20), new Color(.3f, .37f, .45f));
                DrawRectangle(new Rect(x - 43, y + 17, 22, 42), new Color(.65f, .39f, .16f));
            }

            DrawRectangle(new Rect(x - 18, y - 21, 10, 7), Color.black);
            DrawRectangle(new Rect(x + 8, y - 21, 10, 7), Color.black);
            DrawRectangle(new Rect(enemy ? x - 60 : x + 39, y - 12, 10, 65), new Color(.82f, .87f, .91f));
            DrawRectangle(new Rect(enemy ? x - 68 : x + 30, y + 36, 28, 8), new Color(.95f, .72f, .2f));
        }

        private void OnGUI()
        {
            if (puzzleBoard == null)
            {
                return;
            }

            InitializeStyles();
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            bool previousEnabled = GUI.enabled;
            float scale = Mathf.Min(Screen.width / CanvasWidth, Screen.height / CanvasHeight);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - CanvasWidth * scale) / 2, (Screen.height - CanvasHeight * scale) / 2), Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.BeginGroup(new Rect(0, 0, CanvasWidth, CanvasHeight));
            DrawCombatArea();
            DrawPuzzleArea();
            HandleInput();
            DrawControls();
            DrawPauseMenu();
            GUI.EndGroup();
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
            GUI.enabled = previousEnabled;
        }

        private static int GetElementColor(Element element)
        {
            switch (element)
            {
                case Element.Fire: return 0;
                case Element.Water: return 1;
                case Element.Wind: return 2;
                case Element.Earth: return 3;
                default: return 4;
            }
        }

        private static float GetWorldX(float distance) => 115 + distance * 43;

        private void DrawCombatArea()
        {
            DrawRectangle(new Rect(0, 0, CanvasWidth, CanvasHeight), new Color(.075f, .09f, .15f));
            DrawRectangle(new Rect(0, 0, 600, 350), new Color(.4f, .57f, .3f));
            DrawCircle(new Rect(-110, 70, 430, 220), new Color(.28f, .46f, .25f));
            DrawCircle(new Rect(300, 40, 420, 240), new Color(.3f, .5f, .24f));
            DrawRectangle(new Rect(0, 225, 600, 125), new Color(.72f, .58f, .33f));
            DrawRectangle(new Rect(0, 0, 600, 62), new Color(.07f, .12f, .14f, .9f));
            DrawLabel(new Rect(10, 8, 580, 42), "Ver0.5 TRIAL / WAVE " + battleModel.WaveNumber + " / " + battleModel.WaveCount);
            DrawLabel(new Rect(20, 68, 230, 30), "FIRE PISTOL / " + battleModel.Shots + " SHOTS", true);
            DrawActor(115, 220, false);
            for (int index = 0; index < battleModel.Enemies.Count; index++)
            {
                EnemyState enemy = battleModel.Enemies[index];
                float x = GetWorldX(enemy.Distance);
                float y = 205 + index % 2 * 20;
                DrawActor(x, y, true);
                DrawRectangle(new Rect(x - 35, y + 96, 70, 8), new Color(.22f, .1f, .1f));
                DrawRectangle(new Rect(x - 35, y + 96, 70 * enemy.Hp / enemy.Definition.MaxHp, 8), new Color(.9f, .24f, .24f));
                DrawLabel(new Rect(x - 45, y + 106, 90, 25), enemy.Hp.ToString("0.#"), true);
            }

            if (Time.time < shotEffectEndTime)
            {
                int color = GetElementColor(shotElement);
                DrawRectangle(new Rect(170, 245, Mathf.Max(5, GetWorldX(shotTargetDistance) - 170), 5), tileColors[color]);
            }

            if (Time.time < hitEffectEndTime)
            {
                DrawRectangle(new Rect(0, 62, 600, 288), new Color(1, 0, 0, .15f));
            }

            DrawRectangle(new Rect(0, 350, 600, 103), new Color(.08f, .11f, .18f));
            DrawLabel(new Rect(10, 353, 275, 35), "HP " + battleModel.Hp.ToString("0.#") + " / " + battleModel.MaxHp);
            DrawLabel(new Rect(295, 353, 295, 35), "AMMO " + battleModel.Ammo.Count + " / " + battleModel.Ammo.Capacity);
            DrawRectangle(new Rect(20, 391, 250, 8), new Color(.2f, .12f, .12f));
            DrawRectangle(new Rect(20, 391, 250 * battleModel.Hp / battleModel.MaxHp, 8), new Color(.9f, .25f, .3f));
            DrawRectangle(new Rect(315, 391, 265 * battleModel.Ammo.Count / battleModel.Ammo.Capacity, 8), new Color(.95f, .75f, .2f));
            for (int color = 0; color < 5; color++)
            {
                DrawLabel(new Rect(color * 120, 405, 120, 25), tileSymbols[color] + " +" + battleModel.GetBuffPercent(ElementRules.FromTileColor(color)) + "%", true);
            }

            DrawLabel(new Rect(15, 432, 570, 24), GetBattleStatus(), true);
        }

        private void DrawPuzzleArea()
        {
            DrawRectangle(new Rect(BoardX - 6, BoardY - 6, BoardWidth + 12, BoardHeight + 12), new Color(.28f, .21f, .28f));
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
                DrawRectangle(new Rect(BoardX, BoardY, BoardWidth, BoardHeight), new Color(0, 0, 0, .28f));
            }
        }

        private void DrawControls()
        {
            GUI.enabled = !isResolvingBoard && battleModel.CanMatch;
            if (GUI.Button(new Rect(30, 932, 150, 44), "Hint", buttonStyle))
            {
                if (puzzleBoard.TryFindMove(out int sourceIndex, out int targetIndex))
                {
                    selectedTileIndex = sourceIndex;
                    statusMessage = "Swap highlighted tile " + (targetIndex == sourceIndex + 1 ? "RIGHT" : "DOWN");
                }
            }

            GUI.enabled = !battleModel.IsPaused;
            if (GUI.Button(new Rect(420, 932, 150, 44), "Restart", buttonStyle))
            {
                RestartGame();
            }

            GUI.enabled = !battleModel.IsFinished && !battleModel.IsPaused;
            if (GUI.Button(new Rect(190, 932, 220, 44), battleModel.Phase == BattlePhase.Ready ? "Start Battle" : "Pause", buttonStyle))
            {
                if (battleModel.Phase == BattlePhase.Ready)
                {
                    StartBattle();
                }
                else
                {
                    SetPaused(true);
                }
            }

            GUI.enabled = !battleModel.IsPaused;
            if (GUI.Button(new Rect(500, 68, 75, 32), speedMultiplier == 1 ? "1x" : "2x", buttonStyle))
            {
                speedMultiplier = speedMultiplier == 1 ? 2 : 1;
            }

            GUI.enabled = true;
            DrawLabel(new Rect(15, 978, 570, 22), statusMessage, true);
        }

        private void DrawPauseMenu()
        {
            if (!battleModel.IsPaused)
            {
                return;
            }

            DrawRectangle(new Rect(0, 0, 600, 1000), new Color(0, 0, 0, .72f));
            DrawRectangle(new Rect(85, 330, 430, 310), new Color(.12f, .15f, .22f));
            DrawLabel(new Rect(100, 350, 400, 55), confirmAbandon ? "End this trial battle?" : "PAUSED");
            if (GUI.Button(new Rect(150, 430, 300, 60), confirmAbandon ? "Confirm abandon" : "Resume", buttonStyle))
            {
                if (confirmAbandon)
                {
                    battleModel.Abandon();
                }
                else
                {
                    SetPaused(false);
                }
            }

            if (GUI.Button(new Rect(150, 520, 300, 60), confirmAbandon ? "Cancel" : "Abandon", buttonStyle))
            {
                confirmAbandon = !confirmAbandon;
            }
        }

        private string GetBattleStatus()
        {
            if (battleModel.IsPaused)
            {
                return "PAUSED";
            }

            if (battleModel.IsFinished || battleModel.Phase == BattlePhase.Ready)
            {
                return battleModel.Phase.ToString().ToUpperInvariant();
            }

            if (battleModel.Phase == BattlePhase.WaveDelay)
            {
                return "NEXT WAVE / puzzle available";
            }

            return isResolvingBoard ? "CHAIN " + cascadeCount + " / combat continues" : "REALTIME / unlimited swaps";
        }
    }
}
