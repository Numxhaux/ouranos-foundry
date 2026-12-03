using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Attributes;
using Ouranos.Foundry.Core.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Core.Types;

// The registry is global, so every test uses its own command names and disposes them.
[TestSuite]
public class DebugCommandsTests
{
    public enum Element
    {
        Fire,
        Frost,
        Fungus,
    }

    [TestCase]
    public void Execute_TypedArguments_AreConverted()
    {
        // Arrange
        var calls = new List<string>();
        using var _ = DebugCommands.Register(
            "dct_give",
            "Give an item.",
            (string item, int count, float quality, bool cursed, Element element, Vector2 at) =>
                calls.Add($"{item} {count} {quality} {cursed} {element} {at}")
        );

        // Act
        var result = DebugCommands.Execute("dct_give \"iron sword\" 2 0.5 on frost 1,2");

        // Assert
        result.ShouldBe(DebugCommandResult.Ok());
        calls.ShouldBe([$"iron sword 2 0.5 True Frost {new Vector2(1, 2)}"]);
    }

    [TestCase]
    public void Execute_OmittedOptionalArguments_UseDefaults()
    {
        // Arrange
        using var _ = DebugCommands.Register(
            "dct_defaults",
            "",
            (string item, int count = 3, float? scale = null) =>
                $"{item} x{count} {scale?.ToString() ?? "-"}"
        );

        // Act
        var result = DebugCommands.Execute("dct_defaults gem");

        // Assert
        result.ShouldBe(DebugCommandResult.Ok("gem x3 -"));
    }

    [TestCase]
    public void Execute_ParamsArray_CollectsTheRest()
    {
        // Arrange
        using var _ = DebugCommands.Register("dct_sum", "", (string label, params int[] values) =>
            $"{label}={values.Sum()}"
        );

        // Act
        var many = DebugCommands.Execute("dct_sum total 1 2 3");
        var none = DebugCommands.Execute("dct_sum total");

        // Assert
        many.Output.ShouldBe("total=6");
        none.Output.ShouldBe("total=0");
    }

    [TestCase]
    public void Execute_ReturnValue_IsFormatted()
    {
        // Arrange
        using var a = DebugCommands.Register("dct_bool", "", () => true);
        using var b = DebugCommands.Register("dct_float", "", () => 0.1f + 0.2f);
        using var c = DebugCommands.Register("dct_null", "", () => (string?)null);

        // Act & Assert
        DebugCommands.Execute("dct_bool").Output.ShouldBe("true");
        DebugCommands.Execute("dct_float").Output.ShouldBe("0.3");
        DebugCommands.Execute("dct_null").ShouldBe(DebugCommandResult.Ok());
    }

    [TestCase]
    public void Execute_WrongArgumentCount_ReturnsUsage()
    {
        // Arrange
        using var _ = DebugCommands.Register("dct_usage", "", (string item, int count = 1) => { });

        // Act
        var tooFew = DebugCommands.Execute("dct_usage");
        var tooMany = DebugCommands.Execute("dct_usage a 1 extra");

        // Assert
        tooFew.ShouldBe(DebugCommandResult.Error("Usage: dct_usage <item> [count]"));
        tooMany.ShouldBe(DebugCommandResult.Error("Usage: dct_usage <item> [count]"));
    }

    [TestCase]
    public void Execute_UnconvertibleArgument_NamesTheParameter()
    {
        // Arrange
        using var _ = DebugCommands.Register("dct_bad", "", (int count) => { });

        // Act
        var result = DebugCommands.Execute("dct_bad lots");

        // Assert
        result.Success.ShouldBeFalse();
        result.Output.ShouldBe(
            "'lots' is not valid for count (a whole number). Usage: dct_bad <count>"
        );
    }

    [TestCase]
    public void Execute_HandlerThrows_ReturnsTheMessage()
    {
        // Arrange
        using var _ = DebugCommands.Register("dct_throws", "", string () =>
            throw new InvalidOperationException("boom")
        );

        // Act
        var result = DebugCommands.Execute("dct_throws");

        // Assert
        result.ShouldBe(DebugCommandResult.Error("dct_throws failed: boom"));
    }

