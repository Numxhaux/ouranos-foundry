using Godot;
using Ouranos.Foundry.Features.SceneFlow.Nodes;

namespace Ouranos.Foundry.Demos.SceneFlow;

/// <summary>
/// The demo's entry scene. A real game adds <c>GameLoop.tscn</c> as an autoload; the demo
/// adds it to the root when it starts and frees it on exit, so the other demos run without it.
/// </summary>
public partial class SceneFlowDemo : Control
{
    private const string LoopName = "SceneFlowDemoLoop";
    private const string LauncherScene = "res://Demos/Launcher/Scenes/DemoLauncher.tscn";

    [Export]
    public PackedScene? GameLoopScene { get; private set; }

    public override void _Ready()
    {
        Callable.From(Start).CallDeferred();
    }

    /// <summary>The demo's loop, from any of its scenes.</summary>
    public static GameLoop? LoopOf(Node node)
    {
        return node.GetNodeOrNull<GameLoop>($"/root/{LoopName}");
    }

    /// <summary>Removes the demo's loop and goes back to the launcher.</summary>
    public static void Exit(Node node)
    {
        LoopOf(node)?.QueueFree();
        node.GetTree().Paused = false;
        node.GetNode<SceneManager>("/root/Scenes").ChangeScene(LauncherScene);
    }

    private void Start()
    {
        if (GameLoopScene is null)
        {
            GD.PushError("SceneFlowDemo: GameLoopScene is not assigned.");
            return;
        }

        var loop = LoopOf(this);
        if (loop is null)
        {
            loop = GameLoopScene.Instantiate<GameLoop>();
            loop.Name = LoopName;
            GetTree().Root.AddChild(loop);
        }

        // This entry scene is neither the main scene nor one of the loop's, so the loop
        // waits in Boot until told to begin.
        loop.Begin();
    }
}
