using System.Collections.Generic;
using GdUnit4;
using Ouranos.Foundry.Features.Interaction.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Interaction;

[TestSuite]
public class InteractionTrackerTests
{
    // No Godot object exists outside the engine; the fakes ignore the interactor.
    private static InteractionTracker CreateTracker(params FakeInteractable[] candidates)
    {
        var tracker = new InteractionTracker(null!);
        tracker.Update(At(candidates));
        return tracker;
    }

    /// <summary>Candidates at distances 0, 1, 2, … in the order given.</summary>
    private static List<(IInteractable, float)> At(params FakeInteractable[] candidates)
    {
        var result = new List<(IInteractable, float)>();
        foreach (var candidate in candidates)
        {
            result.Add((candidate, result.Count));
        }

        return result;
    }

    // ---- Focus ----

    [TestCase]
    public void Update_WithSeveralCandidates_FocusesTheNearest()
    {
        // Arrange
        var near = new FakeInteractable();
        var far = new FakeInteractable();

        // Act
        var tracker = CreateTracker(near, far);

        // Assert
        tracker.Focused.ShouldBe(near);
        near.HasFocus.ShouldBeTrue();
        far.HasFocus.ShouldBeFalse();
    }

    [TestCase]
    public void Update_WhenAFartherCandidateHasHigherPriority_FocusesIt()
    {
        // Arrange
        var near = new FakeInteractable();
        var far = new FakeInteractable { FocusPriority = 1 };

        // Act
        var tracker = CreateTracker(near, far);

        // Assert
        tracker.Focused.ShouldBe(far);
    }

    [TestCase]
    public void Update_SkipsDisabledAndUnwillingCandidates()
    {
        // Arrange
        var disabled = new FakeInteractable { Enabled = false };
        var unwilling = new FakeInteractable { Willing = false, FocusPriority = 5 };
        var usable = new FakeInteractable();

        // Act
        var tracker = CreateTracker(disabled, unwilling, usable);

        // Assert
        tracker.Focused.ShouldBe(usable);
    }

    [TestCase]
    public void Update_WhenTheFocusChanges_TellsBothAndReportsIt()
    {
        // Arrange
        var first = new FakeInteractable();
        var second = new FakeInteractable();
        var tracker = CreateTracker(first);
        var reported = new List<IInteractable?>();
        tracker.FocusChanged += reported.Add;

        // Act
        tracker.Update(At(second));
        tracker.Update(At(second));
        tracker.Update([]);

        // Assert
        first.HasFocus.ShouldBeFalse();
        second.HasFocus.ShouldBeFalse();
        reported.ShouldBe([second, null]);
    }

    // ---- Press ----

    [TestCase]
    public void Begin_WithoutAFocus_ReturnsFalse()
    {
        // Arrange
        var tracker = CreateTracker();

        // Act / Assert
        tracker.Begin().ShouldBeFalse();
    }

    [TestCase]
    public void Begin_OnAPressInteractable_InteractsAtOnce()
    {
        // Arrange
        var door = new FakeInteractable();
        var tracker = CreateTracker(door);
        IInteractable? interacted = null;
        tracker.Interacted += target => interacted = target;

        // Act
        var result = tracker.Begin();

        // Assert
        result.ShouldBeTrue();
        door.Interactions.ShouldBe(1);
        interacted.ShouldBe(door);
        tracker.IsHolding.ShouldBeFalse();
    }

    [TestCase]
    public void Begin_WhenTheFocusRefuses_ReturnsFalseAndReportsNothing()
    {
        // Arrange
        var door = new FakeInteractable();
        var tracker = CreateTracker(door);
        door.Willing = false; // Since the last Update.
        var reported = false;
        tracker.Interacted += _ => reported = true;

        // Act / Assert
        tracker.Begin().ShouldBeFalse();
        reported.ShouldBeFalse();
    }

    // ---- Hold ----

    [TestCase]
    public void Advance_WhileHolding_ReportsProgressAndInteractsWhenTheDurationIsUp()
    {
        // Arrange
        var lever = new FakeInteractable { HoldDuration = 1.0 };
        var tracker = CreateTracker(lever);
        var progress = new List<float>();
        tracker.HoldProgressChanged += progress.Add;

        // Act
        tracker.Begin();
        tracker.Advance(0.5);
        var halfway = tracker.HoldProgress;
        var interactionsHalfway = lever.Interactions;
        tracker.Advance(0.5);

        // Assert
        halfway.ShouldBe(0.5f);
        interactionsHalfway.ShouldBe(0);
        lever.Interactions.ShouldBe(1);
        progress.ShouldBe([0.5f, 1f, 0f]);
        tracker.IsHolding.ShouldBeFalse();
    }

    [TestCase]
    public void Advance_AfterAHoldCompleted_DoesNotInteractAgain()
    {
        // Arrange
        var lever = new FakeInteractable { HoldDuration = 0.2 };
        var tracker = CreateTracker(lever);
        tracker.Begin();
        tracker.Advance(0.2);

        // Act
        tracker.Advance(1.0);

        // Assert
        lever.Interactions.ShouldBe(1);
    }

    [TestCase]
    public void Cancel_WhileHolding_AbandonsTheHold()
    {
        // Arrange
        var lever = new FakeInteractable { HoldDuration = 1.0 };
        var tracker = CreateTracker(lever);
        tracker.Begin();
        tracker.Advance(0.9);

        // Act
        tracker.Cancel();
        tracker.Advance(0.5);

        // Assert
        lever.Interactions.ShouldBe(0);
        tracker.HoldProgress.ShouldBe(0f);
    }

    [TestCase]
    public void Update_WhenTheFocusIsLostWhileHolding_AbandonsTheHold()
    {
        // Arrange
        var lever = new FakeInteractable { HoldDuration = 1.0 };
        var tracker = CreateTracker(lever);
        tracker.Begin();
        tracker.Advance(0.9);

        // Act
        tracker.Update([]);
        tracker.Update(At(lever));
        tracker.Advance(0.5);

        // Assert
        lever.Interactions.ShouldBe(0);
    }

    [TestCase]
    public void Interact_OnAHoldInteractable_SkipsTheHold()
    {
        // Arrange
        var lever = new FakeInteractable { HoldDuration = 1.0 };
        var tracker = CreateTracker(lever);

        // Act
        var result = tracker.Interact();

        // Assert
        result.ShouldBeTrue();
        lever.Interactions.ShouldBe(1);
    }
}
