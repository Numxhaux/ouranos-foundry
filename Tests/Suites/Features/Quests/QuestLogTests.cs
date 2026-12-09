using System.Linq;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Quests.Nodes;
using Ouranos.Foundry.Features.Quests.Resources;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Quests;

[TestSuite]
[RequireGodotRuntime]
public class QuestLogTests
{
    private static (Node root, QuestTracker tracker, QuestLog log) CreateLog(
        bool showCompleted = true
    )
    {
        var root = new Node();
        var tracker = new QuestTracker();
        var log = new QuestLog()
            .With(QuestLog.PropertyName.Target, tracker)
            .With(QuestLog.PropertyName.ShowCompleted, showCompleted);
        root.AddChild(tracker);
        root.AddChild(log);
        return (root, tracker, log);
    }

    private static QuestDefinition MakeHunt()
    {
        return new QuestDefinition
        {
            Id = "hunt",
            Title = "The hunt",
            Objectives =
            [
                new ObjectiveDefinition
                {
                    Id = "wolves",
                    Description = "Slay wolves",
                    EventName = "enemy_defeated",
                    Target = 2,
                },
                new ObjectiveDefinition
                {
                    Id = "herb",
                    Description = "Find the herb",
                    EventName = "item_collected",
                },
            ],
        };
    }

    // A removed entry stays a child until the end of the frame.
    private static string[][] Lines(QuestLog log)
    {
        return
        [
            .. log.GetChildren()
                .Where(entry => !entry.IsQueuedForDeletion())
                .Select(entry => entry.GetChildren().Cast<Label>().Select(l => l.Text).ToArray()),
        ];
    }

    [TestCase]
    public void Ready_ShowsTheActiveQuestsWithTheirObjectives()
    {
        // Arrange
        var (root, tracker, log) = CreateLog();
        tracker.Start(MakeHunt());

        // Act
        log._Ready();

        // Assert
        Lines(log)
            .ShouldBe([
                ["The hunt", "Slay wolves 0/2", "Find the herb"],
            ]);

        root.Free();
    }

    [TestCase]
    public void QuestsChanged_UpdatesProgressAndDimsCompleteObjectives()
    {
        // Arrange
        var (root, tracker, log) = CreateLog();
        log._Ready();
        tracker.Start(MakeHunt());

        // Act
        tracker.Report("enemy_defeated");
        tracker.Report("item_collected");

        // Assert
        Lines(log)
            .ShouldBe([
                ["The hunt", "Slay wolves 1/2", "Find the herb"],
            ]);
        var entry = log.GetChildren().Last();
        entry.GetNode<Label>("wolves").Modulate.A.ShouldBe(1f);
        entry.GetNode<Label>("herb").Modulate.A.ShouldBe(0.5f);

        root.Free();
    }

    [TestCase]
    public void QuestCompleted_ListsItAsCompletedAfterTheActiveOnes()
    {
        // Arrange
        var (root, tracker, log) = CreateLog();
        log._Ready();
        tracker.Start(new QuestDefinition { Id = "arrive" });

        // Act
        tracker.Start(MakeHunt());

        // Assert
        Lines(log)
            .ShouldBe([
                ["The hunt", "Slay wolves 0/2", "Find the herb"],
                ["arrive (completed)"],
            ]);

        root.Free();
    }

    [TestCase]
    public void QuestCompleted_WhenNotShowingCompleted_RemovesIt()
    {
        // Arrange
        var (root, tracker, log) = CreateLog(showCompleted: false);
        log._Ready();

        // Act
        tracker.Start(new QuestDefinition { Id = "arrive" });

        // Assert
        Lines(log).ShouldBeEmpty();

        root.Free();
    }

    [TestCase]
    public void MonitorQuestTracker_WhenNull_ClearsTheLogAndStopsListening()
    {
        // Arrange
        var (root, tracker, log) = CreateLog();
        log._Ready();
        tracker.Start(MakeHunt());

        // Act
        log.MonitorQuestTracker(null);
        tracker.Report("enemy_defeated");

        // Assert
        Lines(log).ShouldBeEmpty();

        root.Free();
    }

    [TestCase]
    public void EnterTree_AfterLeavingTheTree_ShowsTheQuestsAgain()
    {
        // Arrange
        var (root, tracker, log) = CreateLog();
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(root);
        tracker.Start(MakeHunt());

        // Act
        root.RemoveChild(log);
        var shownWhileAway = Lines(log).Length;
        tracker.Report("enemy_defeated");
        root.AddChild(log);

        // Assert
        shownWhileAway.ShouldBe(0);
        Lines(log)
            .ShouldBe([
                ["The hunt", "Slay wolves 1/2", "Find the herb"],
            ]);

        root.Free();
    }

    [TestCase]
    public void FormatObjective_ShowsProgressOnlyForSeveralSteps()
    {
        // Arrange
        var counted = new ObjectiveDefinition { Id = "wolves", Target = 5 };
        var single = new ObjectiveDefinition { Id = "herb", Description = "Find the herb" };

        // Act
        var countedText = QuestLog.FormatObjective(counted, 2);
        var singleText = QuestLog.FormatObjective(single, 0);

        // Assert
        countedText.ShouldBe("wolves 2/5");
        singleText.ShouldBe("Find the herb");
    }
}
