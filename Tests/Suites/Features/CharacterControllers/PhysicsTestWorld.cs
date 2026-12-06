using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

/// <summary>
/// A scene-tree branch for bodies that need real physics. Controllers are ticked by hand
/// (<see cref="Tick"/>), never by the engine, so every test is deterministic.
/// </summary>
internal sealed class PhysicsTestWorld
{
    public const double Step = 1.0 / 60.0;

    private static Node2D? _previous;

    private readonly Node2D _root = new();

    public PhysicsTestWorld()
    {
        // A failed test never reaches its Free(); don't let its bodies get in this test's way.
        if (GodotObject.IsInstanceValid(_previous))
        {
            _previous!.Free();
        }

        _previous = _root;
        Tree.Root.AddChild(_root);
    }

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    /// <summary>
    /// A controller with a 10×10 collision shape and the given children, not yet in the tree.
    /// </summary>
    public static CharacterController2D CreateController(params Node[] children)
    {
        var body = new CharacterController2D();
        body.AddChild(
            new CollisionShape2D { Shape = new RectangleShape2D { Size = new Vector2(10, 10) } }
        );
        foreach (var child in children)
        {
            body.AddChild(child);
        }

        return body;
    }

    public CharacterController2D AddController(params Node[] children)
    {
        return Add(CreateController(children));
    }

    /// <summary>
    /// Positioned before it enters the tree: the physics server only sees a later move of
    /// a kinematic body after its next step.
    /// </summary>
    public CharacterController2D AddControllerAt(Vector2 position, params Node[] children)
    {
        var body = CreateController(children);
        body.Position = position;
        return Add(body);
    }

    public T Add<T>(T node)
        where T : Node
    {
        _root.AddChild(node);
        node.SetPhysicsProcess(false);
        return node;
    }

    public StaticBody2D AddWall(Vector2 centre, Vector2 size)
    {
        var wall = new StaticBody2D { Position = centre };
        wall.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = size } });
        return Add(wall);
    }

    /// <summary>
    /// MoveAndSlide advances by the engine's delta, which is only the fixed physics step
    /// inside a physics frame. After this await, the rest of the test runs inside one.
    /// </summary>
    public static SignalAwaiter EnterPhysicsFrame()
    {
        return Tree.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
    }

    public static void Tick(CharacterController2D body, int ticks = 1)
    {
        for (var i = 0; i < ticks; i++)
        {
            body._PhysicsProcess(Step);
        }
    }

    public void Free()
    {
        _root.Free();
    }
}
