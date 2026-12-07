using Godot;
using Ouranos.Foundry.Features.Interaction.Nodes;

namespace Ouranos.Foundry.Demos.Interaction;

/// <summary>
/// A door, chest or lever in either dimension: each interaction moves it to its next
/// state, which changes its label and its prompt.
/// </summary>
public partial class Prop : Node
{
    /// <summary>The prop's <c>Interactable2D</c> or <c>Interactable3D</c>.</summary>
    [Export]
    public Node? Interactable { get; private set; }

    /// <summary>A <c>Label</c> or <c>Label3D</c> that shows the state.</summary>
    [Export]
    public Node? StateLabel { get; private set; }

    [Export]
    public string[] States { get; private set; } = ["Closed", "Open"];

    /// <summary>The prompt in each state.</summary>
    [Export]
    public string[] Prompts { get; private set; } = ["Open", "Close"];

    /// <summary>Can be used only once, like a chest.</summary>
    [Export]
    public bool Once { get; private set; }

    private int _state;

    public override void _Ready()
    {
        Interactable?.Connect(
            Interactable2D.SignalName.Interacted,
            Callable.From<Node>(OnInteracted)
        );
        Show();
    }

    private void OnInteracted(Node interactor)
    {
        _state = (_state + 1) % States.Length;
        Show();
        if (Once)
        {
            Interactable?.Call(Interactable2D.MethodName.SetEnabled, false);
        }
    }

    private void Show()
    {
        StateLabel?.Set(Label.PropertyName.Text, States[_state]);
        Interactable?.Call(Interactable2D.MethodName.SetPrompt, Prompts[_state]);
    }
}
