using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Ouranos.Foundry.Features.CharacterControllers.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

/// <summary>
/// A 10 px body over a floor whose surface is at y = 5, so the body stands at y = 0.
/// Gravity is the project default of 980 px/s² unless a test sets it.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class PlatformerMovement2DTests
{
    private const float Gravity = 980f;
    private const float Step = (float)PhysicsTestWorld.Step;

    private sealed record Rig(
        PhysicsTestWorld World,
        CharacterController2D Body,
        PlatformerMovement2D Platformer,
        ScriptedInputHandler Input,
        List<string> Log
    );

    private static Rig Create(
        float startHeight = 0f,
        float floorWidth = 2000f,
        Action<PlatformerMovement2D>? configure = null
    )
    {
        var world = new PhysicsTestWorld();
        world.AddWall(new Vector2(0f, 10f), new Vector2(floorWidth, 10f));

        var platformer = new PlatformerMovement2D();
        configure?.Invoke(platformer);
        var log = new List<string>();
        platformer.Jumped += inAir => log.Add(inAir ? "AirJump" : "Jump");
        platformer.Landed += () => log.Add("Landed");

        var input = new ScriptedInputHandler();
        var body = world.AddControllerAt(new Vector2(0f, -startHeight), platformer, input);
        return new Rig(world, body, platformer, input, log);
    }

    // The first ticks find the floor.
    private static void Settle(Rig rig)
    {
        PhysicsTestWorld.Tick(rig.Body, 2);
        rig.Platformer.IsGrounded.ShouldBeTrue();
    }

    private static void PressJump(Rig rig, bool hold = false)
    {
        rig.Input.Next = new MovementInput(Vector2.Zero, null, JumpPressed: true, JumpHeld: true);
        PhysicsTestWorld.Tick(rig.Body);
        rig.Input.Next = new MovementInput(Vector2.Zero, null, JumpHeld: hold);
    }

    // How far above its starting point the body gets over the next ticks.
    private static float MeasureRise(Rig rig, int ticks = 90)
    {
        var start = rig.Body.Position.Y;
        var highest = start;
        for (var i = 0; i < ticks; i++)
        {
            PhysicsTestWorld.Tick(rig.Body);
            highest = Mathf.Min(highest, rig.Body.Position.Y);
        }

        return start - highest;
    }

    // ---- Gravity and the floor ----

    [TestCase]
    public async Task Move_InTheAir_FallsWithGravityThatIsHeavierOnTheWayDown()
    {
        // Arrange
        var rig = Create(startHeight: 500f, configure: p =>
            p.With(PlatformerMovement2D.PropertyName.Gravity, 600f)
                .With(PlatformerMovement2D.PropertyName.FallGravityScale, 2f)
                .With(PlatformerMovement2D.PropertyName.MaxFallSpeed, 100f)
        );
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        PhysicsTestWorld.Tick(rig.Body);
        var first = rig.Body.Velocity.Y;
        PhysicsTestWorld.Tick(rig.Body);
        var second = rig.Body.Velocity.Y;
        PhysicsTestWorld.Tick(rig.Body, 30);

        // Assert: 600 px/s² from rest, then twice that once it is falling, up to the cap.
        first.ShouldBe(10f, 0.01f);
        second.ShouldBe(30f, 0.01f);
        rig.Body.Velocity.Y.ShouldBe(100f, 0.01f);
        rig.Platformer.IsGrounded.ShouldBeFalse();

        rig.World.Free();
    }

    [TestCase]
    public async Task Move_WithGravityZero_UsesTheProjectsDefaultGravity()
    {
        // Arrange
        var rig = Create(startHeight: 500f);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        PhysicsTestWorld.Tick(rig.Body);

        // Assert
        rig.Body.Velocity.Y.ShouldBe(Gravity * Step, 0.01f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Move_FallingOntoTheFloor_LandsOnce()
    {
        // Arrange
        var rig = Create(startHeight: 40f);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        PhysicsTestWorld.Tick(rig.Body, 60);

        // Assert
        rig.Platformer.IsGrounded.ShouldBeTrue();
        rig.Log.ShouldBe(["Landed"]);
        rig.Body.Position.Y.ShouldBe(0f, 0.1f);
        rig.Body.Velocity.Y.ShouldBe(0f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Move_StartingOnTheFloor_IsGroundedWithoutLanding()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        PhysicsTestWorld.Tick(rig.Body, 10);

        // Assert
        rig.Platformer.IsGrounded.ShouldBeTrue();
        rig.Platformer.CanJump.ShouldBeTrue();
        rig.Log.ShouldBeEmpty();
        rig.Body.Position.Y.ShouldBe(0f, 0.1f);

        rig.World.Free();
    }

    // ---- Running ----

    [TestCase]
    public async Task Move_OnTheFloor_AcceleratesToSpeedAndDeceleratesToAStop()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        rig.Input.Steer(Vector2.Right);
        PhysicsTestWorld.Tick(rig.Body, 3);
        var accelerating = rig.Body.Velocity.X;
        PhysicsTestWorld.Tick(rig.Body, 30);
        var running = rig.Body.Velocity.X;
        rig.Input.Steer(Vector2.Zero);
        PhysicsTestWorld.Tick(rig.Body, 3);
        var braking = rig.Body.Velocity.X;
        PhysicsTestWorld.Tick(rig.Body, 10);

        // Assert: 1600 px/s² up, 2000 px/s² down.
        accelerating.ShouldBe(80f, 0.01f);
        running.ShouldBe(200f, 0.01f);
        braking.ShouldBe(100f, 0.01f);
        rig.Body.Velocity.X.ShouldBe(0f);
        rig.Body.Position.X.ShouldBeGreaterThan(100f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Move_InTheAir_SteersByAirControl()
    {
        // Arrange
        var rig = Create(startHeight: 500f);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        rig.Input.Steer(Vector2.Left);
        PhysicsTestWorld.Tick(rig.Body, 5);

        // Assert: 60% of 1600 px/s².
        rig.Body.Velocity.X.ShouldBe(-80f, 0.01f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Move_WithAVerticalDirection_OnlySteersHorizontally()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        rig.Input.Steer(Vector2.Up);
        PhysicsTestWorld.Tick(rig.Body, 10);

        // Assert
        rig.Body.Position.X.ShouldBe(0f);
        rig.Body.Position.Y.ShouldBe(0f, 0.1f);
        rig.Platformer.IsGrounded.ShouldBeTrue();

        rig.World.Free();
    }

    [TestCase]
    public async Task Move_IntoAWall_StopsAgainstIt()
    {
        // Arrange
        var rig = Create();
        rig.World.AddWall(new Vector2(40f, -20f), new Vector2(10f, 100f));
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        rig.Input.Steer(Vector2.Right);
        PhysicsTestWorld.Tick(rig.Body, 60);

        // Assert
        rig.Body.Position.X.ShouldBe(30f, 0.2f);
        rig.Body.Velocity.X.ShouldBe(0f, 0.01f);

        rig.World.Free();
    }

    [TestCase]
    public async Task MoveTo_RunsUntilLevelWithTheTarget()
    {
        // Arrange
        var rig = Create();
        var reached = 0;
        rig.Body.TargetReached += () => reached++;
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act: the target is out of reach above, which doesn't matter.
        rig.Body.MoveTo(new Vector2(-120f, -300f));
        PhysicsTestWorld.Tick(rig.Body, 120);

        // Assert
        reached.ShouldBe(1);
        rig.Body.Position.X.ShouldBe(-120f, 12f);
        rig.Body.Position.Y.ShouldBe(0f, 0.1f);
        rig.Body.Velocity.X.ShouldBe(0f);

        rig.World.Free();
    }

    // ---- Jumping ----

    [TestCase]
    public async Task Jump_FromTheFloor_RisesToJumpHeightAndLandsAgain()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        rig.Body.Jump();
        var rise = MeasureRise(rig);

        // Assert: stepped integration peaks a few pixels under the exact 72.
        rise.ShouldBeInRange(67f, 72f);
        rig.Log.ShouldBe(["Jump", "Landed"]);
        rig.Platformer.IsGrounded.ShouldBeTrue();

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_WhileJumpStaysHeld_IsNotCutShort()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        PressJump(rig, hold: true);
        var rise = MeasureRise(rig);

        // Assert
        rise.ShouldBeInRange(60f, 72f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_WhenJumpIsReleasedWhileRising_CutsTheUpwardVelocityOnce()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);
        PressJump(rig, hold: true);
        PhysicsTestWorld.Tick(rig.Body, 2);
        var held = rig.Body.Velocity.Y;

        // Act
        rig.Input.Next = default;
        PhysicsTestWorld.Tick(rig.Body);
        var released = rig.Body.Velocity.Y;
        PhysicsTestWorld.Tick(rig.Body);

        // Assert: halved on release, then only gravity again.
        released.ShouldBe((held + Gravity * Step) * 0.5f, 0.01f);
        rig.Body.Velocity.Y.ShouldBe(released + Gravity * Step, 0.01f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_WithJumpCutoffOne_AlwaysJumpsTheFullHeight()
    {
        // Arrange
        var rig = Create(configure: p => p.With(PlatformerMovement2D.PropertyName.JumpCutoff, 1f));
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act: a tap.
        PressJump(rig);
        var rise = MeasureRise(rig);

        // Assert
        rise.ShouldBeInRange(60f, 72f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_OnATap_IsAShortHop()
    {
        // Arrange
        var rig = Create();
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        PressJump(rig);
        var rise = MeasureRise(rig);

        // Assert
        rise.ShouldBeInRange(10f, 30f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_InTheAirWithoutAirJumps_IsIgnored()
    {
        // Arrange
        var rig = Create(startHeight: 500f);
        await PhysicsTestWorld.EnterPhysicsFrame();
        PhysicsTestWorld.Tick(rig.Body, 10);

        // Act
        var couldJump = rig.Platformer.CanJump;
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body);

        // Assert
        couldJump.ShouldBeFalse();
        rig.Log.ShouldBeEmpty();
        rig.Body.Velocity.Y.ShouldBeGreaterThan(0f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_JustAfterLeavingALedge_StillJumpsWithinCoyoteTime()
    {
        // Arrange: a 20 px wide floor.
        var rig = Create(floorWidth: 20f, configure: p =>
            p.With(PlatformerMovement2D.PropertyName.AirJumps, 1)
        );
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);
        rig.Body.Position += new Vector2(100f, 0f);
        PhysicsTestWorld.Tick(rig.Body, 3);
        var grounded = rig.Platformer.IsGrounded;

        // Act
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body);

        // Assert: a ground jump, which leaves the air jump unused.
        grounded.ShouldBeFalse();
        rig.Log.ShouldBe(["Jump"]);
        rig.Platformer.AirJumpsLeft.ShouldBe(1);
        rig.Body.Velocity.Y.ShouldBeLessThan(0f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_AfterCoyoteTimeHasPassed_IsIgnored()
    {
        // Arrange
        var rig = Create(floorWidth: 20f);
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);
        rig.Body.Position += new Vector2(100f, 0f);
        PhysicsTestWorld.Tick(rig.Body, 10);

        // Act
        var couldJump = rig.Platformer.CanJump;
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body);

        // Assert
        couldJump.ShouldBeFalse();
        rig.Log.ShouldBeEmpty();

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_PressedJustBeforeLanding_IsBufferedUntilTheFloor()
    {
        // Arrange
        var rig = Create(startHeight: 1f);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body);
        var jumpedInTheAir = rig.Log.Count > 0;
        PhysicsTestWorld.Tick(rig.Body, 8);

        // Assert
        jumpedInTheAir.ShouldBeFalse();
        rig.Log.ShouldBe(["Landed", "Jump"]);
        rig.Body.Velocity.Y.ShouldBeLessThan(0f);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_PressedLongBeforeLanding_IsForgotten()
    {
        // Arrange
        var rig = Create(startHeight: 60f);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body, 60);

        // Assert
        rig.Log.ShouldBe(["Landed"]);

        rig.World.Free();
    }

    [TestCase]
    public async Task Jump_WithAirJumps_JumpsAgainInTheAirUntilTheyRunOut()
    {
        // Arrange
        var rig = Create(configure: p => p.With(PlatformerMovement2D.PropertyName.AirJumps, 1));
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);

        // Act
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body, 10);
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body, 10);
        var leftAfterAirJump = rig.Platformer.AirJumpsLeft;
        var canJumpAfterAirJump = rig.Platformer.CanJump;
        rig.Body.Jump();
        PhysicsTestWorld.Tick(rig.Body, 120);

        // Assert
        leftAfterAirJump.ShouldBe(0);
        canJumpAfterAirJump.ShouldBeFalse();
        rig.Log.ShouldBe(["Jump", "AirJump", "Landed"]);
        rig.Platformer.AirJumpsLeft.ShouldBe(1);

        rig.World.Free();
    }

    [TestCase]
    public async Task JumpOnTheProfile_JumpsNowWhateverTheStateScaledByStrength()
    {
        // Arrange
        var rig = Create(startHeight: 500f, configure: p =>
            p.With(PlatformerMovement2D.PropertyName.AirJumps, 1)
        );
        await PhysicsTestWorld.EnterPhysicsFrame();
        PhysicsTestWorld.Tick(rig.Body, 10);

        // Act
        rig.Platformer.Jump(2f);

        // Assert: the velocity that rises 2 × 72 px, without using up the air jump.
        rig.Body.Velocity.Y.ShouldBe(-MathF.Sqrt(2f * Gravity * 144f), 0.01f);
        rig.Log.ShouldBe(["AirJump"]);
        rig.Platformer.AirJumpsLeft.ShouldBe(1);

        rig.World.Free();
    }

    [TestCase]
    public async Task JumpOnTheProfile_WhenItIsNotTheActiveProfile_DoesNothing()
    {
        // Arrange
        var rig = Create();
        var other = new RecordingProfile();
        rig.Body.AddChild(other);
        await PhysicsTestWorld.EnterPhysicsFrame();
        Settle(rig);
        rig.Body.SetMovementProfile(other);

        // Act
        rig.Platformer.Jump();

        // Assert
        rig.Body.Velocity.Y.ShouldBe(0f);
        rig.Log.ShouldBeEmpty();

        rig.World.Free();
    }
}
