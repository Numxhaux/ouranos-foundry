using Godot;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.Persistence.Nodes;
using Ouranos.Foundry.Features.Quests.Nodes;
using Ouranos.Foundry.Features.Quests.Resources;

namespace Ouranos.Foundry.Demos.Quests;

/// <summary>
/// The buttons only publish events on the <see cref="EventBus"/>, the way combat, loot and
/// a wallet would. A <see cref="QuestTracker"/> and an <see cref="AchievementTracker"/>
/// listen to the bus, and both save and load through a <see cref="SaveManager"/>.
/// </summary>
public partial class QuestsDemo : Control
{
    private const string Slot = "demo";
    private const int Wage = 40;

    [Export]
    public QuestTracker? Quests { get; private set; }

    [Export]
    public AchievementTracker? Achievements { get; private set; }

    [Export]
    public SaveManager? Saves { get; private set; }

    [Export]
    public Container? ActionButtons { get; private set; }

    [Export]
    public Container? AchievementList { get; private set; }

    [Export]
    public RichTextLabel? EventLog { get; private set; }

    private int _gold;

    public override void _Ready()
    {
        if (Quests is null || Achievements is null || Saves is null)
        {
            GD.PushError("QuestsDemo: Quests, Achievements and Saves must be assigned.");
            return;
        }

        AddButton("Slay a wolf", () => Publish("enemy_defeated", "wolf"));
        AddButton("Slay a boar", () => Publish("enemy_defeated", "boar"));
        AddButton("Pick a herb", () => Publish("item_collected", "herb"));
        AddButton($"Earn {Wage} gold", () => Publish("gold_changed", _gold += Wage));
        AddButton("Save", () => Saves.Save(Slot));
        AddButton("Load", () => Saves.Load(Slot));
        AddButton("Start over", () => GetTree().ReloadCurrentScene());

        Quests.ObjectiveCompleted += OnObjectiveCompleted;
        Quests.QuestCompleted += OnQuestCompleted;
        Achievements.AchievementUnlocked += OnAchievementUnlocked;
        Achievements.AchievementsChanged += RefreshAchievements;
        RefreshAchievements();
    }

    public override void _ExitTree()
    {
        if (Quests is not null)
        {
            Quests.ObjectiveCompleted -= OnObjectiveCompleted;
            Quests.QuestCompleted -= OnQuestCompleted;
        }

        if (Achievements is not null)
        {
            Achievements.AchievementUnlocked -= OnAchievementUnlocked;
            Achievements.AchievementsChanged -= RefreshAchievements;
        }
    }

    private void Publish(string name, Variant payload)
    {
        Log($"Event: {name} ({payload})");
        EventBus.Publish(new NamedEvent(name, payload));
    }

    private void OnObjectiveCompleted(QuestDefinition quest, ObjectiveDefinition objective)
    {
        Log($"Objective done: {objective.Description}.");
    }

    private void OnQuestCompleted(QuestDefinition quest)
    {
        Log($"Quest completed: {quest.Title}!");
    }

    private void OnAchievementUnlocked(AchievementDefinition achievement)
    {
        Log($"Achievement unlocked: {achievement.Title}!");
    }

    private void RefreshAchievements()
    {
        if (Achievements is null || AchievementList is null)
        {
            return;
        }

        foreach (var child in AchievementList.GetChildren())
        {
            child.QueueFree();
        }

        foreach (var achievement in Achievements.Achievements)
        {
            var state = Achievements.IsUnlocked(achievement.Id)
                ? "unlocked"
                : $"{Achievements.GetProgress(achievement.Id):0}/{achievement.Target:0}";
            AchievementList.AddChild(
                new Label { Text = $"{achievement.Title}: {achievement.Description} ({state})" }
            );
        }
    }

    private void Log(string message)
    {
        EventLog?.AppendText(message + "\n");
    }

    private void AddButton(string text, System.Action onPressed)
    {
        var button = new Button { Text = text };
        button.Connect(BaseButton.SignalName.Pressed, Callable.From(onPressed));
        ActionButtons?.AddChild(button);
    }
}
