using System;
using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Ouranos.Foundry.Features.Dialogue.Types;
using Ouranos.Foundry.Features.Dialogue.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Dialogue;

[TestSuite]
public class DialogueSessionTests
{
    private static DialogueProgram Compile(string source)
    {
        var program = DialogueCompiler.Compile(source);
        program.Errors.ShouldBeEmpty();
        return program;
    }

    private static DialogueSession Start(string source, DialogueSession? session = null)
    {
        session ??= new DialogueSession();
        session.Start(Compile(source), "Start");
        return session;
    }

    // Runs the dialogue to the end, picking choices by index in order, and records each step.
    private static List<string> Play(
        DialogueSession session,
        string source,
        string node = "Start",
        params int[] picks
    )
    {
        var log = new List<string>();
        var pending = new Queue<int>(picks);
        for (session.Start(Compile(source), node); session.IsRunning; )
        {
            if (session.CurrentLine is { } line)
            {
                log.Add(line.Speaker.Length > 0 ? $"{line.Speaker}: {line.Text}" : line.Text);
                session.Continue();
            }
            else if (session.CurrentEvent is { } raised)
            {
                log.Add($"<{raised.Name} {string.Join("|", raised.Args)}>");
                session.Continue();
            }
            else
            {
                var choices = session.CurrentChoices.Select(choice =>
                    choice.IsAvailable ? choice.Text : $"({choice.Text})"
                );
                log.Add($"[{string.Join(", ", choices)}]");
                session.Choose(pending.Dequeue());
            }
        }

        return log;
    }

    private static List<string> Play(string source, params int[] picks)
    {
        return Play(new DialogueSession(), source, "Start", picks);
    }

    private static DialogueSession With(string name, object value)
    {
        return new DialogueSession { Variables = { [name] = value } };
    }

    [TestCase]
    public void Start_ShowsLinesWithSpeakers()
    {
        // Act
        var log = Play("Guard: Halt!\nThe wind howls.\nIt's 5:30.");

        // Assert
        log.ShouldBe(["Guard: Halt!", "The wind howls.", "It's 5:30."]);
    }

    [TestCase]
    public void Start_ReadsTagsAndLineIds()
    {
        // Arrange
        var session = Start("Guard: Halt! #line:guard_halt #angry\nI'm \\#1.");

        // Act
        var first = session.CurrentLine!;
        session.Continue();
        var second = session.CurrentLine!;

        // Assert
        first.Text.ShouldBe("Halt!");
        first.Tags.ShouldBe(["line:guard_halt", "angry"]);
        first.LineId.ShouldBe("guard_halt");
        second.Text.ShouldBe("I'm #1.");
        second.Tags.ShouldBeEmpty();
    }

    [TestCase]
    public void Start_Interpolates()
    {
        // Arrange
        var session = With("gold", 12);
        session.Variables["name"] = "Ada";

        // Act
        var log = Play(
            session,
            "{$name} has {$gold} gold, {$gold * 2 + 0.5} doubled. \\{literal\\}"
        );

        // Assert
        log.ShouldBe(["Ada has 12 gold, 24.5 doubled. {literal}"]);
    }

    [TestCase]
    public void Choose_RunsTheChosenBodyThenContinues()
    {
        // Arrange
        const string source = """
            Who goes there?
            -> A friend.
                Pass, friend.
            -> An enemy!
                Guards!
                -> Fight
                -> Flee
                    You run.
            The end.
            """;

        // Act
        var friend = Play(source, 0);
        var flee = Play(source, 1, 1);

        // Assert
        friend.ShouldBe(["Who goes there?", "[A friend., An enemy!]", "Pass, friend.", "The end."]);
        flee.ShouldBe([
            "Who goes there?",
            "[A friend., An enemy!]",
            "Guards!",
            "[Fight, Flee]",
            "You run.",
            "The end.",
        ]);
    }

