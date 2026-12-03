using System;
using System.Linq;
using GdUnit4;
using Ouranos.Foundry.Core.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Core.Types;

// The watch list is global, so every test uses its own labels and disposes them.
[TestSuite]
public class DebugWatchesTests
{
    private static string? ValueOf(string label)
    {
        return DebugWatches.Read().FirstOrDefault(watch => watch.Label == label).Value;
    }

    [TestCase]
    public void Read_ReturnsTheCurrentFormattedValue()
    {
        // Arrange
        var health = 10f;
        using var _ = DebugWatches.Watch("dwt_health", () => health);

        // Act
        health = 7.5f;

        // Assert
        ValueOf("dwt_health").ShouldBe("7.5");
    }

    [TestCase]
    public void Dispose_RemovesTheWatch()
    {
        // Arrange
        var watch = DebugWatches.Watch("dwt_disposed", () => 1);

        // Act
        watch.Dispose();

        // Assert
        ValueOf("dwt_disposed").ShouldBeNull();
    }

    [TestCase]
    public void Unwatch_RemovesTheLabel()
    {
        // Arrange
        using var _ = DebugWatches.Watch("dwt_unwatched", () => 1);

        // Act
        DebugWatches.Unwatch("dwt_unwatched");

        // Assert
        ValueOf("dwt_unwatched").ShouldBeNull();
    }

    [TestCase]
    public void Watch_SameLabel_ReplacesTheGetterInPlace()
    {
        // Arrange
        using var first = DebugWatches.Watch("dwt_first", () => "a");
        using var second = DebugWatches.Watch("dwt_second", () => "b");

        // Act
        using var replacement = DebugWatches.Watch("dwt_first", () => "c");

        // Assert
        var labels = DebugWatches.Read().Select(watch => watch.Label).ToList();
        labels.IndexOf("dwt_first").ShouldBeLessThan(labels.IndexOf("dwt_second"));
        labels.Count(label => label == "dwt_first").ShouldBe(1);
        ValueOf("dwt_first").ShouldBe("c");
    }

    [TestCase]
    public void Read_GetterThrows_ShowsTheError()
    {
        // Arrange
        using var _ = DebugWatches.Watch("dwt_throws", () =>
            throw new InvalidOperationException("broken")
        );

        // Act & Assert
        ValueOf("dwt_throws").ShouldBe("<broken>");
    }
}
