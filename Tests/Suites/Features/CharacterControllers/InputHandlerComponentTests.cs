using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

[TestSuite]
[RequireGodotRuntime]
public class InputHandlerComponentTests
{
    private static readonly string[] DefaultActions =
    [
        "ui_left",
        "ui_right",
        "ui_up",
        "ui_down",
        "ui_accept",
    ];

    // Input is global: leave nothing pressed for the next test.
    private static void ReleaseAll()
    {
        foreach (var action in DefaultActions)
        {
            Input.ActionRelease(action);
        }
    }

    private static InputEventMouseButton Click(MouseButton button, Vector2 position)
    {
        return new InputEventMouseButton
        {
            ButtonIndex = button,
            Pressed = true,
            Position = position,
        };
    }

    [TestCase]
    public void Read_WithNothingPressed_IsEmpty()
    {
        // Arrange
        var handler = new InputHandlerComponent();

        // Act
        var input = handler.Read();

        // Assert
        input.ShouldBe(default);

        handler.Free();
    }

    [TestCase]
    public void Read_WithMoveActionsPressed_GivesANormalizedDirection()
    {
        // Arrange
        var handler = new InputHandlerComponent();

        // Act
        Input.ActionPress("ui_left");
        var left = handler.Read();
        Input.ActionPress("ui_down");
        var diagonal = handler.Read();
        ReleaseAll();
        var released = handler.Read();

        // Assert
        left.Direction.ShouldBe(Vector2.Left);
        diagonal.Direction.X.ShouldBeLessThan(0f);
        diagonal.Direction.Y.ShouldBeGreaterThan(0f);
        diagonal.Direction.Length().ShouldBe(1f, 0.0001f);
        released.Direction.ShouldBe(Vector2.Zero);

        handler.Free();
    }

    [TestCase]
    public void Read_WithAStickBelowTheDeadzone_GivesNoDirection()
    {
        // Arrange
        var handler = new InputHandlerComponent().With(
            InputHandlerComponent.PropertyName.Deadzone,
            0.3f
        );

        // Act
        Input.ActionPress("ui_right", 0.25f);
        var below = handler.Read();
        Input.ActionPress("ui_right", 0.8f);
        var above = handler.Read();
        ReleaseAll();

        // Assert
        below.Direction.ShouldBe(Vector2.Zero);
        above.Direction.X.ShouldBeGreaterThan(0f);

        handler.Free();
    }

    [TestCase]
    public void Read_WithJumpPressed_ReportsThePressAndTheHold()
    {
        // Arrange
        var handler = new InputHandlerComponent();

        // Act
        Input.ActionPress("ui_accept");
        var pressed = handler.Read();
        ReleaseAll();
        var released = handler.Read();

        // Assert
        pressed.JumpPressed.ShouldBeTrue();
        pressed.JumpHeld.ShouldBeTrue();
        released.JumpHeld.ShouldBeFalse();

        handler.Free();
    }

    [TestCase]
    public void Read_WithCustomActions_ReadsThose()
    {
        // Arrange
        InputMap.AddAction("test_strafe_right");
        var handler = new InputHandlerComponent().With(
            InputHandlerComponent.PropertyName.RightAction,
            "test_strafe_right"
        );

        // Act
        Input.ActionPress("ui_right");
        var builtIn = handler.Read();
        Input.ActionPress("test_strafe_right");
        var custom = handler.Read();

        // Assert
        builtIn.Direction.ShouldBe(Vector2.Zero);
        custom.Direction.ShouldBe(Vector2.Right);

        Input.ActionRelease("test_strafe_right");
        InputMap.EraseAction("test_strafe_right");
        ReleaseAll();
        handler.Free();
    }

    [TestCase]
    public void Read_WithEmptyActionNames_IgnoresThoseInputs()
    {
        // Arrange
        var handler = new InputHandlerComponent()
            .With(InputHandlerComponent.PropertyName.LeftAction, "")
            .With(InputHandlerComponent.PropertyName.JumpAction, "");

        // Act
        Input.ActionPress("ui_left");
        Input.ActionPress("ui_accept");
        var disabled = handler.Read();
        Input.ActionPress("ui_down");
        var down = handler.Read();
        ReleaseAll();

        // Assert
        disabled.ShouldBe(default);
        down.Direction.ShouldBe(Vector2.Down);

        handler.Free();
    }

