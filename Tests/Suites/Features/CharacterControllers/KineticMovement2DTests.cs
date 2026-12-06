using System;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

[TestSuite]
[RequireGodotRuntime]
public class KineticMovement2DTests
{
    private static KineticMovement2D MakeProfile(
        float thrust = 600f,
        float mass = 1f,
        float friction = 0f,
        float maxSpeed = 0f
    )
    {
        return new KineticMovement2D()
            .With(KineticMovement2D.PropertyName.Thrust, thrust)
            .With(KineticMovement2D.PropertyName.Mass, mass)
            .With(KineticMovement2D.PropertyName.Friction, friction)
            .With(KineticMovement2D.PropertyName.MaxSpeed, maxSpeed);
    }

    [TestCase]
    public async Task Move_WithADirection_AcceleratesByThrustOverMass()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var light = world.AddController(MakeProfile(mass: 1f));
        var heavy = world.AddControllerAt(new Vector2(0f, 100f), MakeProfile(mass: 4f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        light.SetMoveDirection(Vector2.Right);
        heavy.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(light, 6);
        PhysicsTestWorld.Tick(heavy, 6);

        // Assert: 600 / mass px/s² for a tenth of a second.
        light.Velocity.X.ShouldBe(60f, 0.01f);
        heavy.Velocity.X.ShouldBe(15f, 0.01f);
        light.Position.X.ShouldBeGreaterThan(heavy.Position.X);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithoutFriction_KeepsItsMomentum()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        await PhysicsTestWorld.EnterPhysicsFrame();
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 6);

        // Act
        body.Stop();
        PhysicsTestWorld.Tick(body, 60);

        // Assert
        body.Velocity.X.ShouldBe(60f, 0.01f);
        body.Position.X.ShouldBeGreaterThan(60f);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithFriction_DecaysTheSameAtAnyTickRate()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var fine = world.AddController(MakeProfile(friction: 2f));
        var coarse = world.AddControllerAt(new Vector2(0f, 100f), MakeProfile(friction: 2f));
        await PhysicsTestWorld.EnterPhysicsFrame();
        fine.Velocity = new Vector2(100f, 0f);
        coarse.Velocity = new Vector2(100f, 0f);

        // Act: one second, in 60 steps and in 10.
        PhysicsTestWorld.Tick(fine, 60);
        for (var i = 0; i < 10; i++)
        {
            coarse._PhysicsProcess(0.1);
        }

        // Assert
        var expected = 100f * MathF.Exp(-2f);
        fine.Velocity.X.ShouldBe(expected, 0.01f);
        coarse.Velocity.X.ShouldBe(expected, 0.01f);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithMaxSpeed_NeverExceedsIt()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile(thrust: 6000f, maxSpeed: 150f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(new Vector2(1f, 1f).Normalized());
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        body.Velocity.Length().ShouldBe(150f, 0.01f);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithATargetAndNoDirection_ThrustsTowardIt()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.MoveTo(new Vector2(0f, -500f));
        PhysicsTestWorld.Tick(body);

        // Assert
        body.Velocity.X.ShouldBe(0f, 0.001f);
        body.Velocity.Y.ShouldBe(-10f, 0.01f);

        world.Free();
    }

    [TestCase(0f)]
    [TestCase(60f)]
    [TestCase(300f)]
    public async Task Move_IntoAWall_LosesTheVelocityIntoIt(float along)
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        world.AddWall(new Vector2(40f, 0f), new Vector2(10f, 400f));
        await PhysicsTestWorld.EnterPhysicsFrame();
        body.Velocity = new Vector2(300f, along);

        // Act
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        body.Position.X.ShouldBe(30f, 0.2f);
        body.Velocity.X.ShouldBe(0f, 0.01f);
        body.Velocity.Y.ShouldBe(along, 0.01f);

        world.Free();
    }

    [TestCase]
    public void ApplyExternalForce_IsDividedByMass()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile(mass: 4f));

        // Act
        body.ApplyExternalForce(new Vector2(400f, 0f));

        // Assert
        body.ExternalVelocity.ShouldBe(new Vector2(100f, 0f));

        world.Free();
    }
}
