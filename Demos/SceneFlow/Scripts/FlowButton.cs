using Godot;

namespace Ouranos.Foundry.Demos.SceneFlow;

/// <summary>A button that drives the demo's game loop.</summary>
public partial class FlowButton : Button
{
    public enum FlowAction
    {
        StartGame,
        Resume,
        Restart,
        EndGame,
        MainMenu,
        ExitDemo,
    }

    [Export]
    public FlowAction Action { get; private set; }

    public override void _Ready()
    {
        Pressed += OnPressed;
    }

    public override void _ExitTree()
    {
        Pressed -= OnPressed;
    }

    private void OnPressed()
    {
        if (Action == FlowAction.ExitDemo)
        {
            SceneFlowDemo.Exit(this);
            return;
        }

        if (SceneFlowDemo.LoopOf(this) is not { } loop)
        {
            GD.PushWarning("FlowButton: the demo's GameLoop isn't running.");
            return;
        }

        switch (Action)
        {
            case FlowAction.StartGame:
                loop.StartGame();
                break;
            case FlowAction.Resume:
                loop.Resume();
                break;
            case FlowAction.Restart:
                loop.RestartGame();
                break;
            case FlowAction.EndGame:
                loop.EndGame();
                break;
            case FlowAction.MainMenu:
                loop.ReturnToMainMenu();
                break;
        }
    }
}
