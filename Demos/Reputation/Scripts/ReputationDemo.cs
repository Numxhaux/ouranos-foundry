using System.Collections.Generic;
using Godot;
using Ouranos.Foundry.Features.Persistence.Nodes;
using Ouranos.Foundry.Features.Reputation.Nodes;
using Ouranos.Foundry.Features.Reputation.Resources;

namespace Ouranos.Foundry.Demos.Reputation;

/// <summary>
/// A region, two cities and three characters. Helping or wronging one scope moves it fully
/// and the scopes above and below it partly, and leaves the other city alone. Pinning holds
/// a scope still, and the standings save and load through a <see cref="SaveManager"/>.
/// </summary>
public partial class ReputationDemo : Control
{
    private const string Slot = "demo";
    private const float Deed = 10f;
    private const float PinnedValue = 50f;

    [Export]
    public ReputationManager? Reputation { get; private set; }

    [Export]
    public SaveManager? Saves { get; private set; }

    /// <summary>Gates the offer line, the way a game would gate dialogue or prices.</summary>
    [Export]
    public ReputationCondition? Discount { get; private set; }

    [Export]
    public GridContainer? ScopeGrid { get; private set; }

    [Export]
    public Label? OfferLabel { get; private set; }

    [Export]
    public Container? ActionButtons { get; private set; }

    [Export]
    public RichTextLabel? EventLog { get; private set; }

    private readonly Dictionary<StringName, (Label Standing, Label Tier)> _rows = [];

    public override void _Ready()
    {
        if (Reputation is null || Saves is null || ScopeGrid is null)
        {
            GD.PushError("ReputationDemo: Reputation, Saves and ScopeGrid must be assigned.");
            return;
        }

        foreach (var scope in Reputation.Scopes)
        {
            AddRow(scope);
        }

        AddButton(ActionButtons, "Save", () => Saves.Save(Slot));
        AddButton(ActionButtons, "Load", () => Saves.Load(Slot));

        Reputation.ReputationChanged += OnReputationChanged;
        Reputation.TierChanged += OnTierChanged;
        Refresh();
    }

    public override void _ExitTree()
    {
        if (Reputation is not null)
        {
            Reputation.ReputationChanged -= OnReputationChanged;
            Reputation.TierChanged -= OnTierChanged;
        }
    }

    private void AddRow(ReputationScopeDefinition scope)
    {
        if (Reputation is null || ScopeGrid is null)
        {
            return;
        }

        var depth = 0;
        for (var parent = scope.Parent; parent is not null; parent = parent.Parent)
        {
            depth++;
        }

        var row = (Standing: new Label(), Tier: new Label());
        _rows[scope.Id] = row;
        ScopeGrid.AddChild(new Label { Text = new string(' ', depth * 6) + scope.DisplayName });
        ScopeGrid.AddChild(row.Standing);
        ScopeGrid.AddChild(row.Tier);

        var buttons = new HBoxContainer();
        ScopeGrid.AddChild(buttons);
        AddButton(buttons, $"Help +{Deed}", () => Reputation.Change(scope.Id, Deed, "a favour"));
        AddButton(buttons, $"Wrong −{Deed}", () => Reputation.Change(scope.Id, -Deed, "a slight"));
        AddButton(buttons, $"Pin at {PinnedValue} / unpin", () =>
        {
            if (Reputation.IsPinned(scope.Id))
            {
                Reputation.Unpin(scope.Id);
            }
            else
            {
                Reputation.Pin(scope.Id, PinnedValue);
            }

            // The pinned marker changes even when the standing does not.
            Refresh();
        });
    }

    private void OnReputationChanged(
        StringName scope,
        float previous,
        float current,
        Variant source
    )
    {
        // Pins, unpins and loads have no source.
        var reason = source.VariantType == Variant.Type.Nil ? "" : $" ({source.AsString()})";
        Log($"{scope}: {previous:0.##} → {current:0.##}{reason}");
        Refresh();
    }

    private void OnTierChanged(
        StringName scope,
        ReputationTierDefinition previous,
        ReputationTierDefinition current
    )
    {
        Log($"[b]{scope} is now {current.DisplayName}[/b] (was {previous.DisplayName})");
    }

    private void Refresh()
    {
        if (Reputation is null)
        {
            return;
        }

        foreach (var (scope, row) in _rows)
        {
            var pinned = Reputation.IsPinned(scope) ? " (pinned)" : "";
            row.Standing.Text = $"{Reputation.GetStanding(scope):0.##}{pinned}";
            row.Tier.Text = Reputation.GetTier(scope)?.DisplayName ?? "";
        }

        if (OfferLabel is not null && Discount is not null)
        {
            OfferLabel.Text = Discount.IsMet(Reputation)
                ? "Mira: \"For a friend? Half price.\""
                : "Mira: \"Full price, stranger.\" (Friendly or better with Mira unlocks a discount.)";
        }
    }

    private void Log(string message)
    {
        EventLog?.AppendText(message + "\n");
    }

    private static void AddButton(Node? parent, string text, System.Action onPressed)
    {
        var button = new Button { Text = text };
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));
        parent?.AddChild(button);
    }
}
