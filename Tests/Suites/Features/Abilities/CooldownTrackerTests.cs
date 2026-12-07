using GdUnit4;
using Ouranos.Foundry.Features.Abilities.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Abilities;

[TestSuite]
public class CooldownTrackerTests
{
    [TestCase]
    public void Constructor_StartsFullAndReady()
    {
        // Act
        var tracker = new CooldownTracker(duration: 4, maxCharges: 3);

        // Assert
        tracker.Charges.ShouldBe(3);
        tracker.IsReady.ShouldBeTrue();
        tracker.IsRecharging.ShouldBeFalse();
        tracker.Remaining.ShouldBe(0d);
        tracker.RechargeDuration.ShouldBe(0d);
        tracker.Progress.ShouldBe(1d);
    }

    [TestCase]
    public void Constructor_WhenValuesAreOutOfRange_ClampsThem()
    {
        // Act
        var tracker = new CooldownTracker(duration: -2, maxCharges: 0);

        // Assert
        tracker.Duration.ShouldBe(0d);
        tracker.MaxCharges.ShouldBe(1);
        tracker.Charges.ShouldBe(1);
    }

    [TestCase]
    public void TryConsume_WhenReady_UsesAChargeAndStartsTheRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4);

        // Act
        var consumed = tracker.TryConsume();

        // Assert
        consumed.ShouldBeTrue();
        tracker.Charges.ShouldBe(0);
        tracker.IsReady.ShouldBeFalse();
        tracker.Remaining.ShouldBe(4d);
        tracker.RechargeDuration.ShouldBe(4d);
        tracker.Progress.ShouldBe(0d);
    }

    [TestCase]
    public void TryConsume_WhenOutOfCharges_ReturnsFalseAndChangesNothing()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4);
        tracker.TryConsume();
        tracker.Advance(1);

        // Act
        var consumed = tracker.TryConsume();

        // Assert
        consumed.ShouldBeFalse();
        tracker.Charges.ShouldBe(0);
        tracker.Remaining.ShouldBe(3d);
    }

    [TestCase]
    public void TryConsume_WhileRecharging_DoesNotRestartTheRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 2);
        tracker.TryConsume();
        tracker.Advance(3);

        // Act
        tracker.TryConsume();

        // Assert
        tracker.Charges.ShouldBe(0);
        tracker.Remaining.ShouldBe(1d);
    }

    [TestCase]
    public void Advance_PartWay_CountsDownAndReportsProgress()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4);
        tracker.TryConsume();

        // Act
        var restored = tracker.Advance(1);

        // Assert
        restored.ShouldBe(0);
        tracker.Remaining.ShouldBe(3d);
        tracker.Progress.ShouldBe(0.25d);
        tracker.IsReady.ShouldBeFalse();
    }

    [TestCase]
    public void Advance_WhenTheRechargeCompletes_RestoresTheChargeAndStops()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4);
        tracker.TryConsume();

        // Act
        var restored = tracker.Advance(4);

        // Assert
        restored.ShouldBe(1);
        tracker.Charges.ShouldBe(1);
        tracker.Remaining.ShouldBe(0d);
        tracker.RechargeDuration.ShouldBe(0d);
        tracker.Progress.ShouldBe(1d);
    }

    [TestCase]
    public void Advance_WithSeveralChargesMissing_RechargesThemOneAtATime()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 3);
        tracker.TryConsume();
        tracker.TryConsume();

        // Act
        var restoredFirst = tracker.Advance(4);
        var remainingAfterFirst = tracker.Remaining;
        var restoredSecond = tracker.Advance(4);

        // Assert
        restoredFirst.ShouldBe(1);
        remainingAfterFirst.ShouldBe(4d);
        restoredSecond.ShouldBe(1);
        tracker.Charges.ShouldBe(3);
        tracker.Remaining.ShouldBe(0d);
    }

    [TestCase]
    public void Advance_WithALargeDelta_CarriesTheOvershootIntoTheNextRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 4);
        tracker.TryConsume();
        tracker.TryConsume();
        tracker.TryConsume();

        // Act
        var restored = tracker.Advance(9);

        // Assert
        restored.ShouldBe(2);
        tracker.Charges.ShouldBe(3);
        tracker.Remaining.ShouldBe(3d);
        tracker.Progress.ShouldBe(0.25d);
    }

    [TestCase]
    public void Advance_PastEveryRecharge_StopsAtFull()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 2);
        tracker.TryConsume();
        tracker.TryConsume();

        // Act
        var restored = tracker.Advance(100);

        // Assert
        restored.ShouldBe(2);
        tracker.Charges.ShouldBe(2);
        tracker.Remaining.ShouldBe(0d);
    }

    [TestCase]
    public void Advance_WhenFullOrDeltaIsNotPositive_DoesNothing()
    {
        // Arrange
        var full = new CooldownTracker(duration: 4);
        var recharging = new CooldownTracker(duration: 4);
        recharging.TryConsume();

        // Act
        var restoredWhenFull = full.Advance(10);
        var restoredByZero = recharging.Advance(0);
        var restoredByNegative = recharging.Advance(-10);

        // Assert
        restoredWhenFull.ShouldBe(0);
        restoredByZero.ShouldBe(0);
        restoredByNegative.ShouldBe(0);
        recharging.Remaining.ShouldBe(4d);
    }

    [TestCase]
    public void TryConsume_WhenDurationIsZero_AlwaysSucceedsAndKeepsTheCharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 0, maxCharges: 2);

        // Act
        var first = tracker.TryConsume();
        var second = tracker.TryConsume();
        var third = tracker.TryConsume();

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        third.ShouldBeTrue();
        tracker.Charges.ShouldBe(2);
        tracker.IsRecharging.ShouldBeFalse();
        tracker.Advance(1).ShouldBe(0);
    }

    [TestCase]
    public void Reset_RestoresEveryChargeAndClearsTheRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 3);
        tracker.TryConsume();
        tracker.TryConsume();
        tracker.Advance(1);

        // Act
        var restored = tracker.Reset();

        // Assert
        restored.ShouldBe(2);
        tracker.Charges.ShouldBe(3);
        tracker.Remaining.ShouldBe(0d);
        tracker.Progress.ShouldBe(1d);
        tracker.Reset().ShouldBe(0);
    }

    [TestCase]
    public void SetDuration_WhileRecharging_AppliesFromTheNextRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 2);
        tracker.TryConsume();
        tracker.TryConsume();
        tracker.Advance(1);

        // Act
        tracker.Duration = 2;
        var remainingAfterChange = tracker.Remaining;
        tracker.Advance(3);

        // Assert
        remainingAfterChange.ShouldBe(3d);
        tracker.Charges.ShouldBe(1);
        tracker.RechargeDuration.ShouldBe(2d);
        tracker.Remaining.ShouldBe(2d);
    }

    [TestCase]
    public void SetDuration_ToZeroWhileRecharging_FinishesTheRunningRechargeThenRefills()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 3);
        tracker.TryConsume();
        tracker.TryConsume();
        tracker.TryConsume();

        // Act
        tracker.Duration = 0;
        var restoredEarly = tracker.Advance(3);
        var restored = tracker.Advance(1);

        // Assert
        restoredEarly.ShouldBe(0);
        restored.ShouldBe(3);
        tracker.Charges.ShouldBe(3);
        tracker.IsRecharging.ShouldBeFalse();
    }

    [TestCase]
    public void SetMaxCharges_WhenFull_StaysFull()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 1);

        // Act
        tracker.MaxCharges = 3;

        // Assert
        tracker.Charges.ShouldBe(3);
        tracker.IsRecharging.ShouldBeFalse();
    }

    [TestCase]
    public void SetMaxCharges_RaisedWhileRecharging_KeepsChargesAndTheRunningRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 2);
        tracker.TryConsume();
        tracker.Advance(1);

        // Act
        tracker.MaxCharges = 3;
        var restored = tracker.Advance(3);

        // Assert
        restored.ShouldBe(1);
        tracker.Charges.ShouldBe(2);
        tracker.Remaining.ShouldBe(4d);
    }

    [TestCase]
    public void SetMaxCharges_LoweredToTheChargesHeld_ClearsTheRecharge()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 3);
        tracker.TryConsume();

        // Act
        tracker.MaxCharges = 1;

        // Assert
        tracker.Charges.ShouldBe(1);
        tracker.Remaining.ShouldBe(0d);
        tracker.Progress.ShouldBe(1d);
        tracker.Advance(10).ShouldBe(0);
    }

    [TestCase]
    public void SetMaxCharges_LoweredBelowWhatIsMissing_KeepsRecharging()
    {
        // Arrange
        var tracker = new CooldownTracker(duration: 4, maxCharges: 3);
        tracker.TryConsume();
        tracker.TryConsume();
        tracker.Advance(1);

        // Act
        tracker.MaxCharges = 2;

        // Assert
        tracker.Charges.ShouldBe(1);
        tracker.Remaining.ShouldBe(3d);
        tracker.Advance(3).ShouldBe(1);
        tracker.IsRecharging.ShouldBeFalse();
    }
}
