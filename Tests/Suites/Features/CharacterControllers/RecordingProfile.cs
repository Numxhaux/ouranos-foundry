using System;
using System.Collections.Generic;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;
using Ouranos.Foundry.Features.CharacterControllers.Types;

namespace Ouranos.Foundry.Tests.Features.CharacterControllers;

/// <summary>
/// A profile that doesn't move the body and records what the controller asks of it.
/// </summary>
public partial class RecordingProfile : MovementProfile2D
{
    public List<string>? Log { get; set; }

    public List<MovementInput> Inputs { get; } = [];

    public float Scale { get; set; } = 1f;

    public Action? OnEnter { get; set; }

    public override float ExternalForceScale => Scale;

    public override void Enter(CharacterController2D body)
    {
        Log?.Add($"Enter({Name})");
        OnEnter?.Invoke();
    }

    public override void Exit(CharacterController2D body)
    {
        Log?.Add($"Exit({Name})");
    }

    public override void Move(CharacterController2D body, MovementInput input, double delta)
    {
        Inputs.Add(input);
    }
}
