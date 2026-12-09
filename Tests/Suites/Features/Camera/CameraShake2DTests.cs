using System.Collections.Generic;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Ouranos.Foundry.Features.Camera.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public partial class CameraShake2DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    private static (Camera2D camera, CameraShake2D shake) Create(long seed = 0)
    {
        var camera = new Camera2D { Offset = new Vector2(0f, -40f), IgnoreRotation = false };
        var shake = new CameraShake2D().With(CameraShake2D.PropertyName.Seed, seed);
        camera.AddChild(shake);
        TreeRoot.AddChild(camera);
        return (camera, shake);
    }

    private static List<Vector2> RecordOffsets(Camera2D camera, CameraShake2D shake, int frames)
    {
        var offsets = new List<Vector2>();
        for (var i = 0; i < frames; i++)
        {
            shake._Process(1.0 / 60.0);
            offsets.Add(camera.Offset);
        }

        return offsets;
    }

    [TestCase]
    public void AddTrauma_AccumulatesUpToOne()
    {
        // Arrange
        var (camera, shake) = Create();

        // Act
        shake.AddTrauma(0.4f);
        var afterOne = shake.Trauma;
        shake.AddTrauma(0.9f);

        // Assert
        afterOne.ShouldBe(0.4f);
        shake.Trauma.ShouldBe(1f);

        camera.Free();
    }

    [TestCase]
    public void Process_DecaysTraumaLinearly()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.With(CameraShake2D.PropertyName.Decay, 2f);
        shake.AddTrauma(1f);

        // Act
        shake._Process(0.25);

        // Assert
        shake.Trauma.ShouldBe(0.5f, 0.0001f);

        camera.Free();
    }

    [TestCase]
    public void Process_WithTrauma_ShakesAroundTheCamerasOwnOffsetWithinMaxOffset()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.With(CameraShake2D.PropertyName.Decay, 0f);
        shake.AddTrauma(1f);

        // Act
        var offsets = RecordOffsets(camera, shake, 120);

        // Assert
        offsets.ShouldContain(offset => offset.DistanceTo(new Vector2(0f, -40f)) > 2f);
        offsets.ShouldAllBe(offset =>
            Mathf.Abs(offset.X) <= 16f && Mathf.Abs(offset.Y + 40f) <= 12f
        );
        camera.Rotation.ShouldNotBe(0f);

        camera.Free();
    }

    [TestCase]
    public void Process_WithPixelSnap_ShakesInWholePixels()
    {
        // Arrange
        var (camera, shake) = Create();
        shake
            .With(CameraShake2D.PropertyName.Decay, 0f)
            .With(CameraShake2D.PropertyName.PixelSnap, (int)CameraPixelSnap.On);
        shake.AddTrauma(1f);

        // Act
        var offsets = RecordOffsets(camera, shake, 120);

        // Assert
        offsets.ShouldContain(offset => offset.DistanceTo(new Vector2(0f, -40f)) > 2f);
        offsets.ShouldAllBe(offset => offset == offset.Round());

        camera.Free();
    }

    [TestCase]
    public void Process_WhenTraumaRunsOut_RestoresTheCameraAndStopsProcessing()
    {
        // Arrange
        var (camera, shake) = Create();
        var idleBefore = shake.IsProcessing();
        shake.AddTrauma(0.5f);
        var shaking = shake.IsProcessing();

        // Act
        RecordOffsets(camera, shake, 60);

        // Assert
        idleBefore.ShouldBeFalse();
        shaking.ShouldBeTrue();
        shake.Trauma.ShouldBe(0f);
        camera.Offset.DistanceTo(new Vector2(0f, -40f)).ShouldBeLessThan(0.001f);
        camera.Rotation.ShouldBe(0f, 0.0001f);
        shake.IsProcessing().ShouldBeFalse();

        camera.Free();
    }

    [TestCase]
    public void Process_KeepsChangesOthersMakeToTheOffset()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.AddTrauma(0.5f);
        shake._Process(1.0 / 60.0);

        // Act
        camera.Offset += new Vector2(100f, 0f);
        RecordOffsets(camera, shake, 60);

        // Assert
        camera.Offset.DistanceTo(new Vector2(100f, -40f)).ShouldBeLessThan(0.001f);

        camera.Free();
    }

    [TestCase]
    public void Process_WithIgnoreRotation_LeavesRotationAlone()
    {
        // Arrange
        var (camera, shake) = Create();
        camera.IgnoreRotation = true;
        shake.AddTrauma(1f);

        // Act
        RecordOffsets(camera, shake, 10);

        // Assert
        camera.Rotation.ShouldBe(0f);

        camera.Free();
    }

    [TestCase]
    public void Process_SameSeed_GivesTheSameShake_AndAnotherSeedADifferentOne()
    {
        // Arrange
        var (cameraA, shakeA) = Create(seed: 7);
        var (cameraB, shakeB) = Create(seed: 7);
        var (cameraC, shakeC) = Create(seed: 8);
        shakeA.AddTrauma(1f);
        shakeB.AddTrauma(1f);
        shakeC.AddTrauma(1f);

        // Act
        var a = RecordOffsets(cameraA, shakeA, 30);
        var b = RecordOffsets(cameraB, shakeB, 30);
        var c = RecordOffsets(cameraC, shakeC, 30);

        // Assert
        a.ShouldBe(b);
        a.ShouldNotBe(c);

        cameraA.Free();
        cameraB.Free();
        cameraC.Free();
    }

    [TestCase]
    public void ExitTree_MidShake_TakesItsOffsetBackOut()
    {
        // Arrange
        var (camera, shake) = Create();
        shake.AddTrauma(1f);
        RecordOffsets(camera, shake, 10);

        // Act
        shake.Free();

        // Assert
        camera.Offset.DistanceTo(new Vector2(0f, -40f)).ShouldBeLessThan(0.001f);

        camera.Free();
    }
}
