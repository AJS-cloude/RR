using System;
using Subcom.Tests;

if (args.Length == 1 && args[0] == "--voyage-sample")
{
    VoyageSample.Run();
    return;
}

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
    RealtimeChecks.LongLinesAndOverlappingSquares,
    RealtimeChecks.CountdownSpawnsAndAdvances,
    RealtimeChecks.CountdownPauseAndAbandon,
    RealtimeChecks.ComparisonBoardAndOpeningClock,
    RealtimeChecks.PierceAndGuardAreSingleUse,
    RealtimeChecks.BossWarningAndFallback,
    CampaignChecks.SquareWithSharedLine,
    CampaignChecks.PersistentGearAndSettlement,
    CampaignChecks.FirstVoyageAndSupply,
    CampaignChecks.GrantSpendingAndSettlement,
    CampaignChecks.PermanentStarts,
    CampaignChecks.BossCheckpoint,
    CampaignChecks.ShopLimitsAndAds,
    CampaignChecks.RestAndBonus,
    CampaignChecks.RunStagesAndWaves
};
foreach (var check in checks)
{
    check();
    Console.WriteLine("PASS " + check.Method.Name);
}
