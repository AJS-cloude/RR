using NUnit.Framework;

namespace Subcom.Tests
{
    public sealed class ModelTests
    {
        private static int[,] Pattern()
        {
            var cells = new int[6, 6];
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++) cells[x, y] = (x + y) % 5;
            return cells;
        }

        [Test]
        public void InvalidAndDiagonalOnlyGroupsDoNotChangeBoardOrEmit()
        {
            int[,] cells = Pattern();
            var board = new PuzzleBoard(cells, 10);
            int events = 0;
            board.Cleared += _ => events++;
            Assert.IsFalse(board.TryClear(-1, 0));
            Assert.IsFalse(board.TryClear(6, 0));
            Assert.IsFalse(board.TryClear(2, 2));
            Assert.AreEqual(0, events);
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++) Assert.AreEqual(cells[x, y], board[x, y]);
        }

        [Test]
        public void ClearEmitsOnceWithCorrectColorAndCompactsColumn()
        {
            int[,] cells = Pattern();
            cells[0, 3] = cells[0, 4] = cells[0, 5] = 4;
            var board = new PuzzleBoard(cells, 42);
            int events = 0;
            TileClear received = default;
            board.Cleared += clear => { events++; received = clear; };
            Assert.IsTrue(board.TryClear(0, 5));
            Assert.AreEqual(1, events);
            Assert.AreEqual(4, received.Color);
            Assert.AreEqual(4, received.Count); // Includes adjacent (1,3), also color 4.
            Assert.AreEqual(cells[0, 0], board[0, 3]);
            Assert.AreEqual(cells[0, 1], board[0, 4]);
            Assert.AreEqual(cells[0, 2], board[0, 5]);
            Assert.IsTrue(board.HasMove());
            for (int y = 0; y < 6; y++)
                for (int x = 0; x < 6; x++) Assert.That(board[x, y], Is.InRange(0, 4));
        }

        [Test]
        public void GeneratedBoardsAlwaysHavePlayableGroup()
        {
            for (int seed = 0; seed < 100; seed++) Assert.IsTrue(new PuzzleBoard(seed).HasMove());
        }

        [Test]
        public void DefeatEventOccursOnceAndCanRewardPuzzle()
        {
            var combat = new CombatModel(3);
            int credits = 0;
            combat.EnemyDefeated += () => credits++;
            combat.Tick(0.01f, 0, 0);
            Assert.AreEqual(1, combat.Enemies.Count);
            combat.ApplyClear(new TileClear(0, 3));
            combat.ApplyClear(new TileClear(0, 3));
            Assert.AreEqual(1, credits);
            Assert.AreEqual(1, combat.Kills);
            Assert.AreEqual(0, combat.Enemies.Count);
        }

        [Test]
        public void ColorEffectsAreBoundedAndMovementStaysInsideArena()
        {
            var combat = new CombatModel(5);
            combat.ApplyClear(new TileClear(1, 36));
            combat.ApplyClear(new TileClear(2, 36));
            combat.ApplyClear(new TileClear(3, 36));
            combat.ApplyClear(new TileClear(4, 36));
            Assert.AreEqual(20, combat.Shield);
            Assert.AreEqual(20, combat.Hp);
            Assert.AreEqual(20, combat.NextAttackBonus);
            Assert.AreEqual(10f, combat.SlowSeconds);
            for (int i = 0; i < 100; i++) combat.Tick(0.1f, 1, -1);
            Assert.That(combat.PlayerX, Is.InRange(0.04f, 0.96f));
            Assert.That(combat.PlayerY, Is.InRange(0.04f, 0.96f));
        }
    }
}
