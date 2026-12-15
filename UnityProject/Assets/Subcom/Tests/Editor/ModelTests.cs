using NUnit.Framework;

namespace Subcom.Tests
{
    public sealed class ModelTests
    {
        [Test]
        public void AmmoBounds() => CombatChecks.AmmoBounds();
        [Test]
        public void FireTripleRewardsOnce() => CombatChecks.FireTripleRewardsOnce();
        [Test]
        public void PuzzlePhaseWaitsForStart() => CombatChecks.PuzzlePhaseWaitsForStart();
        [Test]
        public void BasicWorksWithoutAmmo() => CombatChecks.BasicWorksWithoutAmmo();
        [Test]
        public void ChargedRoundsAddShots() => CombatChecks.ChargedRoundsAddShots();
        [Test]
        public void DeadCombatStops() => CombatChecks.DeadCombatStops();
        [Test]
        public void InvalidSwapRestores() => CombatChecks.InvalidSwapRestores();
        [Test]
        public void StableBoardsAndCascades() => CombatChecks.StableBoardsAndCascades();
        [Test]
        public void CrossMatchCountsOnce() => CombatChecks.CrossMatchCountsOnce();
        [Test]
        public void GravityPreservesOrder() => CombatChecks.GravityPreservesOrder();
        [Test]
        public void TurnOrderAndInputLock() => CombatChecks.TurnOrderAndInputLock();
        [Test]
        public void DefeatedEnemyCannotRetaliate() => CombatChecks.DefeatedEnemyCannotRetaliate();
        [Test]
        public void FiveMovesWaitForButton() => CombatChecks.FiveMovesWaitForButton();
        [Test]
        public void ElementRewardsAndFourBonus() => CombatChecks.ElementRewardsAndFourBonus();
        [Test]
        public void EquippedWeaponRouting() => CombatChecks.EquippedWeaponRouting();
        [Test]
        public void EarlyTerminationClearsDamageBonus() => CombatChecks.EarlyTerminationClearsDamageBonus();
        [Test]
        public void BuffExpiresOnLastShot() => CombatChecks.BuffExpiresOnLastShot();
        [Test]
        public void RoundWaitsForBothSides() => CombatChecks.RoundWaitsForBothSides();
    }
}
