using Godot;
using Ouranos.Foundry.Features.Combat.Nodes;

namespace Ouranos.Foundry.Demos.Combat;

/// <summary>
/// Moves with the arrow keys and swings on Enter/Space: a swing is one
/// <c>Activate</c> call on a hitbox that is otherwise inactive.
/// </summary>
public partial class Player2D : Node2D
{
    [Export]
    public float Speed { get; private set; } = 220f;

    [Export]
    public double SwingDuration { get; private set; } = 0.15;

    /// <summary>
    /// Rotated to face the last move direction. The sword is its child.
    /// </summary>
    [Export]
    public Node2D? Aim { get; private set; }

    [Export]
    public Hitbox2D? Sword { get; private set; }

    [Export]
    public CanvasItem? SwingVisual { get; private set; }

    public override void _PhysicsProcess(double delta)
    {
        var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        if (direction != Vector2.Zero)
        {
            Position += direction * Speed * (float)delta;
            Aim?.Rotation = direction.Angle();
        }

        SwingVisual?.Visible = Sword?.IsActive ?? false;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_accept"))
        {
            Sword?.Activate(SwingDuration);
        }
    }
}
