using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public partial class CameraShake3DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    private static readonly Quaternion Rest = Quaternion.FromEuler(new Vector3(-0.4f, 1f, 0f));

    private static (Camera3D camera, CameraShake3D shake) Create()
    {
        var camera = new Camera3D { Rotation = new Vector3(-0.4f, 1f, 0f) };
        var shake = new CameraShake3D();
        camera.AddChild(shake);
        TreeRoot.AddChild(camera);
        return (camera, shake);
    }

    [TestCase]
    public void Process_WithTrauma_ShakesOffsetsAndRotationWithinTheirMaximums()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.With(CameraShake3D.PropertyName.Decay, 0f);
        shake.AddTrauma(1f);
        var moved = false;

        // Act / Assert
        for (var i = 0; i < 120; i++)
        {
            shake._Process(1.0 / 60.0);
            Mathf.Abs(camera.HOffset).ShouldBeLessThanOrEqualTo(0.2f);
            Mathf.Abs(camera.VOffset).ShouldBeLessThanOrEqualTo(0.15f);
            var turned = camera.Quaternion.AngleTo(Rest);
            turned.ShouldBeLessThanOrEqualTo(Mathf.DegToRad(2f) * Mathf.Sqrt(3f) + 0.0001f);
            moved |= Mathf.Abs(camera.HOffset) > 0.02f && turned > 0.002f;
        }

        moved.ShouldBeTrue();

        camera.Free();
    }

    [TestCase]
    public void Process_WhenTraumaRunsOut_RestoresTheCameraAndStopsProcessing()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.AddTrauma(0.5f);

        // Act
        for (var i = 0; i < 60; i++)
        {
            shake._Process(1.0 / 60.0);
        }

        // Assert
        shake.Trauma.ShouldBe(0f);
        camera.HOffset.ShouldBe(0f, 0.0001f);
        camera.VOffset.ShouldBe(0f, 0.0001f);
        camera.Quaternion.AngleTo(Rest).ShouldBeLessThan(0.001f);
        shake.IsProcessing().ShouldBeFalse();

        camera.Free();
    }

    [TestCase]
    public void Process_OnACameraLookingStraightDown_RestoresIt()
    {
        // Arrange
        var (camera, shake) = Create();
        camera.RotationDegrees = new Vector3(-90f, 30f, 0f);
        var rest = camera.Quaternion;
        shake.AddTrauma(1f);

        // Act
        for (var i = 0; i < 120; i++)
        {
            shake._Process(1.0 / 60.0);
        }

        // Assert
        shake.Trauma.ShouldBe(0f);
        camera.Quaternion.AngleTo(rest).ShouldBeLessThan(0.001f);

        camera.Free();
    }

    [TestCase]
    public void Process_KeepsTurnsOthersMakeWhileShaking()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.AddTrauma(0.5f);

        // Act: a mouse-look turns the camera a little every frame.
        for (var i = 0; i < 60; i++)
        {
            camera.Rotation += new Vector3(0f, 0.01f, 0f);
            shake._Process(1.0 / 60.0);
        }

        // Assert
        camera
            .Quaternion.AngleTo(Quaternion.FromEuler(new Vector3(-0.4f, 1.6f, 0f)))
            .ShouldBeLessThan(0.001f);

        camera.Free();
    }
}
