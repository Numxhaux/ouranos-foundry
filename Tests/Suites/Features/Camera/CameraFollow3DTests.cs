using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public partial class CameraFollow3DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    // A target at the origin and, beside it, a camera above and behind with a locked-on follow.
    private static (Node3D root, Node3D target, Camera3D camera, CameraFollow3D follow) Create()
    {
        var root = new Node3D();
        var target = new Node3D();
        var camera = new Camera3D
        {
            Position = new Vector3(0f, 8f, 6f),
            RotationDegrees = new Vector3(-50f, 0f, 0f),
        };
        var follow = new CameraFollow3D()
            .With(CameraFollow3D.PropertyName.Target, target)
            .With(CameraFollow3D.PropertyName.Smoothing, 0f);
        root.AddChild(target);
        root.AddChild(camera);
        camera.AddChild(follow);
        return (root, target, camera, follow);
    }

    [TestCase]
    public void Process_KeepsTheOffsetTheSceneGaveTheCamera_WithoutTurningIt()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        TreeRoot.AddChild(root);
        var rotation = camera.GlobalRotation;

        // Act
        target.Position = new Vector3(10f, 0f, -4f);
        target.RotateY(1f);
        follow._Process(0.1);

        // Assert
        follow.Offset.ShouldBe(new Vector3(0f, 8f, 6f));
        camera.GlobalPosition.ShouldBe(new Vector3(10f, 8f, 2f));
        camera.GlobalRotation.ShouldBe(rotation);

        root.Free();
    }

    [TestCase]
    public void Ready_WithoutTarget_FollowsTheCamerasParentWithoutTurningWithIt()
    {
        // Arrange
        var player = new Node3D();
        var camera = new Camera3D { Position = new Vector3(0f, 2f, 5f) };
        var follow = new CameraFollow3D().With(CameraFollow3D.PropertyName.Smoothing, 0f);
        player.AddChild(camera);
        camera.AddChild(follow);
        TreeRoot.AddChild(player);

        // Act
        player.Position = new Vector3(3f, 0f, 0f);
        player.RotateY(Mathf.Pi);
        follow._Process(0.1);

        // Assert
        follow.Target.ShouldBe(player);
        camera.GlobalPosition.DistanceTo(new Vector3(3f, 2f, 5f)).ShouldBeLessThan(0.001f);
        camera.GlobalRotation.Length().ShouldBeLessThan(0.001f);

        player.Free();
    }

    [TestCase]
    public void Ready_WithOffset_StartsAtThatOffset()
    {
        // Arrange
        var (root, _, camera, follow) = Create();
        follow.With(CameraFollow3D.PropertyName.Offset, new Vector3(0f, 12f, 0f));

        // Act
        TreeRoot.AddChild(root);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector3(0f, 12f, 0f));

        root.Free();
    }

    [TestCase]
    public void Process_WithDeadZone_MovesOnlyOnceTheTargetLeavesIt()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow.With(CameraFollow3D.PropertyName.DeadZone, new Vector3(2f, 100f, 2f));
        TreeRoot.AddChild(root);

        // Act
        target.Position = new Vector3(1.5f, 3f, 0f);
        follow._Process(0.1);
        var inside = camera.GlobalPosition;
        target.Position = new Vector3(5f, 3f, 0f);
        follow._Process(0.1);

        // Assert
        inside.ShouldBe(new Vector3(0f, 8f, 6f));
        camera.GlobalPosition.ShouldBe(new Vector3(3f, 8f, 6f));

        root.Free();
    }

    [TestCase]
    public void Process_WithLookAhead_LeadsAMovingTarget()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow.With(CameraFollow3D.PropertyName.LookAhead, 0.5f);
        TreeRoot.AddChild(root);

        // Act: 6 m/s along X for three seconds.
        for (var i = 0; i < 180; i++)
        {
            target.Position += new Vector3(0.1f, 0f, 0f);
            follow._Process(1.0 / 60.0);
        }

        // Assert
        var lead = camera.GlobalPosition - follow.Offset - target.GlobalPosition;
        lead.X.ShouldBe(3f, 0.05f);
        lead.Z.ShouldBe(0f, 0.001f);

        root.Free();
    }

    [TestCase]
    public void Process_WithLookAheadSpeed_LeadsAtThatSpeedThenHolds()
    {
        // Arrange: a lead of 3 m at 6 m/s, moving 2 m a second.
        var (root, target, camera, follow) = Create();
        follow
            .With(CameraFollow3D.PropertyName.LookAhead, 0.5f)
            .With(CameraFollow3D.PropertyName.LookAheadSmoothing, 0f)
            .With(CameraFollow3D.PropertyName.LookAheadSpeed, 2f);
        TreeRoot.AddChild(root);

        // Act
        for (var i = 0; i < 60; i++)
        {
            target.Position += new Vector3(0.1f, 0f, 0f);
            follow._Process(1.0 / 60.0);
        }

        var afterASecond = camera.GlobalPosition.X - target.GlobalPosition.X;
        for (var i = 0; i < 60; i++)
        {
            target.Position += new Vector3(0.1f, 0f, 0f);
            follow._Process(1.0 / 60.0);
        }

        // Assert
        afterASecond.ShouldBe(2f, 0.01f);
        (camera.GlobalPosition.X - target.GlobalPosition.X).ShouldBe(3f, 0.01f);

        root.Free();
    }
}
