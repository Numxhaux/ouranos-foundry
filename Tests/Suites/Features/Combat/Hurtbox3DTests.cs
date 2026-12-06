using System.Collections.Generic;
using GdUnit4;
using Ouranos.Foundry.Features.Combat.Nodes;
using Ouranos.Foundry.Features.Combat.Resources;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Combat;

[TestSuite]
[RequireGodotRuntime]
public partial class Hurtbox3DTests
{
    private static (Hurtbox3D hurtbox, List<string> log) CreateHurtbox(double invulnerability = 0)
    {
        var log = new List<string>();
        var hurtbox = new Hurtbox3D().With(
            Hurtbox3D.PropertyName.InvulnerabilityDuration,
            invulnerability
        );
        hurtbox._Ready();
        hurtbox.HitReceived += hit => log.Add($"Hit({hit.Amount})");
        hurtbox.InvulnerabilityStarted += () => log.Add("Started");
        hurtbox.InvulnerabilityEnded += () => log.Add("Ended");
        return (hurtbox, log);
    }

    [TestCase]
    public void Constructor_ByDefault_IsMonitorableWithoutMonitoring()
    {
        // Arrange / Act
        var hurtbox = new Hurtbox3D();

        // Assert
        hurtbox.Monitorable.ShouldBeTrue();
        hurtbox.Monitoring.ShouldBeFalse();

        hurtbox.Free();
    }

    [TestCase]
    public void ReceiveHit_WithInvulnerabilityDuration_RejectsHitsUntilItElapses()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox(invulnerability: 0.5);

        // Act
        var first = hurtbox.ReceiveHit(new HitData { Amount = 1f });
        hurtbox._PhysicsProcess(0.25);
        var duringWindow = hurtbox.ReceiveHit(new HitData { Amount = 2f });
        hurtbox._PhysicsProcess(0.25);
        var afterWindow = hurtbox.ReceiveHit(new HitData { Amount = 3f });

        // Assert
        first.ShouldBeTrue();
        duringWindow.ShouldBeFalse();
        afterWindow.ShouldBeTrue();
        log.ShouldBe(["Hit(1)", "Started", "Ended", "Hit(3)", "Started"]);

        hurtbox.Free();
    }

    [TestCase]
    public void StartInvulnerability_WithoutDuration_LastsUntilEnded()
    {
        // Arrange
        var (hurtbox, log) = CreateHurtbox();

        // Act
        hurtbox.StartInvulnerability(0);
        hurtbox.StartInvulnerability(0.25);
        hurtbox._PhysicsProcess(100_000);
        var stillInvulnerable = hurtbox.IsInvulnerable;
        hurtbox.EndInvulnerability();

        // Assert
        stillInvulnerable.ShouldBeTrue();
        hurtbox.IsInvulnerable.ShouldBeFalse();
        hurtbox.IsPhysicsProcessing().ShouldBeFalse();
        log.ShouldBe(["Started", "Ended"]);

        hurtbox.Free();
    }
}
