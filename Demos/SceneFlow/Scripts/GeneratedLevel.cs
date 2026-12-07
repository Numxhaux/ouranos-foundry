using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.SceneFlow.Nodes;

namespace Ouranos.Foundry.Demos.SceneFlow;

/// <summary>
/// The demo's game scene. It reads which level to build from the scene change's data, and
/// holds the reveal while it "generates" that level on a worker thread, so the fade lifts on
/// a finished level rather than an empty one.
/// </summary>
public partial class GeneratedLevel : Control
{
    private const string LevelKey = "level";
    private const ulong LevelSalt = 9400;
    private const int GenerationMsec = 1200;

    [Export]
    public Label? Hint { get; private set; }

    [Export]
    public Button? NextLevel { get; private set; }

    private SceneManager? _scenes;
    private int _level = 1;

    public override async void _Ready()
    {
        // The demo's loop has its own manager; Find is the one to use with a single autoload.
        _scenes = SceneFlowDemo.LoopOf(this)?.Scenes ?? SceneManager.Find(GetTree());
        if (_scenes is not null && _scenes.SceneData.TryGetValue(LevelKey, out var value))
        {
            _level = value.AsInt32();
        }

        Hint?.Text = $"Level {_level}. Esc pauses.";
        NextLevel?.Pressed += OnNextLevelPressed;

        _scenes?.HoldReveal();
        var level = _level;
        var size = GetViewportRect().Size;
        var blocks = await Task.Run(() => Generate(level, size));
        if (!IsInstanceValid(this))
        {
            return;
        }

        foreach (var block in blocks)
        {
            var rect = new ColorRect { Position = block.Position, Size = block.Size };
            rect.Color = new Color(0.2f, 0.4f, 0.28f);
            AddChild(rect);
            MoveChild(rect, 1);
        }

        _scenes?.ReleaseReveal();
    }

    public override void _ExitTree()
    {
        NextLevel?.Pressed -= OnNextLevelPressed;
    }

    private void OnNextLevelPressed()
    {
        _scenes?.ChangeScene(SceneFilePath, data: new() { [LevelKey] = _level + 1 });
    }

    // Runs on a worker thread: no scene tree access here.
    private static async Task<List<Rect2>> Generate(int level, Vector2 size)
    {
        await Task.Delay(GenerationMsec);
        var rng = new SeededRng((ulong)level, LevelSalt);
        var blocks = new List<Rect2>();
        for (var i = 0; i < 12 + level * 4; i++)
        {
            var blockSize = new Vector2(rng.NextFloat(40, 160), rng.NextFloat(40, 160));
            var position = new Vector2(rng.NextFloat(0, size.X), rng.NextFloat(0, size.Y));
            blocks.Add(new Rect2(position, blockSize));
        }

        return blocks;
    }
}
