using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Ouranos.Foundry.Features.Camera.Types;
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

    // ---- Look-ahead easing and speed ----

    [TestCase]
    public void Process_WithoutLookAheadSmoothing_LeadsInFullAtOnce()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow
            .With(CameraFollow2D.PropertyName.LookAhead, new Vector2(0.5f, 0f))
            .With(CameraFollow2D.PropertyName.LookAheadSmoothing, 0f);
        TreeRoot.AddChild(root);

        // Act: one frame at 120 px/s.
        target.Position += new Vector2(2f, 0f);
        follow._Process(1.0 / 60.0);

        // Assert
        (camera.GlobalPosition.X - target.GlobalPosition.X).ShouldBe(60f, 0.01f);

        root.Free();
    }

    [TestCase]
    public void Process_WithLookAheadSpeed_LeadsAtThatSpeedThenHoldsAndComesBackTheSameWay()
    {
        // Arrange: a lead of 24 px at 80 px/s, moving one pixel a frame.
        var (root, target, camera, follow) = Create();
        follow
            .With(CameraFollow2D.PropertyName.LookAhead, new Vector2(0.3f, 0f))
            .With(CameraFollow2D.PropertyName.LookAheadSmoothing, 0f)
            .With(CameraFollow2D.PropertyName.LookAheadSpeed, 60f)
            .With(CameraFollow2D.PropertyName.PixelSnap, (int)CameraPixelSnap.On);
        TreeRoot.AddChild(root);
        var leads = new List<float>();

        // Act: walk for a second, then stand for one.
        for (var frame = 0; frame < 120; frame++)
        {
            if (frame < 60)
            {
                target.Position += new Vector2(80f / 60f, 0f);
            }

            follow._Process(1.0 / 60.0);
            leads.Add(Mathf.Round(camera.GlobalPosition.X - target.GlobalPosition.X));
        }

        // Assert
        leads.Take(24).ShouldBe(Enumerable.Range(1, 24).Select(lead => (float)lead));
        leads.Skip(24).Take(36).ShouldAllBe(lead => lead == 24f);
        leads.Skip(60).Take(24).ShouldBe(Enumerable.Range(0, 24).Select(lead => 23f - lead));
        leads.Skip(84).ShouldAllBe(lead => lead == 0f);

        root.Free();
    }

    [TestCase]
    public void Process_WithLookAheadSpeed_ShrugsOffAOneFrameSpike()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow
            .With(CameraFollow2D.PropertyName.LookAhead, new Vector2(0.3f, 0f))
            .With(CameraFollow2D.PropertyName.LookAheadSpeed, 60f);
        TreeRoot.AddChild(root);

        // Act: a dash of 200 px in one frame.
        target.Position += new Vector2(200f, 0f);
        follow._Process(1.0 / 60.0);

        // Assert
        (camera.GlobalPosition.X - target.GlobalPosition.X).ShouldBeInRange(0f, 1.01f);

        root.Free();
    }

    // ---- Pixel snap ----

    private static float LargestAxis(Vector2 vector)
    {
        return Mathf.Max(Mathf.Abs(vector.X), Mathf.Abs(vector.Y));
    }

    private static float DistanceFromWholePixels(Vector2 distance)
    {
        return LargestAxis(distance - distance.Round());
    }

    [TestCase(60)]
    [TestCase(144)]
    public void Process_WithPixelSnap_StaysWholePixelsFromAWalkingTargetWithoutFallingBehind(
        int framesPerSecond
    )
    {
        // Arrange: a smoothed, leading follow, and the same one unsnapped to compare with.
        var (root, target, camera, follow) = Create(smoothing: 0.1f);
        follow
            .With(CameraFollow2D.PropertyName.LookAhead, new Vector2(0.3f, 0f))
            .With(CameraFollow2D.PropertyName.PixelSnap, (int)CameraPixelSnap.On);
        var (plainRoot, plainTarget, plainCamera, plainFollow) = Create(smoothing: 0.1f);
        plainFollow
            .With(CameraFollow2D.PropertyName.LookAhead, new Vector2(0.3f, 0f))
            .With(CameraFollow2D.PropertyName.PixelSnap, (int)CameraPixelSnap.Off);
        TreeRoot.AddChild(root);
        TreeRoot.AddChild(plainRoot);
        var offWholePixels = 0f;
        var offThePlainFollow = 0f;

        // Act: walk at a steady, fractional speed for three seconds, then stand for two.
        var delta = 1.0 / framesPerSecond;
        for (var frame = 0; frame < framesPerSecond * 5; frame++)
        {
            if (frame < framesPerSecond * 3)
            {
                var step = new Vector2(73.7f, 21.3f) * (float)delta;
                target.Position += step;
                plainTarget.Position += step;
            }

            follow._Process(delta);
            plainFollow._Process(delta);
            offWholePixels = Mathf.Max(
                offWholePixels,
                DistanceFromWholePixels(camera.GlobalPosition - target.GlobalPosition)
            );
            offThePlainFollow = Mathf.Max(
                offThePlainFollow,
                LargestAxis(camera.GlobalPosition - plainCamera.GlobalPosition)
            );
        }

        // Assert: never more than the rounding away from where the plain follow is.
        offWholePixels.ShouldBeLessThan(0.01f);
        offThePlainFollow.ShouldBeLessThan(0.51f);
        camera.GlobalPosition.ShouldBe(target.GlobalPosition);

        root.Free();
        plainRoot.Free();
    }

    [TestCase]
    public void Process_WithPixelSnap_LeavesACameraAtRestInItsDeadZoneAlone()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow
            .With(CameraFollow2D.PropertyName.DeadZone, new Vector2(30f, 20f))
            .With(CameraFollow2D.PropertyName.PixelSnap, (int)CameraPixelSnap.On);
        TreeRoot.AddChild(root);
        var moved = false;

        // Act: wander about inside the dead zone.
        for (var frame = 0; frame < 60; frame++)
        {
            target.Position += new Vector2(0.37f, -0.21f);
            follow._Process(1.0 / 60.0);
            moved |= camera.GlobalPosition != new Vector2(500f, 300f);
        }

        // Assert
        moved.ShouldBeFalse();

        root.Free();
    }

    [TestCase]
    public void Process_WithPixelSnap_StaysInsideTheCameraLimits()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow.With(CameraFollow2D.PropertyName.PixelSnap, (int)CameraPixelSnap.On);
        TreeRoot.AddChild(root);
        var halfView = camera.GetViewportRect().Size / 2f;
        camera.LimitLeft = 0;
        camera.LimitTop = 0;
        camera.LimitRight = 4000;
        camera.LimitBottom = 3000;

        // Act: a fractional position just short of the right and bottom limits.
        target.Position = new Vector2(4000f - halfView.X - 0.4f, 3000f - halfView.Y - 0.4f);
        target.Position += new Vector2(0.3f, 0.3f);
        follow._Process(0.1);

        // Assert
        camera.GlobalPosition.X.ShouldBeLessThanOrEqualTo(4000f - halfView.X);
        camera.GlobalPosition.Y.ShouldBeLessThanOrEqualTo(3000f - halfView.Y);

        root.Free();
    }

    [TestCase]
    public void SnapToTarget_WithPixelSnap_RoundsAFractionalOffset()
    {
        // Arrange
        var (root, target, camera, follow) = Create();
        follow
            .With(CameraFollow2D.PropertyName.Offset, new Vector2(0.4f, -40.6f))
            .With(CameraFollow2D.PropertyName.PixelSnap, (int)CameraPixelSnap.On);
        target.Position = new Vector2(500.25f, 300.25f);

        // Act
        TreeRoot.AddChild(root);

        // Assert
        camera.GlobalPosition.ShouldBe(new Vector2(500.25f, 259.25f));

        root.Free();
    }

    [TestCase]
    public void Process_ByDefault_SnapsOnlyWhenTheViewportSnapsTransformsToPixels()
    {
        // Arrange
        var (root, target, camera, follow) = Create(smoothing: 0.1f);
        TreeRoot.AddChild(root);
        var viewport = root.GetViewport();
        var snapBefore = viewport.Snap2DTransformsToPixel;

        // Act
        viewport.Snap2DTransformsToPixel = false;
        target.Position += new Vector2(10.3f, 0f);
        follow._Process(1.0 / 60.0);
        var plain = camera.GlobalPosition - target.GlobalPosition;
        viewport.Snap2DTransformsToPixel = true;
        target.Position += new Vector2(10.3f, 0f);
        follow._Process(1.0 / 60.0);
        var snapped = camera.GlobalPosition - target.GlobalPosition;
        viewport.Snap2DTransformsToPixel = snapBefore;

        // Assert
        DistanceFromWholePixels(plain).ShouldBeGreaterThan(0.05f);
        DistanceFromWholePixels(snapped).ShouldBeLessThan(0.01f);

        root.Free();
    }
}
