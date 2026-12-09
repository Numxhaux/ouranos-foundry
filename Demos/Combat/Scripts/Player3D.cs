using Godot;
using Ouranos.Foundry.Features.Combat.Nodes;

namespace Ouranos.Foundry.Demos.Combat;

/// <summary>
/// The 3D twin of <see cref="Player2D"/>: moves on the ground plane with the arrow keys,
/// swings on Enter/Space and fires on F.
/// </summary>
public partial class Player3D : Node3D
{
    [Export]
    public float Speed { get; private set; } = 5f;

    [Export]
    public double SwingDuration { get; private set; } = 0.15;

    /// <summary>
    /// Rotated to face the last move direction. The sword is its child.
    /// </summary>
    [Export]
    public Node3D? Aim { get; private set; }

    [Export]
    public Hitbox3D? Sword { get; private set; }

    [Export]
    public Node3D? SwingVisual { get; private set; }

    [Export]
    public PackedScene? ProjectileScene { get; private set; }

    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        if (direction != Vector2.Zero)
        {
            Position += new Vector3(direction.X, 0f, direction.Y) * Speed * (float)delta;
            Aim?.Rotation = new Vector3(0f, -direction.Angle(), 0f);
        }

        SwingVisual?.Visible = Sword?.IsActive ?? false;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_accept"))
        {
            Sword?.Activate(SwingDuration);
        }
        else if (
            inputEvent is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F }
            && ProjectileScene?.Instantiate() is Projectile3D projectile
        )
        {
            // Beside the player, not under it, so it doesn't move with the player.
            GetParent().AddChild(projectile);
            projectile.Launch(GlobalPosition, (Aim ?? this).GlobalBasis.X, this, "player");
        }
    }
}
