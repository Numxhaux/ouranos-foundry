using System;
using System.Collections.Generic;
using GdUnit4;
using Ouranos.Foundry.Features.Reputation.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Reputation;

[TestSuite]
public class ReputationLedgerTests
{
    /// <summary>
    /// vale ─ oakham ─ mira, tobin
    ///      └ saltmere ─ ysolde
    /// with a factor of 0.5 at every step.
    /// </summary>
    private static ReputationLedger MakeLedger()
    {
        var ledger = new ReputationLedger();
        ledger.AddScope("vale");
        ledger.AddScope("oakham", "vale");
        ledger.AddScope("saltmere", "vale");
        ledger.AddScope("mira", "oakham");
        ledger.AddScope("tobin", "oakham");
        ledger.AddScope("ysolde", "saltmere");
        return ledger;
    }

    [TestCase]
    public void Change_AtALeaf_RaisesItFullyAndItsAncestorsPartly()
    {
        // Arrange
        var ledger = MakeLedger();

        // Act
        ledger.Change("mira", 8f);

        // Assert
        ledger.Get("mira").ShouldBe(8f);
        ledger.Get("oakham").ShouldBe(4f);
        ledger.Get("vale").ShouldBe(2f);
    }

    [TestCase]
    public void Change_AtALeaf_LeavesSiblingsAndOtherBranchesAlone()
    {
        // Arrange
        var ledger = MakeLedger();

        // Act
        ledger.Change("mira", 8f);

        // Assert
        ledger.Get("tobin").ShouldBe(0f);
        ledger.Get("saltmere").ShouldBe(0f);
        ledger.Get("ysolde").ShouldBe(0f);
    }

    [TestCase]
    public void Change_AtTheRoot_CarriesDownEveryLevel()
    {
        // Arrange
        var ledger = MakeLedger();

        // Act
        ledger.Change("vale", 8f);

        // Assert
        ledger.Get("vale").ShouldBe(8f);
        ledger.Get("saltmere").ShouldBe(4f);
        ledger.Get("ysolde").ShouldBe(2f);
    }

    [TestCase]
    public void Change_InTheMiddle_GoesBothUpAndDown()
    {
        // Arrange
        var ledger = MakeLedger();

        // Act
        ledger.Change("oakham", 8f);

        // Assert
        ledger.Get("vale").ShouldBe(4f);
        ledger.Get("mira").ShouldBe(4f);
        ledger.Get("tobin").ShouldBe(4f);
        ledger.Get("saltmere").ShouldBe(0f);
    }

    [TestCase]
    public void Get_WithDifferentFactorsPerLevel_MultipliesThemAlongTheLine()
    {
        // Arrange
        var ledger = new ReputationLedger();
        ledger.AddScope("realm");
        ledger.AddScope("guild", "realm", inheritFactor: 0.5f);
        ledger.AddScope("chapter", "guild", inheritFactor: 0.2f);
        ledger.AddScope("member", "chapter", inheritFactor: 1f);

        // Act
        ledger.Change("realm", 100f);

        // Assert
        ledger.Get("guild").ShouldBe(50f);
        ledger.Get("chapter").ShouldBe(10f);
        ledger.Get("member").ShouldBe(10f);
    }

    [TestCase]
    public void Get_WithBaseValues_CarriesThemDownButNotUp()
    {
        // Arrange
        var ledger = new ReputationLedger();
        ledger.AddScope("city", baseValue: -20f);
        ledger.AddScope("guard", "city", baseValue: 4f);

        // Assert
        ledger.Get("city").ShouldBe(-20f);
        ledger.Get("guard").ShouldBe(-6f);
    }

    [TestCase]
    public void Get_WhenTheFactorIsZero_IgnoresTheParent()
    {
        // Arrange
        var ledger = new ReputationLedger();
        ledger.AddScope("city");
        ledger.AddScope("hermit", "city", inheritFactor: 0f);

        // Act
        ledger.Change("city", 10f);
        ledger.Change("hermit", 3f);

        // Assert
        ledger.Get("hermit").ShouldBe(3f);
        ledger.Get("city").ShouldBe(10f);
    }

    [TestCase]
    public void AddScope_AfterChanges_InheritsThem()
    {
        // Arrange
        var ledger = MakeLedger();
        ledger.Change("oakham", 8f);

        // Act
        ledger.AddScope("newcomer", "oakham");

        // Assert
        ledger.Get("newcomer").ShouldBe(4f);
    }

    [TestCase]
    public void AddScope_WhenTheParentIsUnknownOrTheIdIsTaken_Throws()
    {
        // Arrange
        var ledger = MakeLedger();

        // Assert
        Should.Throw<ArgumentException>(() => ledger.AddScope("orphan", "nowhere"));
        Should.Throw<ArgumentException>(() => ledger.AddScope("mira"));
        Should.Throw<ArgumentException>(() => ledger.Get("nowhere"));
    }

