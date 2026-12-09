using System.Collections.Generic;
using Godot;

namespace Ouranos.Foundry.Tests.Features.DebugTools;

/// <summary>
/// Stands in for gameplay code: records every key event that reaches unhandled input.
/// </summary>
public partial class UnhandledKeyProbe : Node
{
    public List<Key> UnhandledKeys { get; } = [];

    public List<Key> Unhandled { get; } = [];

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey key)
        {
            UnhandledKeys.Add(key.Keycode);
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key)
        {
            Unhandled.Add(key.Keycode);
        }
    }
}