    [TestCase]
    public void Choose_MarksOptionsWhoseConditionFailsUnavailable()
    {
        // Act
        var session = Start("-> Bribe <<if $gold >= 10>> #costly\n-> Leave", With("gold", 5));

        // Assert
        session
            .CurrentChoices.Select(choice => (choice.Index, choice.Text, choice.IsAvailable))
            .ShouldBe([(0, "Bribe", false), (1, "Leave", true)]);
        session.CurrentChoices[0].Tags.ShouldBe(["costly"]);
        Should.Throw<ArgumentOutOfRangeException>(() => session.Choose(0));
    }

    [TestCase]
    public void Start_WhenNoOptionIsAvailable_SkipsTheChoice()
    {
        // Act
        var log = Play("-> A <<if false>>\n-> B <<if 1 > 2>>\nAfter.");

        // Assert
        log.ShouldBe(["After."]);
    }

    [TestCase]
    public void Start_FollowsIfElseifElse()
    {
        // Arrange
        const string source = """
            <<if $gold >= 10>>
                Rich.
            <<elseif $gold > 0>>
                Some.
            <<else>>
                Broke.
            <<endif>>
            After.
            """;

        // Act
        var logs = new[] { 20, 5, 0 }.Select(gold => Play(With("gold", gold), source));

        // Assert
        logs.ShouldBe([
            ["Rich.", "After."],
            ["Some.", "After."],
            ["Broke.", "After."],
        ]);
    }

    [TestCase]
    public void Start_SupportsNestedIfsInsideOptions()
    {
        // Arrange
        var session = Start(
            """
            <<declare $met = false>>
            -> Talk
                <<if $met>>
                    Again?
                <<else>>
                    Nice to meet you.
                    <<set $met to true>>
                <<endif>>
            <<jump Start>>
            """
        );

        // Act
        session.Choose(0);
        var first = session.CurrentLine!.Text;
        session.Continue();
        session.Choose(0);
        var second = session.CurrentLine!.Text;

        // Assert
        first.ShouldBe("Nice to meet you.");
        second.ShouldBe("Again?");
    }

    [TestCase]
    public void Start_JumpsBetweenNodesAndStops()
    {
        // Arrange
        const string source = """
            title: Start
            ---
            One.
            <<jump Second>>
            Never.
            ===
            title: Second
            ---
            Two.
            <<stop>>
            Never.
            ===
            """;
        var nodes = new List<string>();
        var session = new DialogueSession { NodeStarted = nodes.Add };

        // Act
        var log = Play(session, source);

        // Assert
        log.ShouldBe(["One.", "Two."]);
        nodes.ShouldBe(["Start", "Second"]);
        session.CurrentNode.ShouldBe("");
    }

    [TestCase]
    public void Visited_CountsNodesThatWereLeft()
    {
        // Arrange
        const string source = """
            title: Start
            ---
            {visited("Start")} {visited_count("Start")} {visited("Other")}
            ===
            title: Other
            ---
            Other.
            ===
            """;
        var session = new DialogueSession();

        // Act
        var first = Play(session, source).Single();
        var second = Play(session, source).Single();
        Play(session, source, "Other");

        // Assert
        first.ShouldBe("false 0 false");
        second.ShouldBe("true 1 false");
        session.Visits.ShouldBe(new Dictionary<string, int> { ["Start"] = 2, ["Other"] = 1 });
    }

    [TestCase]
    public void Declare_SetsOnlyVariablesWithoutAValue()
    {
        // Act
        var log = Play(
            With("gold", 3),
            "<<declare $gold = 10>>\n<<declare $name = \"Bo\" as String>>\n{$gold} {$name}"
        );

        // Assert
        log.ShouldBe(["3 Bo"]);
    }

    [TestCase]
    public void Set_AssignsWithToOrEquals()
    {
        // Arrange
        var session = new DialogueSession();

        // Act
        Play(session, "<<set $a to 2>>\n<<set $b = $a * 3>>\n<<set $c to \"x\" + $b>>");

        // Assert
        session.Variables.ShouldBe(
            new Dictionary<string, object>
            {
                ["a"] = 2.0,
                ["b"] = 6.0,
                ["c"] = "x6",
            }
        );
    }

