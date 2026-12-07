using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public partial class CameraFollow2DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    // A target and, beside it, a camera with a follow that is locked on unless smoothed.
    private static (Node2D root, Node2D target, Camera2D camera, CameraFollow2D follow) Create(
        float smoothing = 0f
    )
    {
        var root = new Node2D();
        var target = new Node2D { Position = new Vector2(500f, 300f) };
        var camera = new Camera2D();
        var follow = new CameraFollow2D()
            .With(CameraFollow2D.PropertyName.Target, target)
            .With(CameraFollow2D.PropertyName.Smoothing, smoothing);
        root.AddChild(target);
        root.AddChild(camera);
        camera.AddChild(follow);
        return (root, target, camera, follow);
    }

    [TestCase]
    public void Ready_WithTarget_StartsOnTheTargetPlusOffset()
    {
        // Arrange
        var (root, _, camera, follow) = Create();
        follow.With(CameraFollow2D.PropertyName.Offset, new Vector2(0f, -40f));

        // Act
        TreeRoot.AddChild(root);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector2(500f, 260f));

        root.Free();
    }

    [TestCase]
    public void Ready_WithoutTarget_FollowsTheCamerasParentFromWhereItWasPlaced()
    {
        // Arrange
        var player = new Node2D { Position = new Vector2(100f, 100f) };
        var camera = new Camera2D { Position = new Vector2(0f, -40f) };
        var follow = new CameraFollow2D().With(CameraFollow2D.PropertyName.Smoothing, 0f);
        player.AddChild(camera);
        camera.AddChild(follow);
        TreeRoot.AddChild(player);

        // Act
        player.Position = new Vector2(200f, 100f);
        var carriedByParent = camera.GlobalPosition;
        follow._Process(0.1);

        // Assert
        follow.Target.ShouldBe(player);
        carriedByParent.ShouldBe(new Vector2(100f, 60f));
        camera.GlobalPosition.ShouldBe(new Vector2(200f, 60f));

        player.Free();
    }

    [TestCase]
    public void Process_WithSmoothing_CoversHalfTheDistanceEveryHalfLife()
    {
        // Arrange
        var (root, target, camera, follow) = Create(smoothing: 0.2f);
        TreeRoot.AddChild(root);

        // Act
        target.Position += new Vector2(100f, 0f);
        follow._Process(0.2);
        var afterOneHalfLife = camera.GlobalPosition.X;
        follow._Process(0.1);
        follow._Process(0.1);

        // Assert
        afterOneHalfLife.ShouldBe(550f, 0.01f);
        camera.GlobalPosition.X.ShouldBe(575f, 0.01f);

        root.Free();
    }

    [TestCase]
    public void Process_WithDeadZone_MovesOnlyOnceTheTargetLeavesIt()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow.With(CameraFollow2D.PropertyName.DeadZone, new Vector2(30f, 20f));
        TreeRoot.AddChild(root);

        // Act
        target.Position += new Vector2(25f, -20f);
        follow._Process(0.1);
        var inside = camera.GlobalPosition;
        target.Position += new Vector2(15f, 0f);
        follow._Process(0.1);

        // Assert
        inside.ShouldBe(new Vector2(500f, 300f));
        camera.GlobalPosition.ShouldBe(new Vector2(510f, 300f));

        root.Free();
    }

    [TestCase]
    public void Process_WithLookAhead_LeadsAMovingTargetAndSettlesWhenItStops()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow.With(CameraFollow2D.PropertyName.LookAhead, new Vector2(0.5f, 0f));
        TreeRoot.AddChild(root);

        // Act: 100 px/s to the right and 100 px/s down for three seconds, then stand still.
        for (var i = 0; i < 180; i++)
        {
            target.Position += new Vector2(100f, 100f) / 60f;
            follow._Process(1.0 / 60.0);
        }

        var lead = camera.GlobalPosition - target.GlobalPosition;
        for (var i = 0; i < 180; i++)
        {
            follow._Process(1.0 / 60.0);
        }

        // Assert
        lead.X.ShouldBe(50f, 0.5f);
        lead.Y.ShouldBe(0f, 0.01f);
        camera.GlobalPosition.DistanceTo(target.GlobalPosition).ShouldBeLessThan(0.5f);

        root.Free();
    }

    [TestCase]
    public void Process_TargetBeyondTheCameraLimits_StopsWhereTheViewDoes()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        TreeRoot.AddChild(root);
        var halfView = camera.GetViewportRect().Size / 2f;
        camera.LimitLeft = 0;
        camera.LimitTop = 0;
        camera.LimitRight = 4000;
        camera.LimitBottom = 3000;

        // Act
        target.Position = new Vector2(-900f, 5000f);
        follow._Process(0.1);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector2(halfView.X, 3000f - halfView.Y));

        root.Free();
    }

    [TestCase]
    public void SetTarget_GlidesToTheNewTarget_AndSnapToTargetJumps()
    {
        // Arrange
        var (root, _, camera, follow) = Create(smoothing: 0.2f);
        var other = new Node2D { Position = new Vector2(900f, 300f) };
        root.AddChild(other);
        TreeRoot.AddChild(root);

        // Act
        follow.SetTarget(other);
        follow._Process(0.2);
        var gliding = camera.GlobalPosition;
        follow.SnapToTarget();

        // Assert
        gliding.X.ShouldBe(700f, 0.01f);
        camera.GlobalPosition.ShouldBe(new Vector2(900f, 300f));

        root.Free();
    }

    [TestCase]
    public void Process_AfterTheTargetIsFreed_LeavesTheCameraWhereItIs()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        TreeRoot.AddChild(root);

        // Act
        target.Free();
        follow._Process(0.1);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector2(500f, 300f));

        root.Free();
    }
}
