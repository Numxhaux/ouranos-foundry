using System.Collections.Generic;
using GdUnit4;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.Abilities.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Abilities;

[TestSuite]
[RequireGodotRuntime]
public class CooldownTests
{
    private static (Cooldown cooldown, List<string> log) CreateCooldown(
        double duration = 4,
        int maxCharges = 1,
        UpdateMode updateMode = UpdateMode.Manual
    )
    {
        var log = new List<string>();
        var cooldown = new Cooldown()
            .With(Cooldown.PropertyName.Duration, duration)
            .With(Cooldown.PropertyName.MaxCharges, maxCharges)
            .With(Cooldown.PropertyName.UpdateMode, (int)updateMode);
        cooldown.Started += () => log.Add("Started");
        cooldown.ChargeRestored += charges => log.Add($"ChargeRestored({charges})");
        cooldown.BecameReady += () => log.Add("BecameReady");
        return (cooldown, log);
    }

    [TestCase]
    public void Defaults_OneSecondSingleChargeAndReady()
    {
        // Act
        var cooldown = new Cooldown();

        // Assert
        cooldown.Duration.ShouldBe(1d);
        cooldown.MaxCharges.ShouldBe(1);
        cooldown.UpdateMode.ShouldBe(UpdateMode.Process);
        cooldown.IsReady.ShouldBeTrue();
        cooldown.Charges.ShouldBe(1);
        cooldown.Progress.ShouldBe(1d);
        cooldown.Start().ShouldBeTrue();
        cooldown.Remaining.ShouldBe(1d);

        cooldown.Free();
    }

    [TestCase]
    public void Exports_WhenSet_StartFull()
    {
        // Act
        var (cooldown, log) = CreateCooldown(duration: 2.5, maxCharges: 3);

        // Assert
        cooldown.Duration.ShouldBe(2.5d);
        cooldown.MaxCharges.ShouldBe(3);
        cooldown.Charges.ShouldBe(3);
        log.ShouldBeEmpty();

        cooldown.Free();
    }

    [TestCase]
    public void Start_WhenReady_UsesAChargeAndEmitsStarted()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown();

        // Act
        var started = cooldown.Start();

        // Assert
        started.ShouldBeTrue();
        cooldown.IsReady.ShouldBeFalse();
        cooldown.Charges.ShouldBe(0);
        cooldown.Remaining.ShouldBe(4d);
        cooldown.Progress.ShouldBe(0d);
        log.ShouldBe(["Started"]);

