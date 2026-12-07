using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;

namespace Ouranos.Foundry.Demos.Camera;

/// <summary>
/// Moves the player with the arrow keys and shakes the camera on Enter/Space. The camera's
/// follow, shake and bounds are all nodes under the <c>Camera3D</c>.
/// </summary>
public partial class CameraDemo3D : Node3D
{
    [Export]
    public float Speed { get; private set; } = 8f;

    [Export]
    public Node3D? Player { get; private set; }

    [Export]
    public CameraShake3D? Shake { get; private set; }

    public override void _Process(double delta)
    {
        var direction = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        Player?.Position += new Vector3(direction.X, 0f, direction.Y) * Speed * (float)delta;
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed("ui_accept"))
        {
            Shake?.AddTrauma(0.5f);
        }
    }
}
