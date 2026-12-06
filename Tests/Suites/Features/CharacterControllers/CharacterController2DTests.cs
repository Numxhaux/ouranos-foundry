using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Ouranos.Foundry.Features.CharacterControllers.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

[TestSuite]
[RequireGodotRuntime]
public class CharacterController2DTests
{
    private static RecordingProfile MakeProfile(string name, List<string>? log = null)
    {
        return new RecordingProfile { Name = name, Log = log };
    }

    private static List<string> LogProfileChanges(CharacterController2D body, List<string> log)
    {
        body.MovementProfileChanged += (previous, current) =>
            log.Add($"Changed({previous?.Name ?? "null"}→{current.Name})");
        return log;
    }

    // ---- Setup ----

    [TestCase]
    public void Ready_WithExportedProfile_StartsWithIt()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var first = MakeProfile("First");
        var second = MakeProfile("Second");
        var body = PhysicsTestWorld
            .CreateController(first, second)
            .With(CharacterController2D.PropertyName.Profile, second);

        // Act
        world.Add(body);

        // Assert
        body.CurrentProfile.ShouldBe(second);

        world.Free();
    }

    [TestCase]
    public void Ready_WithoutExportedProfile_StartsWithTheFirstProfileChild()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var log = new List<string>();
        var first = MakeProfile("First", log);

        // Act
        var body = world.AddController(new Node(), first, MakeProfile("Second", log));

        // Assert
        body.CurrentProfile.ShouldBe(first);
        log.ShouldBe(["Enter(First)"]);

        world.Free();
    }

    [TestCase]
    public async Task Ready_WithoutAnyProfile_MovesWithADefaultVectorMovement()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var input = new ScriptedInputHandler();
        var body = world.AddController(input);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        input.Steer(Vector2.Right);
        PhysicsTestWorld.Tick(body, 60);

        // Assert
        body.CurrentProfile.ShouldBeOfType<VectorMovement2D>();
        body.Position.X.ShouldBe(200f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Ready_EmitsMovementProfileChangedWithNoPreviousProfile()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = PhysicsTestWorld.CreateController(MakeProfile("First"));
        var log = LogProfileChanges(body, []);

        // Act
        world.Add(body);

        // Assert
        log.ShouldBe(["Changed(null→First)"]);

        world.Free();
    }

    [TestCase]
    public void Ready_WithoutExportedInputHandler_UsesTheFirstInputHandlerChild()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var input = new ScriptedInputHandler();

        // Act
        var body = world.AddController(MakeProfile("Profile"), input);

        // Assert
        body.InputHandler.ShouldBe(input);

        world.Free();
    }

    [TestCase]
    public void Ready_WithoutAnyInputHandler_HasNone()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");

        // Act
        var body = world.AddController(profile);
        PhysicsTestWorld.Tick(body);

        // Assert
        body.InputHandler.ShouldBeNull();
        profile.Inputs.ShouldBe([default]);

        world.Free();
    }

    // ---- Switching profiles ----

    [TestCase]
    public void SetMovementProfile_ExitsTheOldProfileThenEntersTheNewThenEmits()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var log = new List<string>();
        var second = MakeProfile("Second", log);
        var body = world.AddController(MakeProfile("First", log), second);
        LogProfileChanges(body, log);
        log.Clear();

        // Act
        var switched = body.SetMovementProfile(second);

        // Assert
        switched.ShouldBeTrue();
        body.CurrentProfile.ShouldBe(second);
        log.ShouldBe(["Exit(First)", "Enter(Second)", "Changed(First→Second)"]);

        world.Free();
    }

    [TestCase]
    public void SetMovementProfile_KeepsTheVelocity()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var second = MakeProfile("Second");
        var body = world.AddController(MakeProfile("First"), second);
        body.Velocity = new Vector2(120f, -40f);

        // Act
        body.SetMovementProfile(second);

        // Assert
        body.Velocity.ShouldBe(new Vector2(120f, -40f));

        world.Free();
    }

    [TestCase]
    public void SetMovementProfile_WhenNull_ReturnsFalse()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var first = MakeProfile("First");
        var body = world.AddController(first);

        // Act
        var switched = body.SetMovementProfile(null);

        // Assert
        switched.ShouldBeFalse();
        body.CurrentProfile.ShouldBe(first);

        world.Free();
    }

    [TestCase]
    public void SetMovementProfile_WhenAlreadyCurrent_ReturnsFalseAndEmitsNothing()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var log = new List<string>();
        var first = MakeProfile("First", log);
        var body = world.AddController(first);
        LogProfileChanges(body, log);
        log.Clear();

        // Act
        var switched = body.SetMovementProfile(first);

        // Assert
        switched.ShouldBeFalse();
        log.ShouldBeEmpty();

        world.Free();
    }

    [TestCase]
    public void SetMovementProfile_FromInsideEnter_IsQueuedUntilTheSwitchCompletes()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var log = new List<string>();
        var second = MakeProfile("Second", log);
        var third = MakeProfile("Third", log);
        var body = world.AddController(MakeProfile("First", log), second, third);
        LogProfileChanges(body, log);
        second.OnEnter = () => body.SetMovementProfile(third);
        log.Clear();

        // Act
        body.SetMovementProfile(second);

        // Assert
        body.CurrentProfile.ShouldBe(third);
        log.ShouldBe([
            "Exit(First)",
            "Enter(Second)",
            "Changed(First→Second)",
            "Exit(Second)",
            "Enter(Third)",
            "Changed(Second→Third)",
        ]);

        world.Free();
    }

    [TestCase]
    public void SetMovementProfile_BeforeReady_ChoosesTheStartingProfile()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var second = MakeProfile("Second");
        var body = PhysicsTestWorld.CreateController(MakeProfile("First"), second);

        // Act
        body.SetMovementProfile(second);
        world.Add(body);

        // Assert
        body.CurrentProfile.ShouldBe(second);

        world.Free();
    }

    // ---- Intent ----

    [TestCase]
    public void PhysicsProcess_HandsTheHandlersInputToTheProfile()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var input = new ScriptedInputHandler();
        var body = world.AddController(profile, input);
        input.Next = new MovementInput(Vector2.Left, null, JumpPressed: true, JumpHeld: true);

        // Act
        PhysicsTestWorld.Tick(body);

        // Assert
        profile.Inputs.ShouldBe([new MovementInput(Vector2.Left, null, true, true)]);

        world.Free();
    }

    [TestCase]
    public void PhysicsProcess_WhenTheHandlersDirectionIsTooLong_LimitsItToOne()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var input = new ScriptedInputHandler();
        var body = world.AddController(profile, input);
        input.Steer(new Vector2(3f, 4f));

        // Act
        PhysicsTestWorld.Tick(body);

        // Assert
        profile.Inputs[0].Direction.Length().ShouldBe(1f, 0.0001f);

        world.Free();
    }

    [TestCase]
    public void SetMoveDirection_IsUsedWhileTheHandlerGivesNoDirection()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var input = new ScriptedInputHandler();
        var body = world.AddController(profile, input);
        body.SetMoveDirection(Vector2.Up);

        // Act
        PhysicsTestWorld.Tick(body);
        input.Steer(Vector2.Right);
        PhysicsTestWorld.Tick(body);
        input.Steer(Vector2.Zero);
        PhysicsTestWorld.Tick(body);

        // Assert
        profile
            .Inputs.ConvertAll(i => i.Direction)
            .ShouldBe([Vector2.Up, Vector2.Right, Vector2.Up]);

        world.Free();
    }

    [TestCase]
    public void LockInput_SilencesTheHandlerButNotScriptedMovement()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var input = new ScriptedInputHandler();
        var body = world.AddController(profile, input);
        input.Next = new MovementInput(Vector2.Right, new Vector2(50f, 50f), true, true);
        body.SetMoveDirection(Vector2.Down);

        // Act
        body.LockInput(true);
        var locked = body.IsInputLocked;
        PhysicsTestWorld.Tick(body);
        body.LockInput(false);
        PhysicsTestWorld.Tick(body);

        // Assert
        locked.ShouldBeTrue();
        profile.Inputs[0].ShouldBe(new MovementInput(Vector2.Down));
        profile.Inputs[1].Direction.ShouldBe(Vector2.Right);
        body.IsInputLocked.ShouldBeFalse();

        world.Free();
    }

    [TestCase]
    public void LockInput_StillReadsTheHandler_SoStalePressesDoNotFireOnUnlock()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var input = new ScriptedInputHandler();
        var body = world.AddController(MakeProfile("Profile"), input);

        // Act
        body.LockInput(true);
        PhysicsTestWorld.Tick(body, 3);

        // Assert
        input.Reads.ShouldBe(3);

        world.Free();
    }

    [TestCase]
    public void Jump_RequestsAJumpForOneTick()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var body = world.AddController(profile);

        // Act
        body.Jump();
        PhysicsTestWorld.Tick(body, 2);

        // Assert
        profile.Inputs.ConvertAll(i => i.JumpPressed).ShouldBe([true, false]);

        world.Free();
    }

    // ---- Targets ----

    [TestCase]
    public async Task MoveTo_WalksToTheTargetAndEmitsTargetReachedOnce()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController();
        var reached = 0;
        body.TargetReached += () => reached++;
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.MoveTo(new Vector2(60f, 80f));
        var targetWhileMoving = body.MoveTarget;
        PhysicsTestWorld.Tick(body, 60);

        // Assert
        targetWhileMoving.ShouldBe(new Vector2(60f, 80f));
        body.MoveTarget.ShouldBeNull();
        reached.ShouldBe(1);
        body.Position.DistanceTo(new Vector2(60f, 80f)).ShouldBeLessThanOrEqualTo(4f);
        body.ActualVelocity.ShouldBe(Vector2.Zero);

        world.Free();
    }

    [TestCase]
    public void MoveTo_PassesTheTargetToTheProfileUntilStopped()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var body = world.AddController(profile);
        body.SetMoveDirection(Vector2.Up);

        // Act
        body.MoveTo(new Vector2(500f, 0f));
        PhysicsTestWorld.Tick(body);
        body.Stop();
        PhysicsTestWorld.Tick(body);

        // Assert
        profile.Inputs.ShouldBe([new MovementInput(Vector2.Zero, new Vector2(500f, 0f)), default]);
        body.MoveTarget.ShouldBeNull();

        world.Free();
    }

    [TestCase]
    public void SetMoveDirection_ReplacesTheTarget()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile("Profile"));
        body.MoveTo(new Vector2(500f, 0f));

        // Act
        body.SetMoveDirection(Vector2.Left);

        // Assert
        body.MoveTarget.ShouldBeNull();

        world.Free();
    }

    [TestCase]
    public void PhysicsProcess_WhenTheHandlerGivesATarget_MakesItTheMoveTarget()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var input = new ScriptedInputHandler();
        var body = world.AddController(profile, input);

        // Act
        input.Next = new MovementInput(Vector2.Zero, new Vector2(300f, 0f));
        PhysicsTestWorld.Tick(body);
        input.Next = default;
        PhysicsTestWorld.Tick(body);

        // Assert
        body.MoveTarget.ShouldBe(new Vector2(300f, 0f));
        profile.Inputs[1].Target.ShouldBe(new Vector2(300f, 0f));

        world.Free();
    }

    [TestCase]
    public void PhysicsProcess_WhenTheHandlerSteers_ClearsTheTarget()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Profile");
        var input = new ScriptedInputHandler();
        var body = world.AddController(profile, input);
        var reached = 0;
        body.TargetReached += () => reached++;
        body.MoveTo(new Vector2(300f, 0f));

        // Act
        input.Steer(Vector2.Down);
        PhysicsTestWorld.Tick(body);

        // Assert
        body.MoveTarget.ShouldBeNull();
        profile.Inputs.ShouldBe([new MovementInput(Vector2.Down)]);
        reached.ShouldBe(0);

        world.Free();
    }

    // ---- External forces ----

    [TestCase]
    public async Task ApplyExternalForce_MovesTheBodyAndDiesAwayByExternalDrag()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile("Still"));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.ApplyExternalForce(new Vector2(600f, 0f));
        PhysicsTestWorld.Tick(body);
        var afterOneTick = (body.Position, body.ExternalVelocity);
        PhysicsTestWorld.Tick(body, 29);

        // Assert: 600 px/s loses 1200 px/s² × 1/60 s = 20 px/s per tick.
        afterOneTick.Position.X.ShouldBe(10f, 0.01f);
        afterOneTick.ExternalVelocity.X.ShouldBe(580f, 0.01f);
        body.ExternalVelocity.ShouldBe(Vector2.Zero);
        body.Position.X.ShouldBe(155f, 0.1f);

        world.Free();
    }

    [TestCase]
    public void ApplyExternalForce_IsScaledByTheActiveProfile()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var profile = MakeProfile("Heavy");
        profile.Scale = 0.25f;
        var body = world.AddController(profile);

        // Act
        body.ApplyExternalForce(new Vector2(400f, 0f));

        // Assert
        body.ExternalVelocity.ShouldBe(new Vector2(100f, 0f));

        world.Free();
    }

    [TestCase]
    public async Task ApplyExternalForce_IntoAWall_SlidesAlongIt()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile("Still"));
        world.AddWall(new Vector2(20f, 0f), new Vector2(10f, 400f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.ApplyExternalForce(new Vector2(600f, 600f));
        PhysicsTestWorld.Tick(body, 30);

        // Assert: stopped by the wall's face at x = 15, but still pushed down along it.
        body.Position.X.ShouldBe(10f, 0.2f);
        body.Position.Y.ShouldBe(155f, 1f);

        world.Free();
    }

    [TestCase]
    public async Task SetMovementProfile_ToOneThatIgnoresForces_DropsTheExternalVelocity()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var immovable = MakeProfile("Immovable");
        immovable.Scale = 0f;
        var body = world.AddController(MakeProfile("Still"), immovable);
        await PhysicsTestWorld.EnterPhysicsFrame();
        body.ApplyExternalForce(new Vector2(600f, 0f));

        // Act
        body.SetMovementProfile(immovable);
        PhysicsTestWorld.Tick(body);

        // Assert
        body.ExternalVelocity.ShouldBe(Vector2.Zero);
        body.Position.ShouldBe(Vector2.Zero);

        world.Free();
    }

    // ---- Velocity ----

    [TestCase]
    public async Task VelocityChanged_IsEmittedOnlyWhenTheMeasuredVelocityChanges()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController();
        var velocities = new List<Vector2>();
        body.VelocityChanged += velocities.Add;
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 30);
        var whileMoving = body.ActualVelocity;
        body.Stop();
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        whileMoving.X.ShouldBe(200f, 0.1f);
        velocities.Count.ShouldBe(2);
        velocities[0].X.ShouldBe(200f, 0.1f);
        velocities[1].ShouldBe(Vector2.Zero);

        world.Free();
    }

    [TestCase]
    public async Task ActualVelocity_WhenBlockedByAWall_IsZeroWhateverTheProfileWants()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController();
        world.AddWall(new Vector2(20f, 0f), new Vector2(10f, 400f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        body.Position.X.ShouldBe(10f, 0.2f);
        body.ActualVelocity.Length().ShouldBeLessThan(0.5f);

        world.Free();
    }
}
