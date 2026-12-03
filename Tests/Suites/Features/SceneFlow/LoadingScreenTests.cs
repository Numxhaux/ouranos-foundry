using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.SceneFlow.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.SceneFlow;

[TestSuite]
[RequireGodotRuntime]
public class LoadingScreenTests
{
    private static (LoadingScreen screen, ProgressBar bar) CreateScreen(float fillSpeed)
    {
        var bar = new ProgressBar();
        var screen = new LoadingScreen()
            .With(LoadingScreen.PropertyName.ProgressBar, bar)
            .With(LoadingScreen.PropertyName.FillSpeed, fillSpeed);
        screen.AddChild(bar);
        return (screen, bar);
    }

    [TestCase]
    public void SetProgress_WithoutFillSpeed_FillsTheBarAtOnce()
    {
        // Arrange
        var (screen, bar) = CreateScreen(fillSpeed: 0f);

        // Act
        screen.SetProgress(0.4f);

        // Assert
        bar.Ratio.ShouldBe(0.4, 0.001);

        screen.Free();
    }

    [TestCase]
    public void Process_WithFillSpeed_EasesTheBarTowardTheProgress()
    {
        // Arrange
        var (screen, bar) = CreateScreen(fillSpeed: 2f);
        screen.SetProgress(1f);

        // Act
        screen._Process(0.25);

        // Assert
        screen.DisplayedProgress.ShouldBe(0.5f, 0.001f);
        bar.Ratio.ShouldBe(0.5, 0.01);

        screen.Free();
    }

    [TestCase]
    public void Process_WithStepsSmallerThanTheBarsStep_StillFills()
    {
        // Arrange: 1 ms frames move 0.002 each, below the bar's 0.01 step.
        var (screen, bar) = CreateScreen(fillSpeed: 2f);
        screen.SetProgress(1f);

        // Act
        for (var i = 0; i < 100; i++)
        {
            screen._Process(0.001);
        }

        // Assert
        bar.Ratio.ShouldBe(0.2, 0.011);

        screen.Free();
    }

    [TestCase]
    public void SetProgress_OutOfRange_IsClamped()
    {
        // Arrange
        var (screen, _) = CreateScreen(fillSpeed: 0f);

        // Act
        screen.SetProgress(3f);

        // Assert
        screen.Progress.ShouldBe(1f);

        screen.Free();
    }
}
