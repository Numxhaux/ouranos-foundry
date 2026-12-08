using System.Collections.Generic;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.Reputation.Nodes;
using Ouranos.Foundry.Features.Reputation.Resources;
using Ouranos.Foundry.Features.Reputation.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Reputation;

[TestSuite]
[RequireGodotRuntime]
public class ReputationManagerTests
{
    private static ReputationScopeDefinition MakeScope(
        string id,
        ReputationScopeDefinition? parent = null
    )
    {
        return new ReputationScopeDefinition { Id = id, Parent = parent };
    }

    private static ReputationTierDefinition MakeTier(string id, float minValue)
    {
        return new ReputationTierDefinition { Id = id, MinValue = minValue };
    }

    /// <summary>city ─ mira, tobin, with hostile / neutral (0) / friendly (10) tiers.</summary>
    private static ReputationManager CreateManager()
    {
        var city = MakeScope("city");
        return new ReputationManager()
            .With(
                ReputationManager.PropertyName.Scopes,
                // The city is tracked through its children.
                new Godot.Collections.Array<ReputationScopeDefinition>([
                    MakeScope("mira", city),
                    MakeScope("tobin", city),
                ])
            )
            .With(
                ReputationManager.PropertyName.Tiers,
                new Godot.Collections.Array<ReputationTierDefinition>([
                    MakeTier("hostile", -10f),
                    MakeTier("neutral", 0f),
                    MakeTier("friendly", 10f),
                ])
            );
    }

    [TestCase]
    public void Change_RaisesTheScopeFullyItsParentPartlyAndNotItsSibling()
    {
        // Arrange
        var manager = CreateManager();

        // Act
        manager.Change("mira", 10f);

        // Assert
        manager.GetStanding("mira").ShouldBe(10f);
        manager.GetStanding("city").ShouldBe(5f);
        manager.GetStanding("tobin").ShouldBe(0f);

        manager.Free();
    }

    [TestCase]
    public void Change_EmitsReputationChangedForEveryScopeThatMoved()
    {
        // Arrange
        var manager = CreateManager();
        var log = new List<string>();
        manager.ReputationChanged += (scope, previous, current, source) =>
            log.Add($"{scope}:{previous}->{current}:{source.AsString()}");

        // Act
        manager.Change("mira", 10f, "quest");

        // Assert
        log.ShouldBe(["city:0->5:quest", "mira:0->10:quest"], ignoreOrder: true);

        manager.Free();
    }

    [TestCase]
    public void Change_AcrossAThreshold_EmitsTierChanged()
    {
        // Arrange
        var manager = CreateManager();
        var log = new List<string>();
        manager.TierChanged += (scope, previous, current) =>
            log.Add($"{scope}:{previous.Id}->{current.Id}");

        // Act
        manager.Change("mira", 10f);
        manager.Change("mira", 5f);

        // Assert
        log.ShouldBe(["mira:neutral->friendly"]);
        manager.GetTier("mira")?.Id.ShouldBe((StringName)"friendly");
        manager.GetTier("city")?.Id.ShouldBe((StringName)"neutral");

        manager.Free();
    }

    [TestCase]
    public void Pin_HoldsTheStandingAndEmitsTheJump()
    {
        // Arrange
        var manager = CreateManager();
        var log = new List<string>();
        manager.ReputationChanged += (scope, previous, current, _) =>
            log.Add($"{scope}:{previous}->{current}");

        // Act
        manager.Pin("mira", 50f);
        manager.Change("city", -40f);

        // Assert
        manager.IsPinned("mira").ShouldBeTrue();
        manager.GetStanding("mira").ShouldBe(50f);
        log.ShouldBe(["mira:0->50", "city:0->-40", "tobin:0->-20"], ignoreOrder: true);

        manager.Unpin("mira");
        manager.GetStanding("mira").ShouldBe(-20f);

        manager.Free();
    }

    [TestCase]
    public void AddScope_AtRuntime_TracksItUnderItsParent()
    {
        // Arrange
        var manager = CreateManager();
        manager.Change("city", 10f);
        var city = manager.Scopes[0].Parent;

        // Act
        var added = manager.AddScope(MakeScope("newcomer", city));

        // Assert
        added.ShouldBeTrue();
        manager.HasScope("newcomer").ShouldBeTrue();
        manager.GetStanding("newcomer").ShouldBe(5f);

        manager.Free();
    }

