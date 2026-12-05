using Ouranos.Foundry.Features.ProceduralGeneration.Nodes;
using Ouranos.Foundry.Features.ProceduralGeneration.Types;

namespace Ouranos.Foundry.Tests.Features.ProceduralGeneration.Nodes;

/// <summary>Records how many cities the world's lookups hold when it runs.</summary>
public partial class CityLookupBlueprintPass : BlueprintPass
{
    public int CitiesById { get; private set; } = -1;

    public int ChunksWithCities { get; private set; } = -1;

    public override void RunPass(GenerationContext ctx)
    {
        CitiesById = ctx.World.CityById.Count;
        ChunksWithCities = ctx.World.ChunkToCityIds.Count;
    }
}
