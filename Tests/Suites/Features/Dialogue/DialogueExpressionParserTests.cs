using GdUnit4;
using Ouranos.Foundry.Features.Dialogue.Types;
using Ouranos.Foundry.Features.Dialogue.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Dialogue;

[TestSuite]
public class DialogueExpressionParserTests
{
    private static object Evaluate(string expression)
    {
        var session = new DialogueSession
        {
            Variables =
            {
                ["gold"] = 10,
                ["name"] = "Ada",
                ["brave"] = true,
            },
        };
        return DialogueExpressionParser.Parse(expression)(session);
    }

    [TestCase]
    public void Parse_Literals_EvaluateToTheirValues()
    {
        // Assert
        Evaluate("42").ShouldBe(42.0);
        Evaluate("2.5").ShouldBe(2.5);
        Evaluate("\"say \\\"hi\\\"\"").ShouldBe("say \"hi\"");
        Evaluate("true").ShouldBe(true);
        Evaluate("false").ShouldBe(false);
    }

    [TestCase]
    public void Parse_Arithmetic_FollowsPrecedence()
    {
        // Assert
        Evaluate("1 + 2 * 3").ShouldBe(7.0);
        Evaluate("(1 + 2) * 3").ShouldBe(9.0);
        Evaluate("10 - 4 - 3").ShouldBe(3.0);
        Evaluate("-$gold + 7 % 4").ShouldBe(-7.0);
        Evaluate("$gold / 4").ShouldBe(2.5);
    }

    [TestCase]
    public void Parse_Comparisons_AcceptSymbolsAndWords()
    {
        // Assert
        Evaluate("$gold >= 10").ShouldBe(true);
        Evaluate("$gold gt 10").ShouldBe(false);
        Evaluate("$gold lte 10 and $gold < 11").ShouldBe(true);
        Evaluate("$name == \"Ada\"").ShouldBe(true);
        Evaluate("$name is \"Bo\"").ShouldBe(false);
        Evaluate("$name neq \"Bo\"").ShouldBe(true);
        Evaluate("$gold eq 10").ShouldBe(true);
    }

    [TestCase]
    public void Parse_Logic_FollowsPrecedence()
    {
        // Assert
        Evaluate("true or false and false").ShouldBe(true);
        Evaluate("not $brave or true").ShouldBe(true);
        Evaluate("!($brave || false)").ShouldBe(false);
        Evaluate("true xor true").ShouldBe(false);
        Evaluate("$gold > 5 && $brave").ShouldBe(true);
    }

    [TestCase]
    public void Parse_And_ShortCircuits()
    {
        // Assert: the right side would throw for an unset variable.
        Evaluate("false and $unset").ShouldBe(false);
        Evaluate("true or $unset").ShouldBe(true);
    }

    [TestCase]
    public void Parse_Plus_ConcatenatesStrings()
    {
        // Assert
        Evaluate("\"Hi \" + $name").ShouldBe("Hi Ada");
        Evaluate("$name + $gold").ShouldBe("Ada10");
    }

    [TestCase]
    public void Evaluate_WithMismatchedTypes_Throws()
    {
        // Assert
        Should
            .Throw<DialogueException>(() => Evaluate("$gold and true"))
            .Message.ShouldBe("Expected a bool, got the number 10.");
        Should
            .Throw<DialogueException>(() => Evaluate("$name > 3"))
            .Message.ShouldBe("Expected a number, got the string \"Ada\".");
        Should
            .Throw<DialogueException>(() => Evaluate("$name == 3"))
            .Message.ShouldBe("Can't compare the string \"Ada\" with the number 3.");
        Should
            .Throw<DialogueException>(() => Evaluate("1 / 0"))
            .Message.ShouldBe("Division by zero.");
    }

    [TestCase]
    public void Evaluate_WithAnUnsetVariable_Throws()
    {
        // Assert
        Should
            .Throw<DialogueException>(() => Evaluate("$missing"))
            .Message.ShouldStartWith("$missing has no value.");
    }

    [TestCase]
    public void Parse_InvalidSyntax_Throws()
    {
        // Assert
        Should
            .Throw<DialogueException>(() => DialogueExpressionParser.Parse(""))
            .Message.ShouldBe("Expected an expression.");
        Should
            .Throw<DialogueException>(() => DialogueExpressionParser.Parse("(1 + 2"))
            .Message.ShouldBe("Expected ')' before the end.");
        Should
            .Throw<DialogueException>(() => DialogueExpressionParser.Parse("1 2"))
            .Message.ShouldBe("Unexpected '2'.");
        Should
            .Throw<DialogueException>(() => DialogueExpressionParser.Parse("1 +"))
            .Message.ShouldBe("The expression ends too early.");
        Should
            .Throw<DialogueException>(() => DialogueExpressionParser.Parse("\"open"))
            .Message.ShouldBe("A string has no closing '\"'.");
        Should
            .Throw<DialogueException>(() => DialogueExpressionParser.Parse("1 @ 2"))
            .Message.ShouldBe("Unexpected character '@'.");
    }
}
