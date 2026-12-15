using UnityEngine;

namespace Subcom
{
    // Disposable single-pointer UI. Replace with Canvas + Input System in P4.
    public sealed class PrototypeRunner : MonoBehaviour
    {
        private PuzzleBoard board;
        private CombatModel combat;
        private int shuffleCredits;
        private Vector2 movement;
        private string lastEvent;
        private readonly Color[] colors = {
            new Color(0.95f, 0.35f, 0.35f), new Color(0.35f, 0.65f, 1f),
            new Color(0.35f, 0.85f, 0.45f), new Color(1f, 0.85f, 0.3f),
            new Color(0.8f, 0.45f, 0.95f)
        };

        private void OnEnable() { Restart(); }
        private void OnDisable() { Unsubscribe(); movement = Vector2.zero; }
        private void OnApplicationPause(bool paused) { if (paused) movement = Vector2.zero; }
        private void OnApplicationFocus(bool focused) { if (!focused) movement = Vector2.zero; }
        private void Update() { combat?.Tick(Time.deltaTime, movement.x, movement.y); }

        private void Unsubscribe()
        {
            if (board != null) board.Cleared -= OnTilesCleared;
            if (combat != null) combat.EnemyDefeated -= OnEnemyDefeated;
        }

        private void Restart()
        {
            Unsubscribe();
            board = new PuzzleBoard(System.Environment.TickCount);
            combat = new CombatModel(unchecked(System.Environment.TickCount + 1));
            board.Cleared += OnTilesCleared;
            combat.EnemyDefeated += OnEnemyDefeated;
            shuffleCredits = 1;
            movement = Vector2.zero;
            lastEvent = "Tap a group of 3+ matching tiles.";
        }

        private void OnTilesCleared(TileClear clear)
        {
            lastEvent = "Puzzle -> Combat: color " + (clear.Color + 1) + " x " + clear.Count;
            combat.ApplyClear(clear);
        }

        private void OnEnemyDefeated()
        {
            shuffleCredits++;
            lastEvent = "Combat -> Puzzle: +1 shuffle credit";
        }

        private void OnGUI()
        {
            if (combat == null || board == null) return;
            Matrix4x4 previous = GUI.matrix;
            Color previousColor = GUI.color;
            bool previousEnabled = GUI.enabled;
            float scale = Mathf.Min(Screen.width / 600f, Screen.height / 1000f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 600 * scale) / 2,
                (Screen.height - 1000 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.Label(new Rect(20, 8, 570, 28), "SUBCOM / Prototype - temporary rules");
            GUI.Label(new Rect(20, 36, 570, 28), "HP " + combat.Hp + " / 20   Shield " + combat.Shield +
                "   Kills " + combat.Kills + "   Bonus " + combat.NextAttackBonus);
            var arena = new Rect(20, 70, 560, 280);
            GUI.Box(arena, "View 1 - Auto attack / hold arrows to move");
            DrawActor(arena, combat.PlayerX, combat.PlayerY, Color.white, "P");
            foreach (CombatModel.Enemy enemy in combat.Enemies)
                DrawActor(arena, enemy.X, enemy.Y, colors[0], enemy.Hp.ToString());

            GUI.enabled = combat.IsAlive;
            Vector2 next = Vector2.zero;
            if (GUI.RepeatButton(new Rect(20, 365, 125, 55), "LEFT")) next.x--;
            if (GUI.RepeatButton(new Rect(165, 365, 125, 55), "RIGHT")) next.x++;
            if (GUI.RepeatButton(new Rect(310, 365, 125, 55), "UP")) next.y--;
            if (GUI.RepeatButton(new Rect(455, 365, 125, 55), "DOWN")) next.y++;
            if (Event.current.type == EventType.Repaint) movement = next;
            GUI.Label(new Rect(20, 430, 560, 28), "View 2 - 5 colors / tap connected groups of 3+");
            for (int y = 0; y < PuzzleBoard.Size; y++)
                for (int x = 0; x < PuzzleBoard.Size; x++)
                {
                    int color = board[x, y];
                    GUI.color = colors[color];
                    if (GUI.Button(new Rect(90 + x * 70, 465 + y * 65, 64, 59), (color + 1).ToString()))
                        board.TryClear(x, y);
                }
            GUI.color = Color.white;
            GUI.enabled = combat.IsAlive && shuffleCredits > 0;
            if (GUI.Button(new Rect(20, 870, 270, 45), "Shuffle (" + shuffleCredits + ")"))
            {
                shuffleCredits--;
                board.Shuffle();
            }
            GUI.enabled = true;
            if (GUI.Button(new Rect(310, 870, 270, 45), "Restart")) Restart();
            GUI.Label(new Rect(20, 920, 560, 28), combat.IsAlive ? lastEvent : "GAME OVER - press Restart");
            GUI.Label(new Rect(20, 951, 570, 28), "1 Damage / 2 Shield / 3 Heal / 4 Boost / 5 Slow");
            GUI.matrix = previous;
            GUI.color = previousColor;
            GUI.enabled = previousEnabled;
        }

        private static void DrawActor(Rect arena, float x, float y, Color color, string label)
        {
            GUI.color = color;
            GUI.Box(new Rect(arena.x + x * (arena.width - 28), arena.y + 28 + y * (arena.height - 56), 28, 28), label);
            GUI.color = Color.white;
        }
    }
}