        cooldown.Free();
    }

    [TestCase]
    public void Start_WhenNotReady_ReturnsFalseAndEmitsNothing()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown();
        cooldown.Start();
        log.Clear();

        // Act
        var started = cooldown.Start();

        // Assert
        started.ShouldBeFalse();
        cooldown.Remaining.ShouldBe(4d);
        log.ShouldBeEmpty();

        cooldown.Free();
    }

    [TestCase]
    public void Advance_WhenTheCooldownFinishes_EmitsChargeRestoredThenBecameReady()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown();
        cooldown.Start();

        // Act
        cooldown.Advance(3);
        var readyEarly = cooldown.IsReady;
        cooldown.Advance(1);

        // Assert
        readyEarly.ShouldBeFalse();
        cooldown.IsReady.ShouldBeTrue();
        log.ShouldBe(["Started", "ChargeRestored(1)", "BecameReady"]);

        cooldown.Free();
    }

    [TestCase]
    public void Advance_WhenAChargeWasLeft_EmitsChargeRestoredOnly()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown(maxCharges: 2);
        cooldown.Start();
        log.Clear();

        // Act
        cooldown.Advance(4);

        // Assert
        log.ShouldBe(["ChargeRestored(2)"]);

        cooldown.Free();
    }

    [TestCase]
    public void Advance_WithALargeDelta_EmitsChargeRestoredPerChargeAndBecameReadyOnce()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown(maxCharges: 3);
        cooldown.Start();
        cooldown.Start();
        cooldown.Start();
        log.Clear();

        // Act
        cooldown.Advance(9);

        // Assert
        cooldown.Charges.ShouldBe(2);
        cooldown.Remaining.ShouldBe(3d);
        log.ShouldBe(["ChargeRestored(1)", "ChargeRestored(2)", "BecameReady"]);

        cooldown.Free();
    }

    [TestCase]
    public void BecameReady_WhenTheHandlerStartsAgain_KeepsCycling()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown();
        cooldown.BecameReady += () => cooldown.Start();
        cooldown.Start();

        // Act
        cooldown.Advance(4);
        cooldown.Advance(4);

        // Assert
        cooldown.IsReady.ShouldBeFalse();
        log.ShouldBe([
            "Started",
            "ChargeRestored(1)",
            "BecameReady",
            "Started",
            "ChargeRestored(1)",
            "BecameReady",
            "Started",
        ]);

        cooldown.Free();
    }

    [TestCase]
    public void Start_WhenDurationIsZero_AlwaysSucceeds()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown(duration: 0);

        // Act
        var first = cooldown.Start();
        var second = cooldown.Start();

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        cooldown.IsReady.ShouldBeTrue();
        log.ShouldBe(["Started", "Started"]);

        cooldown.Free();
    }

    [TestCase]
    public void Reset_WhenOutOfCharges_RestoresThemAndEmitsBecameReady()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown(maxCharges: 2);
        cooldown.Start();
        cooldown.Start();
        log.Clear();

        // Act
        cooldown.Reset();

        // Assert
        cooldown.Charges.ShouldBe(2);
        cooldown.Remaining.ShouldBe(0d);
        log.ShouldBe(["ChargeRestored(1)", "ChargeRestored(2)", "BecameReady"]);

        cooldown.Free();
    }

    [TestCase]
    public void Reset_WhenFull_EmitsNothing()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown();

        // Act
        cooldown.Reset();

        // Assert
        log.ShouldBeEmpty();

        cooldown.Free();
    }

    [TestCase]
    public void Process_WhenUpdateModeIsProcess_AdvancesByDelta()
    {
        // Arrange
        var (cooldown, _) = CreateCooldown(updateMode: UpdateMode.Process);
        cooldown.Start();

        // Act
        cooldown._Process(1);
        cooldown._PhysicsProcess(1);

        // Assert
        cooldown.Remaining.ShouldBe(3d);

        cooldown.Free();
    }

    [TestCase]
    public void PhysicsProcess_WhenUpdateModeIsPhysics_AdvancesByDelta()
    {
        // Arrange
        var (cooldown, _) = CreateCooldown(updateMode: UpdateMode.Physics);
        cooldown.Start();

        // Act
        cooldown._Process(1);
        cooldown._PhysicsProcess(1);

        // Assert
        cooldown.Remaining.ShouldBe(3d);

        cooldown.Free();
    }

    [TestCase]
    public void Process_WhenUpdateModeIsManual_OnlyAdvanceCountsDown()
    {
        // Arrange
        var (cooldown, _) = CreateCooldown(updateMode: UpdateMode.Manual);
        cooldown.Start();

        // Act
        cooldown._Process(1);
        cooldown._PhysicsProcess(1);
        var remainingAfterFrames = cooldown.Remaining;
        cooldown.Advance(1);

        // Assert
        remainingAfterFrames.ShouldBe(4d);
        cooldown.Remaining.ShouldBe(3d);

        cooldown.Free();
    }

    [TestCase]
    public void SetPaused_StopsTheAutomaticCountdownButNotAdvance()
    {
        // Arrange
        var (cooldown, _) = CreateCooldown(updateMode: UpdateMode.Process);
        cooldown.Start();

        // Act
        cooldown.SetPaused(true);
        cooldown._Process(1);
        var remainingWhilePaused = cooldown.Remaining;
        cooldown.Advance(1);
        var remainingAfterAdvance = cooldown.Remaining;
        cooldown.SetPaused(false);
        cooldown._Process(1);

        // Assert
        remainingWhilePaused.ShouldBe(4d);
        remainingAfterAdvance.ShouldBe(3d);
        cooldown.IsPaused.ShouldBeFalse();
        cooldown.Remaining.ShouldBe(2d);

        cooldown.Free();
    }

    [TestCase]
    public void Processing_IsEnabledOnlyWhileCountingDown()
    {
        // Arrange
        var (cooldown, _) = CreateCooldown(updateMode: UpdateMode.Process);
        cooldown._Ready();

        // Act
        var whenFull = cooldown.IsProcessing();
        cooldown.Start();
        var whenRecharging = cooldown.IsProcessing();
        cooldown.SetPaused(true);
        var whenPaused = cooldown.IsProcessing();
        cooldown.SetPaused(false);
        cooldown._Process(4);

        // Assert
        whenFull.ShouldBeFalse();
        whenRecharging.ShouldBeTrue();
        whenPaused.ShouldBeFalse();
        cooldown.IsProcessing().ShouldBeFalse();
        cooldown.IsPhysicsProcessing().ShouldBeFalse();

        cooldown.Free();
    }

    [TestCase]
    public void SetDuration_AppliesFromTheNextRecharge()
    {
        // Arrange
        var (cooldown, _) = CreateCooldown();
        cooldown.Start();

        // Act
        cooldown.SetDuration(1);
        var remainingOfRunning = cooldown.Remaining;
        cooldown.Advance(4);
        cooldown.Start();

        // Assert
        cooldown.Duration.ShouldBe(1d);
        remainingOfRunning.ShouldBe(4d);
        cooldown.Remaining.ShouldBe(1d);

        cooldown.Free();
    }

    [TestCase]
    public void SetMaxCharges_WhileRecharging_AddsEmptyChargesThatRecharge()
    {
        // Arrange
        var (cooldown, log) = CreateCooldown();
        cooldown.Start();
        log.Clear();

        // Act
        cooldown.SetMaxCharges(2);
        cooldown.Advance(8);

        // Assert
        cooldown.MaxCharges.ShouldBe(2);
        cooldown.Charges.ShouldBe(2);
        log.ShouldBe(["ChargeRestored(1)", "ChargeRestored(2)", "BecameReady"]);

        cooldown.Free();
    }
}