    [TestCase]
    public void Read_WithAnUnknownAction_IgnoresItAndKeepsWorking()
    {
        // Arrange
        var handler = new InputHandlerComponent()
            .With(InputHandlerComponent.PropertyName.UpAction, "no_such_action")
            .With(InputHandlerComponent.PropertyName.JumpAction, "no_such_jump");

        // Act
        Input.ActionPress("ui_right");
        var first = handler.Read();
        var second = handler.Read();
        ReleaseAll();

        // Assert
        first.ShouldBe(second);
        first.Direction.ShouldBe(Vector2.Right);
        first.JumpPressed.ShouldBeFalse();

        handler.Free();
    }

    [TestCase]
    public void SetTarget_IsReportedByTheNextReadOnly()
    {
        // Arrange
        var handler = new InputHandlerComponent();

        // Act
        handler.SetTarget(new Vector2(120f, 80f));
        var first = handler.Read();
        var second = handler.Read();

        // Assert
        first.Target.ShouldBe(new Vector2(120f, 80f));
        second.Target.ShouldBeNull();

        handler.Free();
    }

    [TestCase]
    public void UnhandledInput_WithAClickOfTheTargetButton_TargetsTheClickedPosition()
    {
        // Arrange
        var handler = new InputHandlerComponent();

        // Act
        handler._UnhandledInput(Click(MouseButton.Left, new Vector2(300f, 200f)));
        var clicked = handler.Read();
        var afterwards = handler.Read();

        // Assert: the button isn't really held, so the target lasts one read.
        clicked.Target.ShouldBe(new Vector2(300f, 200f));
        afterwards.Target.ShouldBeNull();

        handler.Free();
    }

    [TestCase]
    public void UnhandledInput_UnderACamera_ConvertsTheClickToWorldSpace()
    {
        // Arrange
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var handler = new InputHandlerComponent();
        root.AddChild(handler);
        var canvasTransform = root.CanvasTransform;
        root.CanvasTransform = new Transform2D(0f, new Vector2(-1000f, -500f));

        // Act
        handler._UnhandledInput(Click(MouseButton.Left, new Vector2(300f, 200f)));
        var input = handler.Read();

        // Assert
        input.Target.ShouldBe(new Vector2(1300f, 700f));

        root.CanvasTransform = canvasTransform;
        handler.Free();
    }

    [TestCase]
    public void UnhandledInput_WithAnotherButtonOrTargetingDisabled_IsIgnored()
    {
        // Arrange
        var handler = new InputHandlerComponent();
        var disabled = new InputHandlerComponent().With(
            InputHandlerComponent.PropertyName.TargetButton,
            (int)MouseButton.None
        );

        // Act
        handler._UnhandledInput(Click(MouseButton.Right, new Vector2(300f, 200f)));
        disabled._UnhandledInput(Click(MouseButton.Left, new Vector2(300f, 200f)));

        // Assert
        handler.Read().Target.ShouldBeNull();
        disabled.Read().Target.ShouldBeNull();

        handler.Free();
        disabled.Free();
    }

    [TestCase]
    public void Read_WhileTypingInATextField_IgnoresActionsButKeepsTheTarget()
    {
        // Arrange
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var handler = new InputHandlerComponent();
        var line = new LineEdit();
        root.AddChild(handler);
        root.AddChild(line);
        line.Edit();
        Input.ActionPress("ui_left");
        Input.ActionPress("ui_accept");

        // Act
        handler.SetTarget(new Vector2(30, 40));
        var typing = handler.Read();
        line.Unedit();
        var after = handler.Read();
        ReleaseAll();

        // Assert
        typing.Direction.ShouldBe(Vector2.Zero);
        typing.JumpPressed.ShouldBeFalse();
        typing.JumpHeld.ShouldBeFalse();
        typing.Target.ShouldBe(new Vector2(30, 40));
        after.Direction.ShouldBe(Vector2.Left);
        after.JumpHeld.ShouldBeTrue();

        handler.Free();
        line.Free();
    }

    [TestCase]
    public void Read_WhileTypingWithIgnoreActionsWhileTypingOff_StillReadsActions()
    {
        // Arrange
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var handler = new InputHandlerComponent().With(
            InputHandlerComponent.PropertyName.IgnoreActionsWhileTyping,
            false
        );
        var line = new LineEdit();
        root.AddChild(handler);
        root.AddChild(line);
        line.Edit();
        Input.ActionPress("ui_left");

        // Act
        var typing = line.IsEditing();
        var input = handler.Read();
        ReleaseAll();

        // Assert
        typing.ShouldBeTrue();
        input.Direction.ShouldBe(Vector2.Left);

        handler.Free();
        line.Free();
    }
}
