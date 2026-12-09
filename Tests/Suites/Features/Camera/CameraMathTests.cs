using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
public class CameraMathTests
{
    [TestCase]
    public void DecayTrauma_OverTime_FallsLinearlyAndStopsAtZero()
    {
        // Act
        var afterQuarterSecond = CameraMath.DecayTrauma(1f, decayPerSecond: 2f, delta: 0.25f);
        var afterTwoSeconds = CameraMath.DecayTrauma(1f, decayPerSecond: 2f, delta: 2f);

        // Assert
        afterQuarterSecond.ShouldBe(0.5f, 0.0001f);
        afterTwoSeconds.ShouldBe(0f);
    }

    [TestCase]
    public void ShakeAmount_IsTraumaSquared_ClampedToOne()
    {
        // Assert
        CameraMath.ShakeAmount(0f).ShouldBe(0f);
        CameraMath.ShakeAmount(0.5f).ShouldBe(0.25f, 0.0001f);
        CameraMath.ShakeAmount(3f).ShouldBe(1f);
        CameraMath.ShakeAmount(-1f).ShouldBe(0f);
    }

    [TestCase]
    public void SmoothingWeight_CoversHalfPerHalfLife_WhateverTheFrameRate()
    {
        // Act
        var oneStep = CameraMath.SmoothingWeight(halfLife: 0.2f, delta: 0.2f);
        var remainingAfterFourSteps = 1f;
        for (var i = 0; i < 4; i++)
        {
            remainingAfterFourSteps *= 1f - CameraMath.SmoothingWeight(0.2f, 0.05f);
        }

        // Assert
        oneStep.ShouldBe(0.5f, 0.0001f);
        remainingAfterFourSteps.ShouldBe(0.5f, 0.0001f);
    }

    [TestCase]
    public void SmoothingWeight_WithoutHalfLife_IsInstant()
    {
        // Assert
        CameraMath.SmoothingWeight(0f, 0.016f).ShouldBe(1f);
    }

    [TestCase]
    public void DeadZoneShift_InsideTheZone_IsZero()
    {
        // Assert
        CameraMath.DeadZoneShift(10f, 16f).ShouldBe(0f);
        CameraMath.DeadZoneShift(-16f, 16f).ShouldBe(0f);
    }

    [TestCase]
    public void DeadZoneShift_OutsideTheZone_IsTheDistancePastItsEdge()
    {
        // Assert
        CameraMath.DeadZoneShift(20f, 16f).ShouldBe(4f);
        CameraMath.DeadZoneShift(-20f, 16f).ShouldBe(-4f);
        CameraMath.DeadZoneShift(5f, 0f).ShouldBe(5f);
        CameraMath
            .DeadZoneShift(new Vector2(20f, 3f), new Vector2(16f, 8f))
            .ShouldBe(new Vector2(4f, 0f));
        CameraMath
            .DeadZoneShift(new Vector3(1f, -9f, 20f), new Vector3(2f, 4f, 0f))
            .ShouldBe(new Vector3(0f, -5f, 20f));
    }

    [TestCase]
    public void ClampViewCentre_KeepsTheWholeViewInsideTheRange()
    {
        // Assert
        CameraMath.ClampViewCentre(0f, min: 0f, max: 1000f, halfView: 160f).ShouldBe(160f);
        CameraMath.ClampViewCentre(500f, min: 0f, max: 1000f, halfView: 160f).ShouldBe(500f);
        CameraMath.ClampViewCentre(990f, min: 0f, max: 1000f, halfView: 160f).ShouldBe(840f);
    }

    [TestCase]
    public void ClampViewCentre_WhenTheViewIsLargerThanTheRange_CentresOnIt()
    {
        // Assert
        CameraMath.ClampViewCentre(0f, min: 100f, max: 300f, halfView: 160f).ShouldBe(200f);
    }

    [TestCase]
    public void SnapToPixelsFrom_IsTheNearestPlaceWholePixelsFromTheAnchor()
    {
        // Assert
        CameraMath.SnapToPixelsFrom(10.4f, anchor: 3.25f).ShouldBe(10.25f);
        CameraMath.SnapToPixelsFrom(10.9f, anchor: 3.25f).ShouldBe(11.25f);
        CameraMath.SnapToPixelsFrom(-10.9f, anchor: 3.25f).ShouldBe(-10.75f);
        CameraMath.SnapToPixelsFrom(3.25f, anchor: 3.25f).ShouldBe(3.25f);
        CameraMath
            .SnapToPixelsFrom(new Vector2(10.4f, -2.1f), new Vector2(0.5f, 0.25f))
            .ShouldBe(new Vector2(10.5f, -1.75f));
    }
}