    [TestCase]
    public void Pin_FixesTheStandingWhateverHappensOnItsLine()
    {
        // Arrange
        var ledger = MakeLedger();

        // Act
        ledger.Pin("mira", 50f);
        ledger.Change("oakham", -40f);
        ledger.Change("mira", -10f);

        // Assert
        ledger.IsPinned("mira").ShouldBeTrue();
        ledger.Get("mira").ShouldBe(50f);
        ledger.Get("tobin").ShouldBe(-20f);
    }

    [TestCase]
    public void Unpin_AppliesTheChangesMadeWhilePinned()
    {
        // Arrange
        var ledger = MakeLedger();
        ledger.Pin("mira", 50f);
        ledger.Change("oakham", -40f);
        ledger.Change("mira", -10f);

        // Act
        ledger.Unpin("mira");

        // Assert
        ledger.IsPinned("mira").ShouldBeFalse();
        ledger.Get("mira").ShouldBe(-30f);
    }

    [TestCase]
    public void GetTier_AtAndAroundAThreshold_PicksTheTierThatStartsThere()
    {
        // Arrange
        var ledger = MakeLedger();
        ledger.SetTiers([("friendly", 10f), ("hostile", -10f), ("neutral", 0f)]);

        // Assert
        ledger.TierFor(-0.01f).ShouldBe("hostile");
        ledger.TierFor(0f).ShouldBe("neutral");
        ledger.TierFor(9.99f).ShouldBe("neutral");
        ledger.TierFor(10f).ShouldBe("friendly");
        ledger.TierFor(1000f).ShouldBe("friendly");

        ledger.Change("mira", 10f);
        ledger.GetTier("mira").ShouldBe("friendly");
        ledger.GetTier("oakham").ShouldBe("neutral");
    }

    [TestCase]
    public void GetTier_BelowTheLowestThreshold_ReturnsTheLowestTier()
    {
        // Arrange
        var ledger = MakeLedger();
        ledger.SetTiers([("hostile", -10f), ("neutral", 0f)]);

        // Assert
        ledger.TierFor(-500f).ShouldBe("hostile");
    }

    [TestCase]
    public void GetTier_WithoutTiers_ReturnsNull()
    {
        // Arrange
        var ledger = MakeLedger();

        // Assert
        ledger.GetTier("mira").ShouldBeNull();
    }

    [TestCase]
    public void Changed_IsRaisedOncePerScopeThatMoved_WithTheSource()
    {
        // Arrange
        var ledger = MakeLedger();
        var changes = new List<ReputationChange>();
        ledger.Changed += changes.Add;

        // Act
        ledger.Change("mira", 8f, "quest");

        // Assert
        changes.ShouldBe(
            [
                new ReputationChange("vale", 0f, 2f, "quest"),
                new ReputationChange("oakham", 0f, 4f, "quest"),
                new ReputationChange("mira", 0f, 8f, "quest"),
            ],
            ignoreOrder: true
        );
    }

    [TestCase]
    public void Changed_IsNotRaisedForAPinnedScope()
    {
        // Arrange
        var ledger = MakeLedger();
        ledger.Pin("mira", 50f);
        var changed = new List<string>();
        ledger.Changed += change => changed.Add(change.Scope);

        // Act
        ledger.Change("oakham", 8f);

        // Assert
        changed.ShouldNotContain("mira");
        changed.ShouldContain("tobin");
    }

    [TestCase]
    public void Restore_ReproducesEveryStandingAndPin()
    {
        // Arrange
        var saved = MakeLedger();
        saved.Change("mira", 8f);
        saved.Change("vale", -4f);
        saved.Pin("ysolde", 30f);
        var restored = MakeLedger();
        restored.Change("tobin", 99f);
        restored.Pin("oakham", 1f);

        // Act
        restored.Restore(saved.GetChanges(), saved.GetPins());

        // Assert
        foreach (var scope in saved.Scopes)
        {
            restored.Get(scope).ShouldBe(saved.Get(scope), scope);
        }

        restored.IsPinned("ysolde").ShouldBeTrue();
        restored.IsPinned("oakham").ShouldBeFalse();
    }

    [TestCase]
    public void Restore_IgnoresScopesTheLedgerDoesNotHave()
    {
        // Arrange
        var ledger = MakeLedger();

        // Act
        ledger.Restore(
            new Dictionary<string, float> { ["gone"] = 5f, ["mira"] = 2f },
            new Dictionary<string, float> { ["gone"] = 5f }
        );

        // Assert
        ledger.Get("mira").ShouldBe(2f);
    }
}
