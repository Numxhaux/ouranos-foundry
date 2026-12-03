using System.Collections.Generic;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.SceneFlow.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.SceneFlow;

[TestSuite]
[RequireGodotRuntime]
public class SplashSequenceTests
{
    // Each splash: 0.5 s fade in, 1 s hold, 0.5 s fade out.
    private static (SplashSequence splash, List<string> log) CreateSplash(int count = 2)
    {
        var splash = new SplashSequence()
            .With(SplashSequence.PropertyName.Duration, 1f)
            .With(SplashSequence.PropertyName.FadeDuration, 0.5f);
        for (var i = 0; i < count; i++)
        {
            splash.AddChild(new Control { Name = $"Splash{i}" });
        }

        var log = new List<string>();
        splash.SplashStarted += index => log.Add($"Started({index})");
        splash.Finished += () => log.Add("Finished");
        splash._Ready();
        return (splash, log);
    }

    private static Control SplashAt(SplashSequence splash, int index)
    {
        return splash.GetChild<Control>(index);
    }

    [TestCase]
    public void Ready_HidesEverySplash()
    {
        // Arrange & Act
        var (splash, _) = CreateSplash();

        // Assert
        SplashAt(splash, 0).Visible.ShouldBeFalse();
        SplashAt(splash, 1).Visible.ShouldBeFalse();

        splash.Free();
    }

    [TestCase]
    public void Process_FirstFrame_ShowsTheFirstSplashTransparent()
    {
        // Arrange
        var (splash, log) = CreateSplash();

        // Act
        splash._Process(0.016);

        // Assert
        splash.CurrentIndex.ShouldBe(0);
        SplashAt(splash, 0).Visible.ShouldBeTrue();
        SplashAt(splash, 0).Modulate.A.ShouldBe(0f);
        log.ShouldBe(["Started(0)"]);

        splash.Free();
    }

    [TestCase]
    public void Process_DuringTheHold_ShowsTheSplashOpaque()
    {
        // Arrange
        var (splash, _) = CreateSplash();
        splash._Process(0);

        // Act
        splash._Process(1.0);

        // Assert
        SplashAt(splash, 0).Modulate.A.ShouldBe(1f);

        splash.Free();
    }

    [TestCase]
    public void Process_AfterFadeHoldAndFade_MovesToTheNextSplash()
    {
        // Arrange
        var (splash, log) = CreateSplash();
        splash._Process(0);

        // Act
        splash._Process(2.0);

        // Assert
        splash.CurrentIndex.ShouldBe(1);
        SplashAt(splash, 0).Visible.ShouldBeFalse();
        SplashAt(splash, 1).Visible.ShouldBeTrue();
        log.ShouldBe(["Started(0)", "Started(1)"]);

        splash.Free();
    }

    [TestCase]
    public void Process_AfterTheLastSplash_EmitsFinishedOnce()
    {
        // Arrange
        var (splash, log) = CreateSplash();
        splash._Process(0);
        splash._Process(2.0);

        // Act
        splash._Process(2.0);
        splash._Process(2.0);

        // Assert
        splash.IsFinished.ShouldBeTrue();
        splash.CurrentIndex.ShouldBe(-1);
        log.ShouldBe(["Started(0)", "Started(1)", "Finished"]);

        splash.Free();
    }

    [TestCase]
    public void Process_WithoutChildren_FinishesOnTheFirstFrame()
    {
        // Arrange
        var (splash, log) = CreateSplash(count: 0);

        // Act
        splash._Process(0.016);

        // Assert
        log.ShouldBe(["Finished"]);

        splash.Free();
    }

    [TestCase]
    public void Skip_DuringTheHold_FadesOutOverTheFullFade()
    {
        // Arrange
        var (splash, _) = CreateSplash();
        splash._Process(0);
        splash._Process(1.0);

        // Act
        splash.Skip();
        splash._Process(0.25);

        // Assert
        splash.CurrentIndex.ShouldBe(0);
        SplashAt(splash, 0).Modulate.A.ShouldBe(0.5f, 0.001f);
        splash._Process(0.3);
        splash.CurrentIndex.ShouldBe(1);

        splash.Free();
    }

    [TestCase]
    public void Skip_DuringTheFadeIn_FadesOutFromTheCurrentAlpha()
    {
        // Arrange
        var (splash, _) = CreateSplash();
        splash._Process(0);
        splash._Process(0.1); // alpha 0.2

        // Act
        splash.Skip();
        splash._Process(0.11);

        // Assert
        splash.CurrentIndex.ShouldBe(1);

        splash.Free();
    }

    [TestCase]
    public void UnhandledInput_KeyPress_SkipsTheCurrentSplash()
    {
        // Arrange
        var (splash, _) = CreateSplash();
        splash._Process(0);
        splash._Process(1.0);
        using var key = new InputEventKey { Pressed = true, Keycode = Key.Space };

        // Act
        splash._UnhandledInput(key);
        splash._Process(0.51);

        // Assert
        splash.CurrentIndex.ShouldBe(1);

        splash.Free();
    }

    [TestCase]
    public void UnhandledInput_WhenSkipOnInputIsOff_IsIgnored()
    {
        // Arrange
        var (splash, _) = CreateSplash();
        splash.With(SplashSequence.PropertyName.SkipOnInput, false);
        splash._Process(0);
        splash._Process(1.0);
        using var key = new InputEventKey { Pressed = true, Keycode = Key.Space };

        // Act
        splash._UnhandledInput(key);
        splash._Process(0.51);

        // Assert
        splash.CurrentIndex.ShouldBe(0);

        splash.Free();
    }

    [TestCase]
    public void SkipAll_EndsTheSequence()
    {
        // Arrange
        var (splash, log) = CreateSplash();
        splash._Process(0);

        // Act
        splash.SkipAll();

        // Assert
        splash.IsFinished.ShouldBeTrue();
        SplashAt(splash, 0).Visible.ShouldBeFalse();
        log.ShouldBe(["Started(0)", "Finished"]);

        splash.Free();
    }
}
