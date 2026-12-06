using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

[TestSuite]
[RequireGodotRuntime]
public class VectorMovement2DTests
{
    private static VectorMovement2D MakeProfile(
        float speed = 200f,
        float acceleration = 0f,
        float deceleration = 0f
    )
    {
        return new VectorMovement2D()
            .With(VectorMovement2D.PropertyName.Speed, speed)
            .With(VectorMovement2D.PropertyName.Acceleration, acceleration)
            .With(VectorMovement2D.PropertyName.Deceleration, deceleration);
    }

    [TestCase]
    public async Task Move_WithADirection_MovesAtSpeed()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile(speed: 120f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(Vector2.Down);
        PhysicsTestWorld.Tick(body, 60);

        // Assert
        body.Velocity.ShouldBe(new Vector2(0f, 120f));
        body.Position.X.ShouldBe(0f);
        body.Position.Y.ShouldBe(120f, 0.01f);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithAPartialDirection_ScalesTheSpeed()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(new Vector2(0.5f, 0f));
        PhysicsTestWorld.Tick(body);

        // Assert
        body.Velocity.ShouldBe(new Vector2(100f, 0f));

        world.Free();
    }

    [TestCase]
    public async Task Move_WithoutSmoothing_StopsInstantly()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        await PhysicsTestWorld.EnterPhysicsFrame();
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 5);

        // Act
        body.Stop();
        PhysicsTestWorld.Tick(body);

        // Assert
        body.Velocity.ShouldBe(Vector2.Zero);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithAcceleration_RampsUpToSpeed()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile(acceleration: 600f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 10);
        var afterTenTicks = body.Velocity;
        PhysicsTestWorld.Tick(body, 30);

        // Assert: 600 px/s² gains 10 px/s per tick.
        afterTenTicks.X.ShouldBe(100f, 0.01f);
        body.Velocity.X.ShouldBe(200f, 0.01f);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithDeceleration_SlowsToAStop()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile(deceleration: 1200f));
        await PhysicsTestWorld.EnterPhysicsFrame();
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body);

        // Act
        body.Stop();
        PhysicsTestWorld.Tick(body, 5);
        var afterFiveTicks = body.Velocity;
        PhysicsTestWorld.Tick(body, 5);

        // Assert: 1200 px/s² loses 20 px/s per tick.
        afterFiveTicks.X.ShouldBe(100f, 0.01f);
        body.Velocity.ShouldBe(Vector2.Zero);

        world.Free();
    }

    [TestCase]
    public async Task Move_WithATargetAndNoDirection_HeadsForTheTarget()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.MoveTo(new Vector2(-300f, 400f));
        PhysicsTestWorld.Tick(body);

        // Assert
        body.Velocity.X.ShouldBe(-120f, 0.01f);
        body.Velocity.Y.ShouldBe(160f, 0.01f);

        world.Free();
    }

    [TestCase]
    public async Task Move_TowardATargetAtHighSpeed_DoesNotOvershoot()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile(speed: 5000f));
        var reached = 0;
        body.TargetReached += () => reached++;
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.MoveTo(new Vector2(100f, 0f));
        PhysicsTestWorld.Tick(body);
        var afterOneTick = body.Position;
        PhysicsTestWorld.Tick(body, 3);

        // Assert
        afterOneTick.X.ShouldBe(5000f / 60f, 0.01f);
        body.Position.X.ShouldBe(100f, 0.01f);
        reached.ShouldBe(1);

        world.Free();
    }

    [TestCase]
    public async Task Move_IntoAWall_StopsAgainstIt()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddController(MakeProfile());
        world.AddWall(new Vector2(40f, 0f), new Vector2(10f, 400f));
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.SetMoveDirection(new Vector2(1f, 1f).Normalized());
        PhysicsTestWorld.Tick(body, 60);

        // Assert: held at the wall's face (x = 35 minus half the body), sliding down along it.
        body.Position.X.ShouldBe(30f, 0.2f);
        body.Position.Y.ShouldBeGreaterThan(100f);

        world.Free();
    }
}
