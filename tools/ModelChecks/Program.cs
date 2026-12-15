using System;
using Subcom.Tests;

Action[] checks =
{
    CombatChecks.RoundWaitsForBothSides,
    CombatChecks.BuffExpiresOnLastShot,
    CombatChecks.EquippedWeaponRouting,
    CombatChecks.EarlyTerminationClearsDamageBonus,
    CombatChecks.FiveMovesWaitForButton,
    CombatChecks.ElementRewardsAndFourBonus,
    CombatChecks.AmmoBounds,
    CombatChecks.FireTripleRewardsOnce,
    CombatChecks.PuzzlePhaseWaitsForStart,
    CombatChecks.BasicWorksWithoutAmmo,
    CombatChecks.ChargedRoundsAddShots,
    CombatChecks.DeadCombatStops,
    CombatChecks.InvalidSwapRestores,
    CombatChecks.StableBoardsAndCascades,
    CombatChecks.CrossMatchCountsOnce,
    CombatChecks.GravityPreservesOrder,
    CombatChecks.TurnOrderAndInputLock,
    CombatChecks.DefeatedEnemyCannotRetaliate,
    RealtimeChecks.ElementTableAndWeaponData,
    RealtimeChecks.EmptyAmmoStopsAndMatchingResumes,
    RealtimeChecks.IndependentWeaponsAndNearestTarget,
    RealtimeChecks.RangeAndLastBulletOrder,
    RealtimeChecks.RewardsAreBoundedAndDeduplicated,
    RealtimeChecks.WavesWaitForScheduledSpawnsAndEndOnce,
    RealtimeChecks.DeathAndRestartRejectOldRewards,
    RealtimeChecks.PauseAndSameTickKill,
    RealtimeChecks.LinesAndVariableBoards,
    CampaignChecks.SquareWithSharedLine,
    CampaignChecks.PersistentGearAndSettlement,
    CampaignChecks.ShopLimitsAndAds,
    CampaignChecks.RestAndBonus,
    CampaignChecks.RunStagesAndWaves
};
foreach (var check in checks)
{
    check();
    Console.WriteLine("PASS " + check.Method.Name);
}
