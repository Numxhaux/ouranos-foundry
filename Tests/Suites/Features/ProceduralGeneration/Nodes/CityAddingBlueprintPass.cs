using System;
using Godot;
using Ouranos.Foundry.Features.ProceduralGeneration.Nodes;
using Ouranos.Foundry.Features.ProceduralGeneration.Types;

namespace Ouranos.Foundry.Tests.Features.ProceduralGeneration.Nodes;

/// <summary>Adds one city at <c>Position</c> and never rebuilds the world's lookups.</summary>
public partial class CityAddingBlueprintPass : BlueprintPass
{
    public static readonly Vector2I Position = new(40, 70);

    public Guid CityId { get; } = Guid.NewGuid();

    public override void RunPass(GenerationContext ctx)
    {
        ctx.World.Cities.Add(new City(CityId, "Added", Position, "town", Guid.Empty, [], [], 5));
    }
}
