using System.Linq;
using Godot;
using Ouranos.Foundry.Features.CharacterControllers.Nodes;

namespace Ouranos.Foundry.Demos.CharacterControllers;

/// <summary>
/// One player with five movement profiles to switch between, and an NPC that is moved
/// purely by code. The arena is built from <see cref="Obstacles"/>, which also become
/// the solid cells of the grid profile's pathfinder.
/// </summary>
public partial class CharacterControllersDemo : Node2D
{
    private const int CellSize = 32;
    private const float KnockbackForce = 700f;

    private static readonly Rect2I Arena = new(0, 2, 36, 18);

    // In cells: the outer walls, then ledges and pillars.
    private static readonly Rect2I[] Obstacles =
    [
        new(0, 2, 36, 1),
        new(0, 19, 36, 1),
        new(0, 3, 1, 16),
        new(35, 3, 1, 16),
        new(6, 15, 5, 1),
        new(14, 12, 4, 1),
        new(22, 15, 6, 1),
        new(9, 7, 3, 2),
        new(27, 8, 2, 4),
    ];

    [Export]
    public CharacterController2D? Player { get; private set; }

    [Export]
    public Node2D? Facing { get; private set; }

    [Export]
    public CharacterController2D? Npc { get; private set; }

    [Export]
    public Vector2[] PatrolPoints { get; private set; } = [new(272f, 560f), new(880f, 560f)];

    [Export]
    public Path2D? Track { get; private set; }

    [Export]
    public Container? ProfileButtons { get; private set; }

    [Export]
    public Label? Info { get; private set; }

    private MovementProfile2D[] _profiles = [];
    private int _patrolIndex;

    public override void _Ready()
    {
        if (Player is null || Npc is null)
        {
            GD.PushError("CharacterControllersDemo: Player and Npc must be assigned.");
            return;
        }

        _profiles = [.. Player.GetChildren().OfType<MovementProfile2D>()];
        BuildArena();

        for (var i = 0; i < _profiles.Length; i++)
        {
            var profile = _profiles[i];
            AddButton($"{i + 1}  {profile.Name}", () => Player.SetMovementProfile(profile));
        }

        AddButton("K  Knockback", Knockback);

        Player.MovementProfileChanged += OnProfileChanged;
        Player.VelocityChanged += OnVelocityChanged;
        Npc.TargetReached += Patrol;
        OnProfileChanged(null, Player.CurrentProfile!);
        Patrol();
    }

    public override void _ExitTree()
    {
        if (Player is not null)
        {
            Player.MovementProfileChanged -= OnProfileChanged;
            Player.VelocityChanged -= OnVelocityChanged;
        }

        if (Npc is not null)
        {
            Npc.TargetReached -= Patrol;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventKey { Pressed: true, Echo: false, Keycode: Key.K }:
            case InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.X }:
                Knockback();
                break;
            case InputEventKey { Pressed: true, Echo: false } key:
                SelectProfile(key.Keycode - Key.Key1);
                break;
            case InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.RightShoulder }:
                CycleProfile(1);
                break;
            case InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.LeftShoulder }:
                CycleProfile(-1);
                break;
        }
    }

    public override void _Draw()
    {
        var faint = new Color(1f, 1f, 1f, 0.12f);
        if (Track?.Curve is { } curve)
        {
            DrawPolyline(curve.GetBakedPoints(), faint, 2f);
        }

        if (Player?.CurrentProfile is not GridMovement2D)
        {
            return;
        }

        for (var x = Arena.Position.X; x <= Arena.End.X; x++)
        {
            DrawLine(
                new Vector2(x, Arena.Position.Y) * CellSize,
                new Vector2(x, Arena.End.Y) * CellSize,
                faint
            );
        }

        for (var y = Arena.Position.Y; y <= Arena.End.Y; y++)
        {
            DrawLine(
                new Vector2(Arena.Position.X, y) * CellSize,
                new Vector2(Arena.End.X, y) * CellSize,
                faint
            );
        }
    }

    private static string HintFor(MovementProfile2D profile)
    {
        return profile switch
        {
            KineticMovement2D => "Move: thrust, then drift · Click: fly there",
            GridMovement2D => "Move: step from tile to tile · Click: find a path there",
            RailMovement2D => "Rides the track by itself · Move: lean to either side of it",
            PlatformerMovement2D =>
                "Left/right: run · Space or gamepad A: jump, hold to jump higher, again for a double jump",
            _ => "Move: arrow keys, d-pad or left stick · Click or drag: walk there",
        };
    }

    // Walls for the physics, and the same cells marked solid for the grid profile's pathfinder.
    private void BuildArena()
    {
        var pathfinder = new AStarGrid2D
        {
            Region = Arena,
            DiagonalMode = AStarGrid2D.DiagonalModeEnum.Never,
        };
        pathfinder.Update();

        foreach (var cells in Obstacles)
        {
            pathfinder.FillSolidRegion(cells);

            var size = (Vector2)cells.Size * CellSize;
            var wall = new StaticBody2D
            {
                Position = (Vector2)cells.Position * CellSize + size / 2f,
            };
            wall.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = size } });
            wall.AddChild(
                new ColorRect
                {
                    Position = -size / 2f,
                    Size = size,
                    Color = new Color(0.3f, 0.32f, 0.38f),
                }
            );
            AddChild(wall);
        }

        foreach (var grid in _profiles.OfType<GridMovement2D>())
        {
            grid.SetPathfinder(pathfinder);
        }
    }

    private void AddButton(string text, System.Action onPressed)
    {
        // No focus, so the keys that move the character don't also walk through the buttons.
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));
        ProfileButtons?.AddChild(button);
    }

    private void SelectProfile(long index)
    {
        if (index >= 0 && index < _profiles.Length)
        {
            Player?.SetMovementProfile(_profiles[index]);
        }
    }

    private void CycleProfile(int step)
    {
        var current = System.Array.IndexOf(_profiles, Player?.CurrentProfile);
        SelectProfile(Mathf.PosMod(current + step, _profiles.Length));
    }

    // Away from the mouse cursor. Grid and rail movement ignore it.
    private void Knockback()
    {
        if (Player is not null)
        {
            var away = GetGlobalMousePosition().DirectionTo(Player.GlobalPosition);
            Player.ApplyExternalForce(away * KnockbackForce);
        }
    }

    private void Patrol()
    {
        if (PatrolPoints.Length > 0)
        {
            _patrolIndex = (_patrolIndex + 1) % PatrolPoints.Length;
            Npc?.MoveTo(PatrolPoints[_patrolIndex]);
        }
    }

    private void OnProfileChanged(MovementProfile2D? previous, MovementProfile2D current)
    {
        if (Info is not null)
        {
            Info.Text = $"{current.Name}: {HintFor(current)}";
        }

        QueueRedraw();
    }

    private void OnVelocityChanged(Vector2 velocity)
    {
        if (Facing is not null && velocity.Length() > 1f)
        {
            Facing.Rotation = velocity.Angle();
        }
    }
}
