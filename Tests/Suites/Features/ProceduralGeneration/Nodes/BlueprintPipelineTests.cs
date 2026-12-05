using GdUnit4;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Core.Utils;
using Ouranos.Foundry.Features.ProceduralGeneration.Nodes;
using Ouranos.Foundry.Features.ProceduralGeneration.Nodes.Blueprints;
using Ouranos.Foundry.Features.ProceduralGeneration.Resources;
using Ouranos.Foundry.Features.ProceduralGeneration.Types;
using Ouranos.Foundry.Features.ProceduralGeneration.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.ProceduralGeneration.Nodes;

[TestSuite]
[RequireGodotRuntime]
public class BlueprintPipelineTests
{
    private const ulong Seed = 42;

    [TestCase]
    public void RunPasses_WithCustomPasses_GivesEachTheConfigDefinitionsWorldAndItsOwnRng()
    {
        // Arrange
        var config = new ProceduralGenerationConfig();
        var definitions = new GenerationDefinitions(config);
        var world = new WorldState { Seed = Seed };
        var first = new RecordingBlueprintPass();
        var sameType = new RecordingBlueprintPass();
        var otherType = new OtherRecordingBlueprintPass();
        var pipeline = new BlueprintPipeline();
        pipeline.AddPass(first);
        pipeline.AddPass(sameType);
        pipeline.AddPass(otherType);
        var expectedRng = new SeededRng(
            Seed,
            StableId.Hash(typeof(RecordingBlueprintPass).FullName!)
        );
        int[] expectedDraws =
        [
            expectedRng.Next(),
            expectedRng.Next(),
            expectedRng.Next(),
            expectedRng.Next(),
        ];

        // Act
        var result = pipeline.RunPasses(config, definitions, world, LogLevel.None);

        // Assert
        result.ShouldBeNull();
        var context = first.Context.ShouldNotBeNull();
        context.Config.ShouldBeSameAs(config);
        context.Definitions.ShouldBeSameAs(definitions);
        context.World.ShouldBeSameAs(world);
        first.Draws.ShouldBe(expectedDraws);
        sameType.Draws.ShouldBe(first.Draws);
        otherType.Draws.ShouldNotBe(first.Draws);

        pipeline.Free();
    }

    [TestCase]
    public void RunPasses_WithoutRoadBlueprintPass_IndexesTheCitiesByChunk()
    {
        // Arrange
        var config = new ProceduralGenerationConfig
        {
            BiomeDefinitions = [BiomeDefinition.Default],
            CitySizeDefinitions = [CitySizeDefinition.Default],
            PoiTypeDefinitions = [PoiTypeDefinition.Default],
        };
        var definitions = new GenerationDefinitions(config);
        var world = new WorldState { Seed = Seed };
        var pipeline = new BlueprintPipeline();
        pipeline.AddPass<RegionBlueprintPass>();
        pipeline.AddPass<CityBlueprintPass>();

        // Act
        var result = pipeline.RunPasses(config, definitions, world, LogLevel.None);

        // Assert
        result.ShouldBeNull();
        world.Cities.ShouldNotBeEmpty();
        world.CityById.Count.ShouldBe(world.Cities.Count);
        foreach (var city in world.Cities)
        {
            var chunk = ChunkMath.WorldToChunk(city.Position, world.ChunkSizeTiles);
            world.GetCitiesInChunk(chunk).ShouldContain(city.Id);
        }

        pipeline.Free();
    }

    [TestCase]
    public void RunPasses_WhenACustomPassAddsACity_LaterPassesAndChunksSeeIt()
    {
        // Arrange
        var config = new ProceduralGenerationConfig();
        var definitions = new GenerationDefinitions(config);
        var world = new WorldState { Seed = Seed };
        var adding = new CityAddingBlueprintPass();
        var lookup = new CityLookupBlueprintPass();
        var pipeline = new BlueprintPipeline();
        pipeline.AddPass(adding);
        pipeline.AddPass(lookup);

        // Act
        var result = pipeline.RunPasses(config, definitions, world, LogLevel.None);

        // Assert
        result.ShouldBeNull();
        lookup.CitiesById.ShouldBe(1);
        lookup.ChunksWithCities.ShouldBeGreaterThan(0);
        var chunk = ChunkMath.WorldToChunk(CityAddingBlueprintPass.Position, world.ChunkSizeTiles);
        world.GetCitiesInChunk(chunk).ShouldContain(adding.CityId);

        pipeline.Free();
    }
}
