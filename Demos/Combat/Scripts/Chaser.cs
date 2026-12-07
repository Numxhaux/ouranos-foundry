using Godot;

namespace Ouranos.Foundry.Demos.Combat;

/// <summary>
/// Walks its body towards the first node in a group. It knows nothing about combat: the
/// enemy's always-active contact hitbox does the damage when it gets there.
/// </summary>
public partial class Chaser : Node
{
    [Export]
    public Node? Body { get; private set; }

    [Export]
    public StringName TargetGroup { get; private set; } = "player";

    [Export]
    public float Speed { get; private set; } = 90f;

    [Export]
    public float StopDistance { get; private set; } = 10f;

    public override void _PhysicsProcess(double delta)
    {
        var target = GetTree().GetFirstNodeInGroup(TargetGroup);
        if (target is null)
        {
            return;
        }

        var offset = Planar.GetPosition(target) - Planar.GetPosition(Body);
        if (offset.Length() > StopDistance)
        {
            Planar.Move(Body, offset.Normalized() * Speed * (float)delta);
        }
    }
}
