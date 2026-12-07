using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

[TestSuite]
[RequireGodotRuntime]
public class RailMovement2DTests
{
    // A straight 300 px track, heading right along y = 100 unless told otherwise.
    private static (CharacterController2D body, RailMovement2D rail) CreateRider(
        PhysicsTestWorld world,
        Vector2? from = null,
        Vector2? to = null,
        Vector2 start = default
    )
    {
        var curve = new Curve2D();
        curve.AddPoint(from ?? new Vector2(0f, 100f));
        curve.AddPoint(to ?? new Vector2(300f, 100f));
        var path = world.Add(new Path2D { Curve = curve });

        var rail = new RailMovement2D().With(RailMovement2D.PropertyName.Path, path);
        var body = PhysicsTestWorld.CreateController(rail);
        body.Position = start;
        return (body, rail);
    }

    [TestCase]
    public void Enter_PutsTheBodyOnThePointOfThePathClosestToIt()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world, start: new Vector2(120f, 160f));

        // Act
        world.Add(body);

        // Assert
        rail.Progress.ShouldBe(120d, 0.5d);
        body.Position.X.ShouldBe(120f, 0.5f);
        body.Position.Y.ShouldBe(100f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Move_TravelsAlongThePathAtSpeed()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        world.Add(body);

        // Act
        PhysicsTestWorld.Tick(body, 60);

        // Assert
        rail.Progress.ShouldBe(150d, 0.01d);
        body.Position.X.ShouldBe(150f, 0.01f);
        body.Position.Y.ShouldBe(100f, 0.01f);
        body.ActualVelocity.X.ShouldBe(150f, 0.1f);

        world.Free();
    }

    [TestCase]
    public void Move_WithInputAcrossTheTrack_MovesSidewaysUpToMaxOffset()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, _) = CreateRider(world);
        world.Add(body);

        // Act
        body.SetMoveDirection(Vector2.Down);
        PhysicsTestWorld.Tick(body, 6);
        var afterSixTicks = body.Position;
        PhysicsTestWorld.Tick(body, 30);

        // Assert: 200 px/s for a tenth of a second, then clamped at 48 px.
        afterSixTicks.Y.ShouldBe(120f, 0.01f);
        body.Position.Y.ShouldBe(148f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Move_OnAVerticalTrack_StillMovesTowardTheSideThatIsPushed()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, _) = CreateRider(world, new Vector2(0f, 0f), new Vector2(0f, 300f));
        world.Add(body);

        // Act
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 6);

        // Assert
        body.Position.X.ShouldBe(20f, 0.01f);
        body.Position.Y.ShouldBe(15f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Move_WithMaxOffsetZero_StaysOnTheTrack()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        rail.With(RailMovement2D.PropertyName.MaxOffset, 0f);
        world.Add(body);

        // Act
        body.SetMoveDirection(Vector2.Up);
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        body.Position.Y.ShouldBe(100f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Move_WithInputSpeed_AddsInputAlongTheTrack()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        rail.With(RailMovement2D.PropertyName.Speed, 0f)
            .With(RailMovement2D.PropertyName.InputSpeed, 120f);
        world.Add(body);

        // Act
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 60);
        var forward = rail.Progress;
        body.SetMoveDirection(Vector2.Left);
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        forward.ShouldBe(120d, 0.01d);
        rail.Progress.ShouldBe(60d, 0.01d);
        body.Position.Y.ShouldBe(100f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Move_AtTheEndOfThePath_StopsAndEmitsPathCompletedOnce()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        var completed = 0;
        rail.PathCompleted += () => completed++;
        world.Add(body);

        // Act
        PhysicsTestWorld.Tick(body, 119);
        var completedJustBeforeTheEnd = completed;
        PhysicsTestWorld.Tick(body, 30);

        // Assert
        completedJustBeforeTheEnd.ShouldBe(0);
        completed.ShouldBe(1);
        rail.Progress.ShouldBe(300d, 0.01d);
        body.Position.X.ShouldBe(300f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void Move_WhenLooping_WrapsAroundWithoutCompleting()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        rail.With(RailMovement2D.PropertyName.Loop, true);
        var completed = 0;
        rail.PathCompleted += () => completed++;
        world.Add(body);

        // Act
        PhysicsTestWorld.Tick(body, 140);

        // Assert: 350 px along a 300 px loop.
        completed.ShouldBe(0);
        rail.Progress.ShouldBe(50d, 0.01d);
        body.Position.X.ShouldBe(50f, 0.01f);

        world.Free();
    }

    [TestCase]
    public void SetProgress_ClampsToThePathOrWrapsWhenLooping()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        world.Add(body);

        // Act
        rail.SetProgress(120);
        var set = rail.Progress;
        rail.SetProgress(900);
        var clamped = rail.Progress;
        rail.With(RailMovement2D.PropertyName.Loop, true);
        rail.SetProgress(-50);

        // Assert
        set.ShouldBe(120d);
        clamped.ShouldBe(300d, 0.001d);
        rail.Progress.ShouldBe(250d, 0.001d);

        world.Free();
    }

    [TestCase]
    public void Move_WithoutAPath_DoesNothing()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var body = world.AddControllerAt(new Vector2(30f, 40f), new RailMovement2D());

        // Act
        body.SetMoveDirection(Vector2.Right);
        PhysicsTestWorld.Tick(body, 10);

        // Assert
        body.Position.ShouldBe(new Vector2(30f, 40f));

        world.Free();
    }

    [TestCase]
    public async Task ApplyExternalForce_IsIgnored()
    {
        // Arrange
        var world = new PhysicsTestWorld();
        var (body, rail) = CreateRider(world);
        rail.With(RailMovement2D.PropertyName.Speed, 0f);
        world.Add(body);
        await PhysicsTestWorld.EnterPhysicsFrame();

        // Act
        body.ApplyExternalForce(new Vector2(0f, 900f));
        PhysicsTestWorld.Tick(body, 10);

        // Assert
        body.ExternalVelocity.ShouldBe(Vector2.Zero);
        body.Position.ShouldBe(new Vector2(0f, 100f));

        world.Free();
    }
}