    [TestCase]
    public void Execute_UnknownCommand_SuggestsTheClosest()
    {
        // Arrange
        using var _ = DebugCommands.Register("dct_teleport", "", () => { });

        using var damage = DebugCommands.Register("dct_damage", "", () => { });

        // Act
        var typo = DebugCommands.Execute("dct_telport");
        var abbreviation = DebugCommands.Execute("dct_dmg");
        var nonsense = DebugCommands.Execute("qqqqqqqqqqqqqqqqqqqqq");

        // Assert
        typo.ShouldBe(
            DebugCommandResult.Error("Unknown command 'dct_telport'. Did you mean 'dct_teleport'?")
        );
        abbreviation.Output.ShouldBe("Unknown command 'dct_dmg'. Did you mean 'dct_damage'?");
        nonsense.ShouldBe(
            DebugCommandResult.Error(
                "Unknown command 'qqqqqqqqqqqqqqqqqqqqq'. Type 'help' for a list."
            )
        );
    }

    [TestCase]
    public void Execute_BlankLine_DoesNothing()
    {
        // Act & Assert
        DebugCommands.Execute("   ").ShouldBe(DebugCommandResult.Ok());
    }

    [TestCase]
    public void Execute_NameIgnoresCase()
    {
        // Arrange
        using var _ = DebugCommands.Register("dct_Case", "", () => "ok");

        // Act & Assert
        DebugCommands.Execute("DCT_CASE").Output.ShouldBe("ok");
    }

    [TestCase]
    public void Register_SameName_ShadowsUntilDisposed()
    {
        // Arrange
        using var first = DebugCommands.Register("dct_shadow", "", () => "first");
        var second = DebugCommands.Register("dct_shadow", "", () => "second");

        // Act
        var shadowed = DebugCommands.Execute("dct_shadow").Output;
        second.Dispose();
        var restored = DebugCommands.Execute("dct_shadow").Output;

        // Assert
        shadowed.ShouldBe("second");
        restored.ShouldBe("first");
        DebugCommands.Commands.Count(info => info.Name == "dct_shadow").ShouldBe(1);
    }

    [TestCase]
    public void Dispose_RemovesTheCommand()
    {
        // Arrange
        var registration = DebugCommands.Register("dct_gone", "", () => { });

        // Act
        registration.Dispose();
        registration.Dispose();

        // Assert
        DebugCommands.Has("dct_gone").ShouldBeFalse();
    }

