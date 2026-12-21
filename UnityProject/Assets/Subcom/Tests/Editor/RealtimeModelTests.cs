using NUnit.Framework;

namespace Subcom.Tests
{
    public sealed class RealtimeModelTests
    {
        [Test]
        public void SquareWithSharedLine() => CampaignChecks.SquareWithSharedLine();
        [Test]
        public void PersistentGearAndSettlement() => CampaignChecks.PersistentGearAndSettlement();
        [Test]
        public void FirstVoyageAndSupply() => CampaignChecks.FirstVoyageAndSupply();
        [Test]
        public void GrantSpendingAndSettlement() => CampaignChecks.GrantSpendingAndSettlement();
        [Test]
        public void PermanentStarts() => CampaignChecks.PermanentStarts();
        [Test]
        public void BossCheckpoint() => CampaignChecks.BossCheckpoint();
        [Test]
        public void ShopLimitsAndAds() => CampaignChecks.ShopLimitsAndAds();
        [Test]
        public void RestAndBonus() => CampaignChecks.RestAndBonus();
        [Test]
        public void RunStagesAndWaves() => CampaignChecks.RunStagesAndWaves();
        [Test]
        public void ElementTableAndWeaponData() => RealtimeChecks.ElementTableAndWeaponData();
        [Test]
        public void EmptyAmmoStopsAndMatchingResumes() => RealtimeChecks.EmptyAmmoStopsAndMatchingResumes();
        [Test]
        public void IndependentWeaponsAndNearestTarget() => RealtimeChecks.IndependentWeaponsAndNearestTarget();
        [Test]
        public void RangeAndLastBulletOrder() => RealtimeChecks.RangeAndLastBulletOrder();
        [Test]
        public void RewardsAreBoundedAndDeduplicated() => RealtimeChecks.RewardsAreBoundedAndDeduplicated();
        [Test]
        public void WavesWaitForScheduledSpawnsAndEndOnce() => RealtimeChecks.WavesWaitForScheduledSpawnsAndEndOnce();
        [Test]
        public void DeathAndRestartRejectOldRewards() => RealtimeChecks.DeathAndRestartRejectOldRewards();
        [Test]
        public void PauseAndSameTickKill() => RealtimeChecks.PauseAndSameTickKill();
        [Test]
        public void LinesAndVariableBoards() => RealtimeChecks.LinesAndVariableBoards();
        [Test]
        public void LongLinesAndOverlappingSquares() => RealtimeChecks.LongLinesAndOverlappingSquares();
        [Test]
        public void CountdownSpawnsAndAdvances() => RealtimeChecks.CountdownSpawnsAndAdvances();
        [Test]
        public void CountdownPauseAndAbandon() => RealtimeChecks.CountdownPauseAndAbandon();
        [Test]
        public void ComparisonBoardAndOpeningClock() => RealtimeChecks.ComparisonBoardAndOpeningClock();
        [Test]
        public void PierceAndGuardAreSingleUse() => RealtimeChecks.PierceAndGuardAreSingleUse();
        [Test]
        public void BossWarningAndFallback() => RealtimeChecks.BossWarningAndFallback();
    }
}
