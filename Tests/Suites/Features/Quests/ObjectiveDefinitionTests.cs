using GdUnit4;
using Ouranos.Foundry.Features.Quests.Resources;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Quests;

[TestSuite]
[RequireGodotRuntime]
public class ObjectiveDefinitionTests
{
    [TestCase]
    public void Matches_ComparesTheEventName()
    {
        // Arrange
        var objective = new ObjectiveDefinition { EventName = "enemy_defeated" };

        // Act
        var same = objective.Matches("enemy_defeated", "wolf");
        var other = objective.Matches("item_collected", "wolf");

        // Assert
        same.ShouldBeTrue();
        other.ShouldBeFalse();
    }

    [TestCase]
    public void Matches_WhenThereIsASubject_ComparesThePayloadToo()
    {
        // Arrange
        var objective = new ObjectiveDefinition { EventName = "enemy_defeated", Subject = "wolf" };

        // Act
        var wolf = objective.Matches("enemy_defeated", "wolf");
        var boar = objective.Matches("enemy_defeated", "boar");
        var nothing = objective.Matches("enemy_defeated", default);

        // Assert
        wolf.ShouldBeTrue();
        boar.ShouldBeFalse();
        nothing.ShouldBeFalse();
    }

    [TestCase]
    public void Matches_WhenThereIsNoEventName_IsFalse()
    {
        // Arrange
        var objective = new ObjectiveDefinition();

        // Act
        var matches = objective.Matches("", default);

        // Assert
        matches.ShouldBeFalse();
    }

    [TestCase]
    public void GetAmount_IsANumericPayloadAndOtherwiseOne()
    {
        // Arrange
        var objective = new ObjectiveDefinition();

        // Act
        var whole = objective.GetAmount(3);
        var fraction = objective.GetAmount(2.5f);
        var text = objective.GetAmount("wolf");
        var nothing = objective.GetAmount(default);

        // Assert
        whole.ShouldBe(3f);
        fraction.ShouldBe(2.5f);
        text.ShouldBe(1f);
        nothing.ShouldBe(1f);
    }
}