    [TestCase]
    public void Register_InvalidName_Throws()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(() => DebugCommands.Register("two words", "", () => { }));
        Should.Throw<ArgumentException>(() => DebugCommands.Register("", "", () => { }));
    }

    [TestCase]
    public void Commands_ListsUsageAndDescription()
    {
        // Arrange
        using var _ = DebugCommands.Register(
            "dct_info",
            "Describes itself.",
            (Vector2 at, params string[] tags) => { }
        );

        // Act
        var info = DebugCommands.Commands.Single(command => command.Name == "dct_info");

        // Assert
        info.ShouldBe(
            new DebugCommandInfo("dct_info", "Describes itself.", "dct_info <at> [tags...]")
        );
    }

    [TestCase]
    public void Complete_CommandPrefix_ReturnsSortedNames()
    {
        // Arrange
        using var a = DebugCommands.Register("dcc_spawn", "", () => { });
        using var b = DebugCommands.Register("dcc_speed", "", () => { });
        using var c = DebugCommands.Register("dcc_other", "", () => { });

        // Act
        var candidates = DebugCommands.Complete("dcc_sp");

        // Assert
        candidates.ShouldBe(["dcc_spawn", "dcc_speed"]);
    }

    [TestCase]
    public void Complete_EnumAndBoolArguments_ReturnsValues()
    {
        // Arrange
        using var _ = DebugCommands.Register("dcc_cast", "", (Element element, bool loud) => { });

        // Act
        var elements = DebugCommands.Complete("dcc_cast f");
        var bools = DebugCommands.Complete("dcc_cast fire ");
        var unknown = DebugCommands.Complete("dcc_nothing ");

        // Assert
        elements.ShouldBe(["dcc_cast fire", "dcc_cast frost", "dcc_cast fungus"]);
        bools.ShouldBe(["dcc_cast fire off", "dcc_cast fire on"]);
        unknown.ShouldBeEmpty();
    }

    [TestCase]
    public void Complete_QuotedArgument_KeepsItQuoted()
    {
        // Arrange
        using var _ = DebugCommands.Register("dcc_say", "", (string text, bool loud) => { });

        // Act
        var candidates = DebugCommands.Complete("dcc_say \"hi there\" o");

        // Assert
        candidates.ShouldBe(["dcc_say \"hi there\" off", "dcc_say \"hi there\" on"]);
    }

    [TestCase]
    public void Toggle_WithoutArgument_FlipsEveryMember()
    {
        // Arrange
        var a = new List<bool>();
        var b = new List<bool>();
        using var first = DebugCommands.RegisterToggle(null, "dct_labels", "", a.Add, true);
        using var second = DebugCommands.RegisterToggle(null, "dct_labels", "", b.Add, false);

        // Act
        var result = DebugCommands.Execute("dct_labels");

        // Assert
        result.ShouldBe(DebugCommandResult.Ok("dct_labels: off"));
        a.ShouldBe([true, false]);
        b.ShouldBe([true, false]);
    }

    [TestCase]
    public void Toggle_OnOff_SetsTheValue()
    {
        // Arrange
        var applied = new List<bool>();
        using var _ = DebugCommands.RegisterToggle(null, "dct_grid", "", applied.Add, false);

        // Act
        DebugCommands.Execute("dct_grid on");
        DebugCommands.Execute("dct_grid on");
        DebugCommands.Execute("dct_grid off");
        var invalid = DebugCommands.Execute("dct_grid sideways");

        // Assert
        applied.ShouldBe([false, true, true, false]);
        invalid.ShouldBe(DebugCommandResult.Error("Usage: dct_grid [on|off]"));
    }

    [TestCase]
    public void Toggle_RemembersItsValueForLaterRegistrations()
    {
        // Arrange
        var first = DebugCommands.RegisterToggle(null, "dct_remember", "", _ => { }, true);
        DebugCommands.Execute("dct_remember off");
        first.Dispose();

        // Act
        var applied = new List<bool>();
        using var later = DebugCommands.RegisterToggle(null, "dct_remember", "", applied.Add, true);

        // Assert
        applied.ShouldBe([false]);
    }

    [TestCase]
    public void Toggle_LastMemberDisposed_RemovesTheCommand()
    {
        // Arrange
        var a = DebugCommands.RegisterToggle(null, "dct_members", "Members.", _ => { });
        var b = DebugCommands.RegisterToggle(null, "dct_members", "Members.", _ => { });

        // Act
        a.Dispose();
        var afterOne = DebugCommands.Has("dct_members");
        b.Dispose();

        // Assert
        afterOne.ShouldBeTrue();
        DebugCommands.Has("dct_members").ShouldBeFalse();
    }

    [TestCase]
    public void Toggle_CompletesOnOff()
    {
        // Arrange
        using var _ = DebugCommands.RegisterToggle(null, "dct_fog", "", _ => { });

        // Act & Assert
        DebugCommands.Complete("dct_fog o").ShouldBe(["dct_fog off", "dct_fog on"]);
        DebugCommands.Commands.Single(c => c.Name == "dct_fog").Usage.ShouldBe("dct_fog [on|off]");
    }

    [TestCase]
    public void RegisterAttributed_FindsStaticMethods()
    {
        // Arrange
        AttributedCommands.Last = "";

        // Act
        using (DebugCommands.RegisterAttributed(typeof(AttributedCommands).Assembly))
        {
            var result = DebugCommands.Execute("dct_attributed 4");
            var info = DebugCommands.Commands.Single(c => c.Name == "dct_attributed");

            // Assert
            result.Output.ShouldBe("8");
            info.Description.ShouldBe("Doubles a number.");
            DebugCommands.Execute("dct_private").Success.ShouldBeTrue();
        }

        DebugCommands.Has("dct_attributed").ShouldBeFalse();
    }

    private static class AttributedCommands
    {
        public static string Last { get; set; } = "";

        [DebugCommand("dct_attributed", "Doubles a number.")]
        public static int Double(int value)
        {
            return value * 2;
        }

        [DebugCommand("dct_private")]
        private static void Private()
        {
            Last = "private";
        }
    }
}
