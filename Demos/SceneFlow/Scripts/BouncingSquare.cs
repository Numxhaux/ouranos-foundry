using Godot;

namespace Ouranos.Foundry.Demos.SceneFlow;

/// <summary>Stands in for gameplay: it stops moving while the game is paused.</summary>
public partial class BouncingSquare : ColorRect
{
    [Export]
    public Vector2 Velocity { get; private set; } = new(260, 180);

    public override void _Process(double delta)
    {
        var bounds = GetViewportRect().Size - Size;
        var position = Position + Velocity * (float)delta;
        if (position.X < 0 || position.X > bounds.X)
        {
            Velocity = Velocity with { X = -Velocity.X };
        }

        if (position.Y < 0 || position.Y > bounds.Y)
        {
            Velocity = Velocity with { Y = -Velocity.Y };
        }

        Position = position.Clamp(Vector2.Zero, bounds);
    }
}
