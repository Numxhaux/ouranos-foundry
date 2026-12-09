using System.Collections.Generic;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.Quests.Nodes;
using Ouranos.Foundry.Features.Quests.Resources;
using Ouranos.Foundry.Features.Quests.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Quests;

[TestSuite]
[RequireGodotRuntime]
public class AchievementTrackerTests
{
    /// <summary>
    /// "first_blood" (1 enemy), "wolfsbane" (3 wolves) and "rich" (reach 100 gold).
    /// </summary>
    private static (AchievementTracker tracker, List<string> log) CreateTracker()
    {
        var log = new List<string>();
        var tracker = new AchievementTracker().With(
            AchievementTracker.PropertyName.Achievements,
            new Godot.Collections.Array<AchievementDefinition>
            {
                new() { Id = "first_blood", EventName = "enemy_defeated" },
                new()
                {
                    Id = "wolfsbane",
                    EventName = "enemy_defeated",
                    Subject = "wolf",
                    Target = 3,
                },
                new()
                {
                    Id = "rich",
                    EventName = "gold_changed",
                    Mode = ObjectiveMode.Reach,
                    Target = 100,
                },
            }
        );
        tracker.AchievementProgressed += (achievement, progress) =>
            log.Add($"Progressed({achievement.Id},{progress})");
        tracker.AchievementUnlocked += achievement => log.Add($"Unlocked({achievement.Id})");
        tracker.AchievementsChanged += () => log.Add("Changed");
        return (tracker, log);
    }

    [TestCase]
    public void Report_MovesEveryMatchingAchievementOn()
    {
        // Arrange
        var (tracker, log) = CreateTracker();

        // Act
        tracker.Report("enemy_defeated", "wolf");

        // Assert
        tracker.IsUnlocked("first_blood").ShouldBeTrue();
        tracker.IsUnlocked("wolfsbane").ShouldBeFalse();
        tracker.GetProgress("wolfsbane").ShouldBe(1f);
        log.ShouldBe([
            "Progressed(first_blood,1)",
            "Unlocked(first_blood)",
            "Progressed(wolfsbane,1)",
            "Changed",
        ]);

        tracker.Free();
    }

    [TestCase]
    public void Report_WhenAlreadyUnlocked_DoesNotUnlockAgain()
    {
        // Arrange
        var (tracker, log) = CreateTracker();
        tracker.Report("enemy_defeated", "boar");
        log.Clear();

        // Act
        tracker.Report("enemy_defeated", "boar");

        // Assert
        log.ShouldBeEmpty();

        tracker.Free();
    }

    [TestCase]
    public void Report_WhenReaching_UnlocksAtTheTarget()
    {
        // Arrange
        var (tracker, _) = CreateTracker();

        // Act
        tracker.Report("gold_changed", 80);
        tracker.Report("gold_changed", 30);
        var before = tracker.IsUnlocked("rich");
        tracker.Report("gold_changed", 100);

        // Assert
        before.ShouldBeFalse();
        tracker.IsUnlocked("rich").ShouldBeTrue();

        tracker.Free();
    }

    [TestCase]
    public void Unlock_UnlocksOnceWhateverTheProgress()
    {
        // Arrange
        var (tracker, log) = CreateTracker();

        // Act
        var unlocked = tracker.Unlock("wolfsbane");
        var again = tracker.Unlock("wolfsbane");
        var unknown = tracker.Unlock("pacifist");

        // Assert
        unlocked.ShouldBeTrue();
        again.ShouldBeFalse();
        unknown.ShouldBeFalse();
        tracker.GetProgress("wolfsbane").ShouldBe(3f);
        log.ShouldBe(["Unlocked(wolfsbane)", "Changed"]);

        tracker.Free();
    }

    [TestCase]
    public void IsUnlocked_WhenTheAchievementIsUnknown_IsFalse()
    {
        // Arrange
        var (tracker, _) = CreateTracker();

        // Act
        var unlocked = tracker.IsUnlocked("pacifist");

        // Assert
        unlocked.ShouldBeFalse();
        tracker.GetProgress("pacifist").ShouldBe(0f);

        tracker.Free();
    }

    [TestCase]
    public void EventBus_WhileInTheTree_ReportsNamedEvents()
    {
        // Arrange
        var (tracker, _) = CreateTracker();
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(tracker);

        // Act
        EventBus.Publish(new NamedEvent("enemy_defeated", "wolf"));

        // Assert
        tracker.IsUnlocked("first_blood").ShouldBeTrue();

        tracker.Free();
    }

    [TestCase]
    public void SaveAndLoad_RestoresProgressWithoutUnlockingAgain()
    {
        // Arrange
        var (tracker, _) = CreateTracker();
        tracker.Report("enemy_defeated", "wolf");
        tracker.Report("gold_changed", 40);
        var data = tracker.Save();
        var (restored, log) = CreateTracker();

        // Act
        restored.Load(data);

        // Assert
        restored.IsUnlocked("first_blood").ShouldBeTrue();
        restored.GetProgress("wolfsbane").ShouldBe(1f);
        restored.GetProgress("rich").ShouldBe(40f);
        log.ShouldBe(["Changed"]);

        tracker.Free();
        restored.Free();
    }

    [TestCase]
    public void Load_WhenTheSaveLacksAnAchievement_StartsItOver()
    {
        // Arrange
        var (tracker, _) = CreateTracker();
        tracker.Report("enemy_defeated", "wolf");

        // Act
        tracker.Load([]);

        // Assert
        tracker.IsUnlocked("first_blood").ShouldBeFalse();
        tracker.GetProgress("wolfsbane").ShouldBe(0f);

        tracker.Free();
    }
}