    [TestCase]
    public void AddScope_WhenAScopeIsItsOwnAncestor_ReturnsFalse()
    {
        // Arrange
        var manager = CreateManager();
        var a = MakeScope("a");
        var b = MakeScope("b", a);
        a.Parent = b;

        // Act
        var added = manager.AddScope(a);

        // Assert
        added.ShouldBeFalse();
        manager.HasScope("a").ShouldBeFalse();

        a.Parent = null;
        manager.Free();
    }

    [TestCase]
    public void GetStanding_ForAnUnknownScope_ReturnsZero()
    {
        // Arrange
        var manager = CreateManager();

        // Act
        manager.Change("nobody", 10f);

        // Assert
        manager.GetStanding("nobody").ShouldBe(0f);
        manager.GetTier("nobody").ShouldBeNull();

        manager.Free();
    }

    [TestCase]
    public void Load_WithEmptyData_ClearsChangesAndPins()
    {
        // Arrange
        var manager = CreateManager();
        var untouched = manager.GetStanding("mira");
        manager.Change("mira", 12f);
        manager.Pin("tobin", 30f);

        // Act
        ((ISaveable)manager).Load([]);

        // Assert
        manager.GetStanding("mira").ShouldBe(untouched);
        manager.IsPinned("tobin").ShouldBeFalse();

        manager.Free();
    }

    [TestCase]
    public void SaveThenLoad_OnAFreshManager_RestoresStandingsAndPins()
    {
        // Arrange
        var saved = CreateManager();
        saved.Change("mira", 12f);
        saved.Change("city", -4f);
        saved.Pin("tobin", 30f);
        var restored = CreateManager();

        // Act: through JSON, as a save file would.
        var json = Json.Stringify(((ISaveable)saved).Save());
        ((ISaveable)restored).Load(Json.ParseString(json).AsGodotDictionary<string, Variant>());

        // Assert
        restored.GetStanding("mira").ShouldBe(saved.GetStanding("mira"));
        restored.GetStanding("city").ShouldBe(saved.GetStanding("city"));
        restored.GetStanding("tobin").ShouldBe(30f);
        restored.IsPinned("tobin").ShouldBeTrue();
        restored.GetTier("mira")?.Id.ShouldBe((StringName)"friendly");

        saved.Free();
        restored.Free();
    }

    [TestCase]
    public void Condition_ComparesTheStandingToAValue()
    {
        // Arrange
        var manager = CreateManager();
        var condition = new ReputationCondition { Scope = manager.Scopes[0], Value = 10f };

        // Act
        var before = condition.IsMet(manager);
        manager.Change("mira", 10f);
        var after = condition.IsMet(manager);

        // Assert
        before.ShouldBeFalse();
        after.ShouldBeTrue();

        manager.Free();
    }

    [TestCase]
    public void Condition_WithATier_ComparesTiers()
    {
        // Arrange
        var manager = CreateManager();
        var neutral = manager.Tiers[1];
        var atLeastNeutral = new ReputationCondition { Scope = manager.Scopes[0], Tier = neutral };
        var belowNeutral = new ReputationCondition
        {
            Scope = manager.Scopes[0],
            Tier = neutral,
            Comparison = ReputationComparison.Less,
        };
        var exactlyNeutral = new ReputationCondition
        {
            Scope = manager.Scopes[0],
            Tier = neutral,
            Comparison = ReputationComparison.Equal,
        };

        // Act and assert: 5 is still neutral, 15 is friendly, -1 is hostile.
        manager.Change("mira", 5f);
        atLeastNeutral.IsMet(manager).ShouldBeTrue();
        exactlyNeutral.IsMet(manager).ShouldBeTrue();
        belowNeutral.IsMet(manager).ShouldBeFalse();

        manager.Change("mira", 10f);
        atLeastNeutral.IsMet(manager).ShouldBeTrue();
        exactlyNeutral.IsMet(manager).ShouldBeFalse();

        manager.Change("mira", -16f);
        atLeastNeutral.IsMet(manager).ShouldBeFalse();
        belowNeutral.IsMet(manager).ShouldBeTrue();

        manager.Free();
    }

    [TestCase]
    public void Condition_WithoutAScope_IsNotMet()
    {
        // Arrange
        var manager = CreateManager();
        var condition = new ReputationCondition { Comparison = ReputationComparison.Less };

        // Assert
        condition.IsMet(manager).ShouldBeFalse();
        condition.IsMet(null).ShouldBeFalse();

        manager.Free();
    }
}
