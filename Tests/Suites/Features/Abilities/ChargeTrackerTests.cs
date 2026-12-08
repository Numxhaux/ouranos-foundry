using GdUnit4;
using Ouranos.Foundry.Features.Abilities.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Abilities;

[TestSuite]
public class ChargeTrackerTests
{
    [TestCase]
    public void Constructor_WhenValuesAreNegative_ClampsThemToZero()
    {
        // Act
        var tracker = new ChargeTracker(minTime: -1, maxTime: -2);

        // Assert
        tracker.MinTime.ShouldBe(0d);
        tracker.MaxTime.ShouldBe(0d);
        tracker.IsCharging.ShouldBeFalse();
    }

    [TestCase]
    public void Advance_WhileCharging_GrowsTheChargeTowardsMaxTime()
    {
        // Arrange
        var tracker = new ChargeTracker(maxTime: 2);
        tracker.Begin();

        // Act
        tracker.Advance(0.5);

        // Assert
        tracker.Time.ShouldBe(0.5d);
        tracker.Charge.ShouldBe(0.25d);
    }

    [TestCase]
    public void Advance_PastMaxTime_StopsAtFullCharge()
    {
        // Arrange
        var tracker = new ChargeTracker(maxTime: 2);
        tracker.Begin();

        // Act
        tracker.Advance(5);

        // Assert
        tracker.Time.ShouldBe(2d);
        tracker.Charge.ShouldBe(1d);
        tracker.IsCharging.ShouldBeTrue();
    }

    [TestCase]
    public void Advance_WhenNotCharging_DoesNothing()
    {
        // Arrange
        var tracker = new ChargeTracker(maxTime: 2);

        // Act
        tracker.Advance(1);

        // Assert
        tracker.Time.ShouldBe(0d);
        tracker.Charge.ShouldBe(0d);
    }

    [TestCase]
    public void Advance_WithoutMaxTime_HoldsWithoutLimitAtFullCharge()
    {
        // Arrange
        var tracker = new ChargeTracker();
        tracker.Begin();

        // Act
        tracker.Advance(30);

        // Assert
        tracker.Time.ShouldBe(30d);
        tracker.Charge.ShouldBe(1d);
    }

    [TestCase]
    public void Begin_WhenAlreadyCharging_ReturnsFalseAndKeepsTheHold()
    {
        // Arrange
        var tracker = new ChargeTracker(maxTime: 2);
        tracker.Begin();
        tracker.Advance(1);

        // Act
        var began = tracker.Begin();

        // Assert
        began.ShouldBeFalse();
        tracker.Time.ShouldBe(1d);
    }

    [TestCase]
    public void Release_BeforeMinTime_ReturnsFalse()
    {
        // Arrange
        var tracker = new ChargeTracker(minTime: 0.5, maxTime: 2);
        tracker.Begin();
        tracker.Advance(0.4);

        // Act
        var released = tracker.Release();

        // Assert
        released.ShouldBeFalse();
        tracker.IsCharging.ShouldBeFalse();
    }

    [TestCase]
    public void Release_AtMinTime_ReturnsTrueAndKeepsTheCharge()
    {
        // Arrange
        var tracker = new ChargeTracker(minTime: 0.5, maxTime: 2);
        tracker.Begin();
        tracker.Advance(0.5);

        // Act
        var released = tracker.Release();

        // Assert
        released.ShouldBeTrue();
        tracker.IsCharging.ShouldBeFalse();
        tracker.Time.ShouldBe(0.5d);
        tracker.Charge.ShouldBe(0.25d);
    }

    [TestCase]
    public void Release_WhenNotCharging_ReturnsFalse()
    {
        // Arrange
        var tracker = new ChargeTracker();

        // Act
        var released = tracker.Release();

        // Assert
        released.ShouldBeFalse();
    }

    [TestCase]
    public void Reset_EndsTheHoldAndClearsTheTime()
    {
        // Arrange
        var tracker = new ChargeTracker(maxTime: 2);
        tracker.Begin();
        tracker.Advance(1);

        // Act
        tracker.Reset();

        // Assert
        tracker.IsCharging.ShouldBeFalse();
        tracker.Time.ShouldBe(0d);
        tracker.Begin().ShouldBeTrue();
    }
}
