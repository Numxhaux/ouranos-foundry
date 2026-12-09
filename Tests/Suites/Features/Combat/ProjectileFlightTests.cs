using GdUnit4;
using Ouranos.Foundry.Features.Combat.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Combat;

[TestSuite]
public class ProjectileFlightTests
{
    [TestCase]
    public void IsFlying_BeforeLaunch_IsFalse()
    {
        // Arrange / Act
        var flight = new ProjectileFlight();

        // Assert
        flight.IsFlying.ShouldBeFalse();
        flight.RemainingRange.ShouldBe(0);
    }

    [TestCase]
    public void Advance_WhenRangeRunsOut_EndsTheFlight()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 100, lifetime: 0, pierce: 1);

        // Act
        var first = flight.Advance(60, 1);
        var remaining = flight.RemainingRange;
        var second = flight.Advance(40, 1);

        // Assert
        first.ShouldBeFalse();
        remaining.ShouldBe(40);
        second.ShouldBeTrue();
        flight.IsFlying.ShouldBeFalse();
    }

    [TestCase]
    public void Advance_WhenLifetimeRunsOut_EndsTheFlight()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 0, lifetime: 1, pierce: 1);

        // Act
        var first = flight.Advance(1000, 0.5);
        var second = flight.Advance(1000, 0.5);

        // Assert
        first.ShouldBeFalse();
        second.ShouldBeTrue();
    }

    [TestCase]
    public void Advance_WithoutLimits_NeverEndsTheFlight()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 0, lifetime: 0, pierce: 1);

        // Act
        var ended = flight.Advance(1e12, 1e12);

        // Assert
        ended.ShouldBeFalse();
        flight.RemainingRange.ShouldBe(double.PositiveInfinity);
    }

    [TestCase]
    public void Advance_AfterTheFlightEnded_ReturnsFalse()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 10, lifetime: 0, pierce: 1);
        flight.Stop();

        // Act
        var ended = flight.Advance(10, 1);

        // Assert
        ended.ShouldBeFalse();
    }

    [TestCase]
    public void RecordHit_EndsTheFlightOnThePierceCount()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 0, lifetime: 0, pierce: 3);

        // Act
        var first = flight.RecordHit();
        var second = flight.RecordHit();
        var third = flight.RecordHit();

        // Assert
        first.ShouldBeFalse();
        second.ShouldBeFalse();
        third.ShouldBeTrue();
        flight.IsFlying.ShouldBeFalse();
    }

    [TestCase]
    public void RecordHit_WhenPierceIsBelowOne_EndsTheFlightOnTheFirstHit()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 0, lifetime: 0, pierce: 0);

        // Act
        var ended = flight.RecordHit();

        // Assert
        ended.ShouldBeTrue();
    }

    [TestCase]
    public void Launch_AfterAFlightEnded_StartsAFreshOne()
    {
        // Arrange
        var flight = new ProjectileFlight();
        flight.Launch(maxRange: 100, lifetime: 1, pierce: 1);
        flight.Advance(90, 0.9);
        flight.RecordHit();

        // Act
        flight.Launch(maxRange: 100, lifetime: 1, pierce: 1);
        var ended = flight.Advance(90, 0.9);

        // Assert
        ended.ShouldBeFalse();
        flight.RemainingRange.ShouldBe(10);
    }
}
