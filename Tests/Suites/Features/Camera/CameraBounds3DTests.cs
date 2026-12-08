using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public partial class CameraBounds3DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    [TestCase]
    public void Process_ClampsTheCameraPositionToTheBounds()
    {
        // Arrange
        var camera = new Camera3D();
        var bounds = new CameraBounds3D().With(
            CameraBounds3D.PropertyName.Bounds,
            new Aabb(new Vector3(-10f, 0f, -10f), new Vector3(20f, 50f, 20f))
        );
        camera.AddChild(bounds);
        TreeRoot.AddChild(camera);

        // Act
        camera.GlobalPosition = new Vector3(14f, 8f, -30f);
        bounds._Process(0.016);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector3(10f, 8f, -10f));

        camera.Free();
    }

    [TestCase]
    public void Process_AfterAFollow_StopsTheFollowAtTheBounds()
    {
        // Arrange
        var root = new Node3D();
        var target = new Node3D();
        var camera = new Camera3D { Position = new Vector3(0f, 8f, 6f) };
        var follow = new CameraFollow3D()
            .With(CameraFollow3D.PropertyName.Target, target)
            .With(CameraFollow3D.PropertyName.Smoothing, 0f);
        var bounds = new CameraBounds3D();
        root.AddChild(target);
        root.AddChild(camera);
        camera.AddChild(bounds);
        camera.AddChild(follow);
        TreeRoot.AddChild(root);
        bounds.SetBounds(new Aabb(new Vector3(-5f, 0f, -5f), new Vector3(10f, 20f, 20f)));

        // Act
        target.Position = new Vector3(50f, 0f, 0f);
        follow._Process(0.016);
        bounds._Process(0.016);

        // Assert
        bounds.ProcessPriority.ShouldBeGreaterThan(follow.ProcessPriority);
        camera.GlobalPosition.ShouldBe(new Vector3(5f, 8f, 6f));

        root.Free();
    }

    [TestCase]
    public void Process_WithoutBounds_LeavesTheCameraAlone()
    {
        // Arrange
        var camera = new Camera3D();
        var bounds = new CameraBounds3D();
        camera.AddChild(bounds);
        TreeRoot.AddChild(camera);

        // Act
        camera.GlobalPosition = new Vector3(999f, 999f, 999f);
        bounds._Process(0.016);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector3(999f, 999f, 999f));

        camera.Free();
    }
}
