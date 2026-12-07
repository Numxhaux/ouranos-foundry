using Godot;
using Ouranos.Foundry.Features.Combat.Nodes;
using Ouranos.Foundry.Features.Combat.Resources;
using Ouranos.Foundry.Features.Health.Nodes;

namespace Ouranos.Foundry.Demos.Combat;

/// <summary>
/// Everything a fighter does about being hit. The only gameplay glue is
/// <see cref="OnHitReceived"/> forwarding the hit to the health component. The rest is
/// presentation: knockback, blinking while invulnerable and respawning.
/// </summary>
public partial class Fighter : Node
{
    [Export]
    public Node? Body { get; private set; }

    /// <summary>
    /// A <see cref="Hurtbox2D"/> or <see cref="Hurtbox3D"/>.
    /// </summary>
    [Export]
    public Node? Hurtbox { get; private set; }

    [Export]
    public HealthComponent? Health { get; private set; }

    /// <summary>
    /// A CanvasItem or Node3D, hidden and shown to blink.
    /// </summary>
    [Export]
    public Node? Visual { get; private set; }

    [Export]
    public float Knockback { get; private set; } = 40f;

    private Vector2 _spawnPosition;

    public override void _Ready()
    {
        if (Hurtbox is null || Health is null)
        {
            GD.PushError("Fighter: Hurtbox and Health must be assigned.");
            return;
        }

        _spawnPosition = Planar.GetPosition(Body);
        SetProcess(false);

        // Connected by name so this one script serves Hurtbox2D and Hurtbox3D. With a
        // typed reference it is just: hurtbox.HitReceived += OnHitReceived;
        Listen(Hurtbox2D.SignalName.HitReceived, MethodName.OnHitReceived);
        Listen(Hurtbox2D.SignalName.InvulnerabilityStarted, MethodName.OnInvulnerabilityStarted);
        Listen(Hurtbox2D.SignalName.InvulnerabilityEnded, MethodName.OnInvulnerabilityEnded);
        Health.HealthDepleted += OnHealthDepleted;
    }

    public override void _ExitTree()
    {
        if (Health is not null)
        {
            Health.HealthDepleted -= OnHealthDepleted;
        }
    }

    public override void _Process(double delta)
    {
        // Only runs while invulnerable.
        SetVisualVisible(Time.GetTicksMsec() / 80 % 2 == 0);
    }

    private void Listen(StringName signal, StringName method)
    {
        // A connection to a method of this node goes away with either node.
        Hurtbox?.Connect(signal, new Callable(this, method));
    }

    private void OnHitReceived(HitData hit)
    {
        Health?.Damage(hit.Amount, hit.Source as Node);

        var away = Planar.GetPosition(hit.Hurtbox) - Planar.GetPosition(hit.Hitbox);
        Planar.Move(Body, away.Normalized() * Knockback);
    }

    private void OnInvulnerabilityStarted()
    {
        SetProcess(true);
    }

    private void OnInvulnerabilityEnded()
    {
        SetProcess(false);
        SetVisualVisible(true);
    }

    private void OnHealthDepleted()
    {
        // Respawn, so the demo runs forever. The hit that killed the fighter still starts
        // the hurtbox's invulnerability window, which doubles as spawn protection.
        Health?.Heal(Health.MaxHealth);
        Planar.Move(Body, _spawnPosition - Planar.GetPosition(Body));
    }

    private void SetVisualVisible(bool visible)
    {
        // CanvasItem and Node3D both have a "visible" property.
        Visual?.Set(CanvasItem.PropertyName.Visible, visible);
    }
}
