using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Ouranos.Foundry.Features.CharacterControllers.Types;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

/// <summary>
/// Feeds a controller whatever input the test sets.
/// </summary>
public partial class ScriptedInputHandler : InputHandlerComponent
{
    public MovementInput Next { get; set; }

    public int Reads { get; private set; }

    public override MovementInput Read()
    {
        Reads++;
        return Next;
    }

    public void Steer(Vector2 direction)
    {
        Next = new MovementInput(direction);
    }
}
