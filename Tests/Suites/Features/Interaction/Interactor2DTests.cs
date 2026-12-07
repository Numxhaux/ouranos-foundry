using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Interaction.Nodes;
using Ouranos.Foundry.Features.Interaction.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Interaction;

[TestSuite]
[RequireGodotRuntime]
public partial class Interactor2DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    private static T WithShape<T>(T area, float x)
        where T : Area2D
    {
        area.Position = new Vector2(x, 0f);
        area.AddChild(
            new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(40, 40) } }
        );
        return area;
    }

    /// <summary>A world in the tree: an interactor at x = 0 and the interactables given.</summary>
    private static (Node2D World, Interactor2D Interactor) CreateWorld(
        params Interactable2D[] interactables
    )
    {
        var world = new Node2D();
        var interactor = WithShape(new Interactor2D(), 0f);
        world.AddChild(interactor);
        foreach (var interactable in interactables)
        {
            world.AddChild(interactable);
        }

        TreeRoot.AddChild(world);
        return (world, interactor);
    }

    [TestCase]
    public async Task Overlap_FocusesTheNearestInteractableAndTellsIt()
    {
        // Arrange
        var near = WithShape(new Interactable2D(), 10f);
        var far = WithShape(new Interactable2D(), 30f);
        Node? focusedBy = null;
        near.FocusEntered += interactor => focusedBy = interactor;

        // Act
        var (world, interactor) = CreateWorld(far, near);
        await TestWait.Until(() => interactor.Focused == near);

        // Assert
        interactor.Focused.ShouldBe(near);
        focusedBy.ShouldBe(interactor);

        world.Free();
    }

    [TestCase]
    public async Task Overlap_WhenTheInteractableIsDisabled_LosesFocus()
    {
        // Arrange
        var chest = WithShape(new Interactable2D(), 10f);
        var (world, interactor) = CreateWorld(chest);
        await TestWait.Until(() => interactor.Focused is not null);
        var exited = false;
        chest.FocusExited += _ => exited = true;
        Node? reported = chest;
        interactor.FocusChanged += focus => reported = focus;

        // Act
        chest.SetEnabled(false);
        await TestWait.Until(() => interactor.Focused is null);

        // Assert
        exited.ShouldBeTrue();
        reported.ShouldBeNull();

        world.Free();
    }

    [TestCase]
    public async Task Overlap_WhenTheFocusIsFreed_LosesFocus()
    {
        // Arrange
        var pickup = WithShape(new Interactable2D(), 10f);
        var (world, interactor) = CreateWorld(pickup);
        await TestWait.Until(() => interactor.Focused is not null);

        // Act
        pickup.QueueFree();
        await TestWait.Until(() => interactor.Focused is null);

        // Assert
        interactor.BeginInteract().ShouldBeFalse();

        world.Free();
    }

    [TestCase]
    public async Task BeginInteract_OnAPressInteractable_EmitsInteractedOnBothSides()
    {
        // Arrange
        var door = WithShape(new Interactable2D(), 10f);
        var (world, interactor) = CreateWorld(door);
        await TestWait.Until(() => interactor.Focused is not null);
        Node? usedBy = null;
        Node? used = null;
        door.Interacted += by => usedBy = by;
        interactor.Interacted += target => used = target;

        // Act
        var result = interactor.BeginInteract();

        // Assert
        result.ShouldBeTrue();
        usedBy.ShouldBe(interactor);
        used.ShouldBe(door);

        world.Free();
    }

    [TestCase]
    public async Task BeginInteract_OnAHoldInteractable_InteractsOnlyAfterTheHold()
    {
        // Arrange
        var lever = WithShape(new Interactable2D(), 10f)
            .With(Interactable2D.PropertyName.HoldDuration, 0.2);
        var (world, interactor) = CreateWorld(lever);
        await TestWait.Until(() => interactor.Focused is not null);
        var interactions = 0;
        lever.Interacted += _ => interactions++;

        // Act
        interactor.BeginInteract();
        var interactionsAtPress = interactions;
        await TestWait.Until(() => interactions > 0);

        // Assert
        interactionsAtPress.ShouldBe(0);
        interactions.ShouldBe(1);
        interactor.HoldProgress.ShouldBe(0f);

        world.Free();
    }

    [TestCase]
    public async Task UnhandledInput_PressAndReleaseOfTheAction_StartAndAbandonAHold()
    {
        // Arrange
        var lever = WithShape(new Interactable2D(), 10f)
            .With(Interactable2D.PropertyName.HoldDuration, 60.0);
        var (world, interactor) = CreateWorld(lever);
        await TestWait.Until(() => interactor.Focused is not null);
        var action = interactor.InteractAction;

        // Act
        interactor._UnhandledInput(new InputEventAction { Action = action, Pressed = true });
        await TestWait.Until(() => interactor.HoldProgress > 0f);
        interactor._UnhandledInput(new InputEventAction { Action = action, Pressed = false });

        // Assert
        interactor.HoldProgress.ShouldBe(0f);

        world.Free();
    }

    [TestCase]
    public void Interact_WhenDisabledOrCanInteractRefuses_ReturnsFalseAndEmitsNothing()
    {
        // Arrange
        var interactor = new Interactor2D();
        var disabled = new Interactable2D().With(Interactable2D.PropertyName.Enabled, false);
        var locked = new LockedDoor();
        var emitted = false;
        disabled.Interacted += _ => emitted = true;
        locked.Interacted += _ => emitted = true;

        // Act / Assert
        disabled.Interact(interactor).ShouldBeFalse();
        locked.Interact(interactor).ShouldBeFalse();
        emitted.ShouldBeFalse();

        interactor.Free();
        disabled.Free();
        locked.Free();
    }

    [TestCase]
    public async Task Overlap_WhenCanInteractRefuses_IsNotFocusedUntilItAccepts()
    {
        // Arrange
        var door = WithShape(new LockedDoor(), 10f);
        var (world, interactor) = CreateWorld(door);
        var frames = 0;
        await TestWait.Until(() => ++frames > 10);
        var focusedWhileLocked = interactor.Focused;

        // Act
        door.Locked = false;
        await TestWait.Until(() => interactor.Focused is not null);

        // Assert
        focusedWhileLocked.ShouldBeNull();
        interactor.Focused.ShouldBe(door);

        world.Free();
    }

    private partial class LockedDoor : Interactable2D
    {
        public bool Locked { get; set; } = true;

        public override bool CanInteract(Node interactor)
        {
            return !Locked;
        }
    }

    [TestCase]
    public void BeginInteract_WhenTheFocusWasFreed_ReturnsFalse()
    {
        // Arrange
        var interactor = new Node();
        var pickup = new Interactable2D();
        var tracker = new InteractionTracker(interactor);
        tracker.Update([(pickup, 0f)]);

        // Act
        pickup.Free();
        var began = tracker.Begin();

        // Assert
        tracker.Focused.ShouldBeNull();
        began.ShouldBeFalse();

        interactor.Free();
    }
}
