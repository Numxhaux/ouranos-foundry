using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Resources;
using Ouranos.Foundry.Features.Combat.Nodes;
using Ouranos.Foundry.Features.Combat.Resources;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Combat;

[TestSuite]
[RequireGodotRuntime]
public partial class Hitbox3DTests
{
    private static Hitbox3D CreateHitbox(
        string team = "",
        bool startActive = true,
        double rehitInterval = 0
    )
    {
        var hitbox = new Hitbox3D()
            .With(Hitbox3D.PropertyName.Team, team)
            .With(Hitbox3D.PropertyName.StartActive, startActive)
            .With(Hitbox3D.PropertyName.RehitInterval, rehitInterval);
        hitbox._Ready();
        return hitbox;
    }

    private static Hurtbox3D CreateHurtbox(string team = "", double invulnerability = 0)
    {
        var hurtbox = new Hurtbox3D()
            .With(Hurtbox3D.PropertyName.Team, team)
            .With(Hurtbox3D.PropertyName.InvulnerabilityDuration, invulnerability);
        hurtbox._Ready();
        return hurtbox;
    }

    [TestCase]
    public void TryHit_WhenItLands_DeliversTheSamePayloadToBothSides()
    {
        // Arrange
        var fire = new DamageTypeDefinition { Id = "fire" };
        var hitbox = CreateHitbox()
            .With(Hitbox3D.PropertyName.Damage, 7f)
            .With(Hitbox3D.PropertyName.DamageType, fire);
        var owner = new Node();
        owner.AddChild(hitbox);
        hitbox.Owner = owner;
        var hurtbox = CreateHurtbox();
        HitData? landed = null;
        HitData? received = null;
        hitbox.HitLanded += hit => landed = hit;
        hurtbox.HitReceived += hit => received = hit;

        // Act
        var result = hitbox.TryHit(hurtbox);

        // Assert
        result.ShouldBeTrue();
        received.ShouldNotBeNull();
        landed.ShouldBe(received);
        received.Amount.ShouldBe(7f);
        received.DamageType.ShouldBeSameAs(fire);
        received.Source.ShouldBe(owner);
        received.Hitbox.ShouldBe(hitbox);
        received.Hurtbox.ShouldBe(hurtbox);

        owner.Free();
        hurtbox.Free();
    }

    [TestCase("player", "enemy", true)]
    [TestCase("player", "player", false)]
    [TestCase("", "enemy", true)]
    [TestCase("player", "", true)]
    public void TryHit_AcrossTeams_FollowsTheTeamRule(string hitTeam, string hurtTeam, bool lands)
    {
        // Arrange
        var hitbox = CreateHitbox(team: hitTeam);
        var hurtbox = CreateHurtbox(team: hurtTeam);

        // Act
        var result = hitbox.TryHit(hurtbox);

        // Assert
        result.ShouldBe(lands);

        hitbox.Free();
        hurtbox.Free();
    }

    [TestCase]
    public void TryHit_WhenTheHurtboxBelongsToAnAncestor_DoesNotHit()
    {
        // Arrange
        var hitbox = CreateHitbox();
        var hurtbox = CreateHurtbox();
        var pivot = new Node();
        pivot.AddChild(hitbox);
        var entity = new Node();
        entity.AddChild(pivot);
        entity.AddChild(hurtbox);

        // Act
        var result = hitbox.TryHit(hurtbox);

        // Assert
        result.ShouldBeFalse();

        entity.Free();
    }

    [TestCase]
    public void TryHit_BetweenInlineEntitiesWithTheSameOwner_Hits()
    {
        // Arrange
        var hitbox = CreateHitbox();
        var hurtbox = CreateHurtbox();
        var attacker = new Node();
        attacker.AddChild(hitbox);
        var target = new Node();
        target.AddChild(hurtbox);
        var level = new Node();
        level.AddChild(attacker);
        level.AddChild(target);
        hitbox.Owner = level;
        hurtbox.Owner = level;

        // Act
        var result = hitbox.TryHit(hurtbox);

        // Assert
        result.ShouldBeTrue();

        level.Free();
    }

    [TestCase]
    public void Activate_WithDuration_HitsOncePerActivationUntilItRunsOut()
    {
        // Arrange
        var hitbox = CreateHitbox(startActive: false);
        var hurtbox = CreateHurtbox();

        // Act
        var beforeActivation = hitbox.TryHit(hurtbox);
        hitbox.Activate(0.5);
        var first = hitbox.TryHit(hurtbox);
        var second = hitbox.TryHit(hurtbox);
        hitbox.Activate(0.5);
        var afterReactivation = hitbox.TryHit(hurtbox);
        hitbox._PhysicsProcess(0.5);

        // Assert
        beforeActivation.ShouldBeFalse();
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        afterReactivation.ShouldBeTrue();
        hitbox.IsActive.ShouldBeFalse();
        hitbox.IsPhysicsProcessing().ShouldBeFalse();

        hitbox.Free();
        hurtbox.Free();
    }

    [TestCase]
    public void TryHit_WithRehitInterval_HitsAgainOnceItElapses()
    {
        // Arrange
        var hitbox = CreateHitbox(rehitInterval: 0.5);
        var hurtbox = CreateHurtbox();
        hitbox.TryHit(hurtbox);

        // Act
        hitbox._PhysicsProcess(0.25);
        var beforeInterval = hitbox.TryHit(hurtbox);
        hitbox._PhysicsProcess(0.25);
        var afterInterval = hitbox.TryHit(hurtbox);

        // Assert
        beforeInterval.ShouldBeFalse();
        afterInterval.ShouldBeTrue();

        hitbox.Free();
        hurtbox.Free();
    }

    [TestCase]
    public void TryHit_WhenTheHurtboxIsInvulnerable_IsNotRecorded()
    {
        // Arrange
        var hitbox = CreateHitbox();
        var hurtbox = CreateHurtbox(invulnerability: 0.5);
        var other = CreateHitbox();
        other.TryHit(hurtbox);

        // Act
        var whileInvulnerable = hitbox.TryHit(hurtbox);
        hurtbox._PhysicsProcess(0.5);
        var afterwards = hitbox.TryHit(hurtbox);

        // Assert
        whileInvulnerable.ShouldBeFalse();
        afterwards.ShouldBeTrue();

        hitbox.Free();
        other.Free();
        hurtbox.Free();
    }

    [TestCase]
    public void CanHitAndCreateHit_WhenOverridden_ReplaceTheDefaults()
    {
        // Arrange
        var hitbox = new FriendlyCriticalHitbox()
            .With(Hitbox3D.PropertyName.Team, "player")
            .With(Hitbox3D.PropertyName.Damage, 10f);
        hitbox._Ready();
        var ally = CreateHurtbox(team: "player");
        HitData? received = null;
        ally.HitReceived += hit => received = hit;

        // Act
        var result = hitbox.TryHit(ally);

        // Assert
        result.ShouldBeTrue();
        received.ShouldNotBeNull();
        received.Amount.ShouldBe(20f);

        hitbox.Free();
        ally.Free();
    }

    private partial class FriendlyCriticalHitbox : Hitbox3D
    {
        protected override bool CanHit(Hurtbox3D hurtbox)
        {
            return true;
        }

        protected override HitData CreateHit(Hurtbox3D hurtbox)
        {
            var hit = base.CreateHit(hurtbox);
            hit.Amount *= 2;
            return hit;
        }
    }
}
