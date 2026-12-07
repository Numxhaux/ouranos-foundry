using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Camera.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Camera;

[TestSuite]
[RequireGodotRuntime]
public partial class CameraBounds2DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    private static Rect2I Limits(Camera2D camera)
    {
        return new Rect2I(
            camera.LimitLeft,
            camera.LimitTop,
            camera.LimitRight - camera.LimitLeft,
            camera.LimitBottom - camera.LimitTop
        );
    }

    // A layer of 16-pixel tiles with one tile at each of the given cells.
    private static TileMapLayer CreateTileMap(params Vector2I[] cells)
    {
        var source = new TileSetAtlasSource
        {
            Texture = new PlaceholderTexture2D { Size = new Vector2(16f, 16f) },
            TextureRegionSize = new Vector2I(16, 16),
        };
        source.CreateTile(Vector2I.Zero);
        var tileSet = new TileSet { TileSize = new Vector2I(16, 16) };
        var sourceId = tileSet.AddSource(source);
        var tileMap = new TileMapLayer { TileSet = tileSet };
        foreach (var cell in cells)
        {
            tileMap.SetCell(cell, sourceId, Vector2I.Zero);
        }

        return tileMap;
    }

    [TestCase]
    public void Ready_WithBounds_SetsTheCameraLimits()
    {
        // Arrange
        var camera = new Camera2D();
        camera.AddChild(
            new CameraBounds2D().With(
                CameraBounds2D.PropertyName.Bounds,
                new Rect2(-100f, 20f, 640f, 360f)
            )
        );

        // Act
        TreeRoot.AddChild(camera);

        // Assert
        Limits(camera).ShouldBe(new Rect2I(-100, 20, 640, 360));

        camera.Free();
    }

    [TestCase]
    public void Ready_WithTileMap_LimitsTheCameraToTheUsedTilesInGlobalPixels()
    {
        // Arrange: tiles from cell (-2, 1) to cell (39, 11), on a layer moved by (8, -32).
        var root = new Node2D();
        var tileMap = CreateTileMap(new Vector2I(-2, 1), new Vector2I(39, 11));
        tileMap.Position = new Vector2(8f, -32f);
        var camera = new Camera2D();
        camera.AddChild(new CameraBounds2D().With(CameraBounds2D.PropertyName.TileMap, tileMap));
        root.AddChild(camera);
        root.AddChild(tileMap);

        // Act
        TreeRoot.AddChild(root);

        // Assert
        camera.LimitLeft.ShouldBe((-2 * 16) + 8);
        camera.LimitTop.ShouldBe((1 * 16) - 32);
        camera.LimitRight.ShouldBe((40 * 16) + 8);
        camera.LimitBottom.ShouldBe((12 * 16) - 32);

        root.Free();
    }

    [TestCase]
    public void Apply_AfterTheTilesChange_UpdatesTheLimits()
    {
        // Arrange
        var root = new Node2D();
        var tileMap = CreateTileMap(Vector2I.Zero, new Vector2I(9, 9));
        var camera = new Camera2D();
        var bounds = new CameraBounds2D().With(CameraBounds2D.PropertyName.TileMap, tileMap);
        camera.AddChild(bounds);
        root.AddChild(tileMap);
        root.AddChild(camera);
        TreeRoot.AddChild(root);

        // Act
        tileMap.SetCell(new Vector2I(19, 9), 0, Vector2I.Zero);
        bounds.Apply();

        // Assert
        Limits(camera).ShouldBe(new Rect2I(0, 0, 320, 160));

        root.Free();
    }

    [TestCase]
    public void SetBounds_And_SetTileMap_ApplyAtOnce()
    {
        // Arrange
        var root = new Node2D();
        var tileMap = CreateTileMap(Vector2I.Zero, new Vector2I(4, 4));
        var camera = new Camera2D();
        var bounds = new CameraBounds2D();
        camera.AddChild(bounds);
        root.AddChild(tileMap);
        root.AddChild(camera);
        TreeRoot.AddChild(root);

        // Act
        bounds.SetBounds(new Rect2(0f, 0f, 1000f, 500f));
        var fromBounds = Limits(camera);
        bounds.SetTileMap(tileMap);

        // Assert
        fromBounds.ShouldBe(new Rect2I(0, 0, 1000, 500));
        Limits(camera).ShouldBe(new Rect2I(0, 0, 80, 80));

        root.Free();
    }
}
