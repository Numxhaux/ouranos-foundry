using Godot;

namespace Ouranos.Foundry.Demos.Interaction;

/// <summary>Left and right turn, up and down walk.</summary>
public partial class FirstPersonPlayer : Node3D
{
    [Export]
    public float Speed { get; private set; } = 4f;

    [Export]
    public float TurnSpeed { get; private set; } = 2f;

    public override void _PhysicsProcess(double delta)
    {
        var input = Input.GetVector("ui_left", "ui_right", "ui_up", "ui_down");
        RotateY(-input.X * TurnSpeed * (float)delta);
        Translate(new Vector3(0f, 0f, input.Y * Speed * (float)delta));
    }
}
