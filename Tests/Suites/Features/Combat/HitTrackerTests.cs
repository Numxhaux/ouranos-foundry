using GdUnit4;
using Ouranos.Foundry.Features.Combat.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Combat;

[TestSuite]
public class HitTrackerTests
{
    [TestCase]
    public void CanHit_BeforeActivation_ReturnsFalse()
    {
        // Arrange
        var tracker = new HitTracker<string>();

        // Act
        var canHit = tracker.CanHit("a");

        // Assert
        tracker.IsActive.ShouldBeFalse();
        canHit.ShouldBeFalse();
    }

    [TestCase]
    public void Record_WithoutRehitInterval_BlocksTargetForTheActivation()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate();

        // Act
        tracker.Record("a");
        tracker.Advance(1_000);

        // Assert
        tracker.CanHit("a").ShouldBeFalse();
        tracker.CanHit("b").ShouldBeTrue();
    }

    [TestCase]
    public void Activate_WhenTargetsWereHit_ForgetsThem()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate();
        tracker.Record("a");

        // Act
        tracker.Activate();

        // Assert
        tracker.CanHit("a").ShouldBeTrue();
    }

    [TestCase]
    public void Record_WithRehitInterval_BlocksTargetUntilItElapses()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate();
        tracker.Record("a", 0.5);

        // Act
        tracker.Advance(0.25);
        var beforeInterval = tracker.CanHit("a");
        tracker.Advance(0.25);

        // Assert
        beforeInterval.ShouldBeFalse();
        tracker.CanHit("a").ShouldBeTrue();
    }

    [TestCase]
    public void Record_WithRehitInterval_TimesEachTargetSeparately()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate();
        tracker.Record("a", 0.5);
        tracker.Advance(0.25);
        tracker.Record("b", 0.5);

        // Act
        tracker.Advance(0.25);

        // Assert
        tracker.CanHit("a").ShouldBeTrue();
        tracker.CanHit("b").ShouldBeFalse();
    }

    [TestCase]
    public void Advance_WhenDurationRunsOut_DeactivatesAndReportsItOnce()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate(0.5);

        // Act
        var early = tracker.Advance(0.25);
        var activeEarly = tracker.IsActive;
        var expired = tracker.Advance(0.25);
        var again = tracker.Advance(0.25);

        // Assert
        early.ShouldBeFalse();
        activeEarly.ShouldBeTrue();
        expired.ShouldBeTrue();
        again.ShouldBeFalse();
        tracker.IsActive.ShouldBeFalse();
        tracker.CanHit("a").ShouldBeFalse();
    }

    [TestCase]
    public void Advance_WhenActivatedWithoutDuration_NeverDeactivates()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate();

        // Act
        var expired = tracker.Advance(100_000);

        // Assert
        expired.ShouldBeFalse();
        tracker.IsActive.ShouldBeTrue();
    }

    [TestCase]
    public void Activate_WhileActive_RestartsTheDuration()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate(0.5);
        tracker.Advance(0.25);

        // Act
        tracker.Activate(0.5);
        var expired = tracker.Advance(0.25);

        // Assert
        expired.ShouldBeFalse();
        tracker.IsActive.ShouldBeTrue();
    }

    [TestCase]
    public void Deactivate_WhenActive_StopsHitsAndTheCountdown()
    {
        // Arrange
        var tracker = new HitTracker<string>();
        tracker.Activate(0.5);

        // Act
        tracker.Deactivate();
        var expired = tracker.Advance(1);

        // Assert
        expired.ShouldBeFalse();
        tracker.IsActive.ShouldBeFalse();
        tracker.CanHit("a").ShouldBeFalse();
    }
}
