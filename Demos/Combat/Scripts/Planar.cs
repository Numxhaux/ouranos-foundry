using Godot;

namespace Ouranos.Foundry.Demos.Combat;

/// <summary>
/// Lets the shared demo scripts move 2D and 3D bodies alike: positions on the ground
/// plane, which is XY in 2D and XZ in 3D.
/// </summary>
public static class Planar
{
    public static Vector2 GetPosition(Node? node)
    {
        return node switch
        {
            Node2D node2D => node2D.GlobalPosition,
            Node3D node3D => new Vector2(node3D.GlobalPosition.X, node3D.GlobalPosition.Z),
            _ => Vector2.Zero,
        };
    }

    public static void Move(Node? node, Vector2 offset)
    {
        switch (node)
        {
            case Node2D node2D:
                node2D.GlobalPosition += offset;
                break;
            case Node3D node3D:
                node3D.GlobalPosition += new Vector3(offset.X, 0f, offset.Y);
                break;
        }
    }
}
