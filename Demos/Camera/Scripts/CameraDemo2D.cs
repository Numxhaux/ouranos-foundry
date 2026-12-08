using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;

namespace Ouranos.Foundry.Demos.Camera;

/// <summary>
/// Moves the player with the arrow keys and shakes the camera on Enter/Space. The camera's
/// follow, shake and bounds are all nodes under the <c>Camera2D</c>; this script only draws
/// the level so the movement shows.
/// </summary>
public partial class CameraDemo2D : Node2D
{
    private const float GridSize = 100f;

    [Export]
    public float Speed { get; private set; } = 400f;

    [Export]
    public Node2D? Player { get; private set; }

    [Export]
    public CameraShake2D? Shake { get; private set; }

    [Export]
    public CameraBounds2D? Bounds { get; private set; }

    public override void _Process(double delta)
    {
        var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        Player?.Position += direction * Speed * (float)delta;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_accept"))
        {
            Shake?.AddTrauma(0.5f);
        }
    }

    public override void _Draw()
    {
        if (Bounds is null)
        {
            return;
        }

        var level = Bounds.Bounds;
        var lineColor = new Color(1f, 1f, 1f, 0.15f);
        DrawRect(level, new Color(0.13f, 0.15f, 0.19f));
        for (var x = level.Position.X; x <= level.End.X; x += GridSize)
        {
            DrawLine(new Vector2(x, level.Position.Y), new Vector2(x, level.End.Y), lineColor);
        }

        for (var y = level.Position.Y; y <= level.End.Y; y += GridSize)
        {
            DrawLine(new Vector2(level.Position.X, y), new Vector2(level.End.X, y), lineColor);
        }
    }
}
