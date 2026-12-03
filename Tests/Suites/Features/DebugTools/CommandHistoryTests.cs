using GdUnit4;
using Ouranos.Foundry.Features.DebugTools.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.DebugTools;

[TestSuite]
public class CommandHistoryTests
{
    private static CommandHistory MakeHistory(params string[] lines)
    {
        var history = new CommandHistory(capacity: 3);
        foreach (var line in lines)
        {
            history.Add(line);
        }

        return history;
    }

    [TestCase]
    public void Previous_WalksBackToTheOldestLine()
    {
        // Arrange
        var history = MakeHistory("a", "b");

        // Act & Assert
        history.Previous("").ShouldBe("b");
        history.Previous("").ShouldBe("a");
        history.Previous("").ShouldBeNull();
    }

    [TestCase]
    public void Next_PastTheNewest_RestoresTheDraft()
    {
        // Arrange
        var history = MakeHistory("a", "b");
        history.Previous("typing");
        history.Previous("");

        // Act & Assert
        history.Next().ShouldBe("b");
        history.Next().ShouldBe("typing");
        history.Next().ShouldBeNull();
    }

    [TestCase]
    public void Add_SkipsBlankLinesAndRepeats()
    {
        // Act
        var history = MakeHistory("a", "a", " ", "b", "a");

        // Assert
        history.Lines.ShouldBe(["a", "b", "a"]);
    }

    [TestCase]
    public void Add_PastCapacity_DropsTheOldest()
    {
        // Act
        var history = MakeHistory("a", "b", "c", "d");

        // Assert
        history.Lines.ShouldBe(["b", "c", "d"]);
    }

    [TestCase]
    public void Add_ResetsTheCursor()
    {
        // Arrange
        var history = MakeHistory("a", "b");
        history.Previous("");
        history.Previous("");

        // Act
        history.Add("c");

        // Assert
        history.Previous("").ShouldBe("c");
    }
}
