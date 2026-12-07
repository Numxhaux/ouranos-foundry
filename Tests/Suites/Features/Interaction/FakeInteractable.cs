using Godot;
using Ouranos.Foundry.Features.Interaction.Types;

namespace Ouranos.Foundry.Tests.Features.Interaction;

/// <summary>An interactable with no Godot object behind it, for engine-free suites.</summary>
internal sealed class FakeInteractable : IInteractable
{
    public string Prompt { get; set; } = "Use";

    public bool Enabled { get; set; } = true;

    public int FocusPriority { get; set; }

    public double HoldDuration { get; set; }

    public bool Willing { get; set; } = true;

    public int Interactions { get; private set; }

    public bool HasFocus { get; private set; }

    public bool CanInteract(Node interactor)
    {
        return Willing;
    }

    public bool Interact(Node interactor)
    {
        if (!Enabled || !Willing)
        {
            return false;
        }

        Interactions++;
        return true;
    }

    public void EnterFocus(Node interactor)
    {
        HasFocus = true;
    }

    public void ExitFocus(Node interactor)
    {
        HasFocus = false;
    }
}