    [TestCase]
    public void Set_WhenTheTypeChanges_ThrowsWithTheLine()
    {
        // Arrange
        var session = Start("Hi.\n<<set $gold to 1>>\n<<set $gold to \"lots\">>");

        // Act
        var error = Should.Throw<DialogueException>(session.Continue);

        // Assert
        error.Message.ShouldBe(
            "dialogue:3: $gold holds the number 1; it can't be set to the string \"lots\"."
        );
        session.IsRunning.ShouldBeFalse();
    }

    [TestCase]
    public void Start_WithAScriptMistake_ThrowsWithAHint()
    {
        // Arrange
        var session = new DialogueSession();
        session.RegisterFunction("one", (int value) => value);

        // Act
        string Fail(string source)
        {
            return Should.Throw<DialogueException>(() => Start(source, session)).Message;
        }

        // Assert
        Fail("You have {$gold}.")
            .ShouldStartWith("dialogue:1: $gold has no value. Declare it with <<declare $gold");
        Fail("{nope()}").ShouldContain("Unknown function 'nope'");
        Fail("{one()}").ShouldEndWith("one() takes 1 arguments, not 0.");
        Fail("{one(1.5)}").ShouldEndWith("one() needs a whole number, not 1.5.");
        Fail("{visited()}").ShouldEndWith("visited() takes 1 arguments, not 0.");
        Fail("title: Start\n---\n<<jump Start>>\n===").ShouldContain("endless");
    }

    [TestCase]
    public void Events_CarryInterpolatedArguments()
    {
        // Act
        var log = Play(With("n", 3), "<<shake 2 \"big boom\" {$n + 1}>>\n<<fade_out>>\nDone.");

        // Assert
        log.ShouldBe(["<shake 2|big boom|4>", "<fade_out >", "Done."]);
    }

    [TestCase]
    public void Functions_AreCalledWithConvertedArguments()
    {
        // Arrange
        var session = new DialogueSession();
        session.RegisterFunction("has_item", (string id, int count = 1) =>
            id == "key" && count <= 2
        );
        session.RegisterFunction("double", (double value) => value * 2);

        // Act
        var log = Play(session, "{has_item(\"key\")} {has_item(\"key\", 3)} {double(1.5)}");

        // Assert
        log.ShouldBe(["true false 3"]);
    }

    [TestCase]
    public void RegisterFunction_WithAnUnsupportedSignature_Throws()
    {
        // Arrange
        var session = new DialogueSession();

        // Act & Assert
        Should.Throw<ArgumentException>(() =>
            session.RegisterFunction("bad", (object value) => value)
        );
    }

    [TestCase]
    public void Localize_ReplacesTheTextOfLinesAndOptions()
    {
        // Arrange
        var session = With("name", "Ada");
        session.Localize = id =>
            id switch
            {
                "hi" => "Hallo {$name}!",
                "go" => "Gehen",
                _ => null,
            };

        // Act
        var log = Play(
            session,
            "Hello {$name}! #line:hi\nUntranslated. #line:other\n-> Go #line:go",
            "Start",
            0
        );

        // Assert
        log.ShouldBe(["Hallo Ada!", "Untranslated.", "[Gehen]"]);
    }

    [TestCase]
    public void Start_WithErrorsOrAnUnknownNode_Throws()
    {
        // Arrange
        var session = new DialogueSession();

        // Act & Assert
        Should
            .Throw<ArgumentException>(() =>
                session.Start(DialogueCompiler.Compile("<<jump Nowhere>>"), "Start")
            )
            .Message.ShouldContain("no node called 'Nowhere'");
        Should.Throw<ArgumentException>(() => session.Start(Compile("Hi."), "Missing"));
    }

    [TestCase]
    public void Continue_AtAChoice_Throws()
    {
        // Arrange
        var session = Start("-> A");

        // Act & Assert
        Should.Throw<InvalidOperationException>(session.Continue);
    }

    [TestCase]
    public void Stop_EndsAndMarksTheNodeVisited()
    {
        // Arrange
        var session = Start("One.\nTwo.");

        // Act
        session.Stop();

        // Assert
        session.IsRunning.ShouldBeFalse();
        session.CurrentLine.ShouldBeNull();
        session.Visits["Start"].ShouldBe(1);
    }
}
