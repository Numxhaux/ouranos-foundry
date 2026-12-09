using GdUnit4;
using Ouranos.Foundry.Features.Quests.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Quests;

[TestSuite]
public class ObjectiveProgressTests
{
    [TestCase]
    public void Constructor_StartsAtZeroAndIncomplete()
    {
        // Act
        var progress = new ObjectiveProgress(ObjectiveMode.Count, target: 5);

        // Assert
        progress.Value.ShouldBe(0f);
        progress.Target.ShouldBe(5f);
        progress.Fraction.ShouldBe(0f);
        progress.IsComplete.ShouldBeFalse();
    }

    [TestCase]
    public void Constructor_WhenTheTargetIsZeroOrLess_IsCompleteFromTheStart()
    {
        // Act
        var progress = new ObjectiveProgress(ObjectiveMode.Count, target: -3);

        // Assert
        progress.Target.ShouldBe(0f);
        progress.IsComplete.ShouldBeTrue();
        progress.Fraction.ShouldBe(1f);
    }

    [TestCase]
    public void Apply_WhenCounting_AddsEachAmount()
    {
        // Arrange
        var progress = new ObjectiveProgress(ObjectiveMode.Count, target: 5);

        // Act
        var first = progress.Apply(2);
        var second = progress.Apply(1);

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        progress.Value.ShouldBe(3f);
        progress.Fraction.ShouldBe(0.6f);
        progress.IsComplete.ShouldBeFalse();
    }

    [TestCase]
    public void Apply_WhenCounting_StopsAtTheTarget()
    {
        // Arrange
        var progress = new ObjectiveProgress(ObjectiveMode.Count, target: 5);

        // Act
        var reaching = progress.Apply(8);
        var beyond = progress.Apply(1);

        // Assert
        reaching.ShouldBeTrue();
        beyond.ShouldBeFalse();
        progress.Value.ShouldBe(5f);
        progress.IsComplete.ShouldBeTrue();
    }

    [TestCase]
    public void Apply_WhenCounting_IgnoresAmountsOfZeroOrLess()
    {
        // Arrange
        var progress = new ObjectiveProgress(ObjectiveMode.Count, target: 5);
        progress.Apply(3);

        // Act
        var zero = progress.Apply(0);
        var negative = progress.Apply(-2);

        // Assert
        zero.ShouldBeFalse();
        negative.ShouldBeFalse();
        progress.Value.ShouldBe(3f);
    }

    [TestCase]
    public void Apply_WhenReaching_KeepsTheHighestAmountSeen()
    {
        // Arrange
        var progress = new ObjectiveProgress(ObjectiveMode.Reach, target: 100);

        // Act
        var first = progress.Apply(40);
        var lower = progress.Apply(25);
        var higher = progress.Apply(70);

        // Assert
        first.ShouldBeTrue();
        lower.ShouldBeFalse();
        higher.ShouldBeTrue();
        progress.Value.ShouldBe(70f);
    }

    [TestCase]
    public void Apply_WhenReachingTheTarget_Completes()
    {
        // Arrange
        var progress = new ObjectiveProgress(ObjectiveMode.Reach, target: 100);

        // Act
        progress.Apply(250);

        // Assert
        progress.Value.ShouldBe(100f);
        progress.IsComplete.ShouldBeTrue();
    }

    [TestCase]
    public void Set_KeepsTheValueWithinZeroAndTheTarget()
    {
        // Arrange
        var progress = new ObjectiveProgress(ObjectiveMode.Count, target: 5);

        // Act
        progress.Set(3);
        var within = progress.Value;
        progress.Set(9);
        var above = progress.Value;
        progress.Set(-1);

        // Assert
        within.ShouldBe(3f);
        above.ShouldBe(5f);
        progress.Value.ShouldBe(0f);
    }
}
