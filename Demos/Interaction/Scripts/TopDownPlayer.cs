using Godot;

namespace Ouranos.Foundry.Demos.Interaction;

public partial class TopDownPlayer : Node2D
{
    [Export]
    public float Speed { get; private set; } = 220f;

    public override void _PhysicsProcess(double delta)
    {
        Position +=
            Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down") * Speed * (float)delta;
    }
}
