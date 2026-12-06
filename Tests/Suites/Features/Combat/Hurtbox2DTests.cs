using System.Collections.Generic;
using GdUnit4;
using Ouranos.Foundry.Features.Combat.Nodes;
using Ouranos.Foundry.Features.Combat.Resources;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Combat;

[TestSuite]
[RequireGodotRuntime]
public partial class Hurtbox2DTests
{
    private static (Hurtbox2D hurtbox, List<string> log) CreateHurtbox(double invulnerability = 0)
    {
        var log = new List<string>();
        var hurtbox = new Hurtbox2D().With(
            Hurtbox2D.PropertyName.InvulnerabilityDuration,
            invulnerability
        );
        hurtbox._Ready();
        hurtbox.HitReceived += hit => log.Add($"Hit({hit.Amount})");
        hurtbox.InvulnerabilityStarted += () => log.Add("Started");
        hurtbox.InvulnerabilityEnded += () => log.Add("Ended");
        return (hurtbox, log);
    }

    private static HitData MakeHit(float amount = 10f)
    {
        return new HitData { Amount = amount };
    }

    [TestCase]
    public void Constructor_ByDefault_IsMonitorableWithoutMonitoring()
    {
        // Arrange / Act
        var hurtbox = new Hurtbox2D();

        // Assert
        hurtbox.Monitorable.ShouldBeTrue();
        hurtbox.Monitoring.ShouldBeFalse();

        hurtbox.Free();
    }

    [TestCase]
    public void ReceiveHit_WithoutInvulnerabilityDuration_AcceptsEveryHit()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();

        // Act
        var first = hurtbox.ReceiveHit(MakeHit(1f));
        var second = hurtbox.ReceiveHit(MakeHit(2f));

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeTrue();
        hurtbox.IsInvulnerable.ShouldBeFalse();
        hurtbox.IsPhysicsProcessing().ShouldBeFalse();
        log.ShouldBe(["Hit(1)", "Hit(2)"]);

        hurtbox.Free();
    }

    [TestCase]
    public void ReceiveHit_WithInvulnerabilityDuration_RejectsHitsUntilItElapses()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox(invulnerability: 0.5);

        // Act
        var first = hurtbox.ReceiveHit(MakeHit(1f));
        hurtbox._PhysicsProcess(0.25);
        var duringWindow = hurtbox.ReceiveHit(MakeHit(2f));
        hurtbox._PhysicsProcess(0.25);
        var afterWindow = hurtbox.ReceiveHit(MakeHit(3f));

        // Assert
        first.ShouldBeTrue();
        duringWindow.ShouldBeFalse();
        afterWindow.ShouldBeTrue();
        log.ShouldBe(["Hit(1)", "Started", "Ended", "Hit(3)", "Started"]);

        hurtbox.Free();
    }

    [TestCase]
    public void StartInvulnerability_WithDuration_EndsAfterThatMuchPhysicsTime()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();

        // Act
        hurtbox.StartInvulnerability(0.5);
        var processingDuring = hurtbox.IsPhysicsProcessing();
        hurtbox._PhysicsProcess(0.25);
        var invulnerableMidway = hurtbox.IsInvulnerable;
        hurtbox._PhysicsProcess(0.25);

        // Assert
        processingDuring.ShouldBeTrue();
        invulnerableMidway.ShouldBeTrue();
        hurtbox.IsInvulnerable.ShouldBeFalse();
        hurtbox.IsPhysicsProcessing().ShouldBeFalse();
        log.ShouldBe(["Started", "Ended"]);

        hurtbox.Free();
    }

    [TestCase]
    public void StartInvulnerability_WithoutDuration_LastsUntilEnded()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();

        // Act
        hurtbox.StartInvulnerability(0);
        var processing = hurtbox.IsPhysicsProcessing();
        hurtbox._PhysicsProcess(100_000);
        var stillInvulnerable = hurtbox.IsInvulnerable;
        hurtbox.EndInvulnerability();

        // Assert
        processing.ShouldBeFalse();
        stillInvulnerable.ShouldBeTrue();
        hurtbox.IsInvulnerable.ShouldBeFalse();
        log.ShouldBe(["Started", "Ended"]);

        hurtbox.Free();
    }

    [TestCase]
    public void StartInvulnerability_WhileALongerWindowRuns_DoesNotShortenOrRestartIt()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();
        hurtbox.StartInvulnerability(1);

        // Act
        hurtbox.StartInvulnerability(0.25);
        hurtbox._PhysicsProcess(0.5);
        var invulnerableMidway = hurtbox.IsInvulnerable;
        hurtbox._PhysicsProcess(0.5);

        // Assert
        invulnerableMidway.ShouldBeTrue();
        hurtbox.IsInvulnerable.ShouldBeFalse();
        log.ShouldBe(["Started", "Ended"]);

        hurtbox.Free();
    }

    [TestCase]
    public void StartInvulnerability_WhileAShorterWindowRuns_ExtendsIt()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();
        hurtbox.StartInvulnerability(0.25);

        // Act
        hurtbox.StartInvulnerability(1);
        hurtbox._PhysicsProcess(0.5);
        var invulnerableMidway = hurtbox.IsInvulnerable;
        hurtbox._PhysicsProcess(0.5);

        // Assert
        invulnerableMidway.ShouldBeTrue();
        hurtbox.IsInvulnerable.ShouldBeFalse();
        log.ShouldBe(["Started", "Ended"]);

        hurtbox.Free();
    }

    [TestCase]
    public void EndInvulnerability_WhenNotInvulnerable_EmitsNothing()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();

        // Act
        hurtbox.EndInvulnerability();

        // Assert
        log.ShouldBeEmpty();

        hurtbox.Free();
    }

    [TestCase]
    public void EndInvulnerability_DuringATimedWindow_EndsItOnce()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();
        hurtbox.StartInvulnerability(0.5);

        // Act
        hurtbox.EndInvulnerability();
        hurtbox._PhysicsProcess(1);
        var accepted = hurtbox.ReceiveHit(MakeHit());

        // Assert
        accepted.ShouldBeTrue();
        hurtbox.IsPhysicsProcessing().ShouldBeFalse();
        log.ShouldBe(["Started", "Ended", "Hit(10)"]);

        hurtbox.Free();
    }

    [TestCase]
    public void ReceiveHit_WhenOverridden_CanScaleAndBlock()
    {
        // Arrange
        var hurtbox = new ShieldedHurtbox();
        hurtbox._Ready();
        var received = new List<float>();
        hurtbox.HitReceived += hit => received.Add(hit.Amount);
        var hitbox = new Hitbox2D().With(Hitbox2D.PropertyName.RehitInterval, 1d);
        hitbox._Ready();
        var landed = new List<float>();
        hitbox.HitLanded += hit => landed.Add(hit.Amount);

        // Act
        var halved = hitbox.TryHit(hurtbox);
        hurtbox.Blocking = true;
        hitbox._PhysicsProcess(1);
        var blocked = hitbox.TryHit(hurtbox);

        // Assert
        halved.ShouldBeTrue();
        blocked.ShouldBeFalse();
        received.ShouldBe([5f]);
        landed.ShouldBe([5f]);

        hitbox.Free();
        hurtbox.Free();
    }

    private partial class ShieldedHurtbox : Hurtbox2D
    {
        public bool Blocking { get; set; }

        public override bool ReceiveHit(HitData hit)
        {
            if (Blocking)
            {
                return false;
            }

            hit.Amount *= 0.5f;
            return base.ReceiveHit(hit);
        }
    }
}
