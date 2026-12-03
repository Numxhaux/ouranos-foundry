using System;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Core.Utils;

[TestSuite]
public class DebugArgumentsTests
{
    private enum Mood
    {
        Calm,
        Angry,
    }

    [TestCase]
    public void Split_OnWhitespace_ReturnsWords()
    {
        // Act
        var parts = DebugArguments.Split("  give   sword\t2 ");

        // Assert
        parts.ShouldBe(["give", "sword", "2"]);
    }

    [TestCase]
    public void Split_WithQuotes_GroupsWords()
    {
        // Act
        var parts = DebugArguments.Split("say \"hello there\" 'it is' x");

        // Assert
        parts.ShouldBe(["say", "hello there", "it is", "x"]);
    }

    [TestCase]
    public void Split_WithEscapes_KeepsEscapedCharacters()
    {
        // Act
        var parts = DebugArguments.Split("say \"a \\\"quote\\\"\" b\\ c");

        // Assert
        parts.ShouldBe(["say", "a \"quote\"", "b c"]);
    }

    [TestCase]
    public void Split_WithEmptyQuotes_ReturnsEmptyArgument()
    {
        // Act
        var parts = DebugArguments.Split("name \"\"");

        // Assert
        parts.ShouldBe(["name", ""]);
    }

    [TestCase]
    public void Split_WithUnclosedQuote_RunsToEnd()
    {
        // Act
        var parts = DebugArguments.Split("say \"hello there");

        // Assert
        parts.ShouldBe(["say", "hello there"]);
    }

    [TestCase]
    public void Split_WhenBlank_ReturnsNothing()
    {
        // Act & Assert
        DebugArguments.Split("   ").ShouldBeEmpty();
        DebugArguments.Split("").ShouldBeEmpty();
    }

    [TestCase]
    public void TryConvert_SupportedTypes_Convert()
    {
        // Assert
        Convert("hi", typeof(string)).ShouldBe("hi");
        Convert("-3", typeof(int)).ShouldBe(-3);
        Convert("9000000000", typeof(long)).ShouldBe(9000000000L);
        Convert("7", typeof(ulong)).ShouldBe(7UL);
        Convert("1.5", typeof(float)).ShouldBe(1.5f);
        Convert("2.25", typeof(double)).ShouldBe(2.25);
        Convert("angry", typeof(Mood)).ShouldBe(Mood.Angry);
        Convert("CALM", typeof(Mood)).ShouldBe(Mood.Calm);
        Convert("3,4", typeof(Vector2)).ShouldBe(new Vector2(3, 4));
        Convert("(1.5, -2)", typeof(Vector2)).ShouldBe(new Vector2(1.5f, -2));
        Convert("1,2,3", typeof(Vector3)).ShouldBe(new Vector3(1, 2, 3));
        Convert("5,6", typeof(Vector2I)).ShouldBe(new Vector2I(5, 6));
        Convert("5,6,7", typeof(Vector3I)).ShouldBe(new Vector3I(5, 6, 7));
        Convert("4", typeof(int?)).ShouldBe(4);
    }

    [TestCase]
    public void TryConvert_Bools_AcceptOnOffWords()
    {
        // Assert
        foreach (var text in new[] { "true", "on", "YES", "1" })
        {
            Convert(text, typeof(bool)).ShouldBe(true);
        }

        foreach (var text in new[] { "false", "Off", "no", "0" })
        {
            Convert(text, typeof(bool)).ShouldBe(false);
        }
    }

    [TestCase]
    public void TryConvert_InvalidText_Fails()
    {
        // Assert
        Fails("abc", typeof(int)).ShouldBeTrue();
        Fails("1.5", typeof(int)).ShouldBeTrue();
        Fails("maybe", typeof(bool)).ShouldBeTrue();
        Fails("sleepy", typeof(Mood)).ShouldBeTrue();
        Fails("1", typeof(Vector2)).ShouldBeTrue();
        Fails("1,x", typeof(Vector2)).ShouldBeTrue();
        Fails("1.5,2", typeof(Vector2I)).ShouldBeTrue();
        Fails("text", typeof(Uri)).ShouldBeTrue();
    }

    [TestCase]
    public void Format_Values_AreReadable()
    {
        // Assert
        DebugArguments.Format(null).ShouldBe("");
        DebugArguments.Format(true).ShouldBe("true");
        DebugArguments.Format(1.23456f).ShouldBe("1.235");
        DebugArguments.Format(2.0).ShouldBe("2");
        DebugArguments.Format(12).ShouldBe("12");
        DebugArguments.Format("x").ShouldBe("x");
    }

    private static object? Convert(string text, Type type)
    {
        DebugArguments.TryConvert(text, type, out var value).ShouldBeTrue();
        return value;
    }

    private static bool Fails(string text, Type type)
    {
        return !DebugArguments.TryConvert(text, type, out _);
    }
}
