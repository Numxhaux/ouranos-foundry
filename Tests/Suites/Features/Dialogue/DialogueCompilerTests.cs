using GdUnit4;
using Ouranos.Foundry.Features.Dialogue.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Dialogue;

[TestSuite]
public class DialogueCompilerTests
{
    [TestCase]
    public void Compile_WithHeaders_ReadsNodesInOrder()
    {
        // Arrange
        const string source = """
            // A comment before the node.
            title: Start // the first node
            tags: intro cave
            ---
            Hello. // trailing comment
            // a whole-line comment
            ===
            title: Next
            position: 10,20
            ---
            Bye.
            ===
            """;

        // Act
        var program = DialogueCompiler.Compile(source);

        // Assert
        program.Errors.ShouldBeEmpty();
        program.NodeNames.ShouldBe(["Start", "Next"]);
        program.NodeTags["Start"].ShouldBe(["intro", "cave"]);
    }

    [TestCase]
    public void Compile_WithoutHeaders_MakesOneStartNode()
    {
        // Act
        var program = DialogueCompiler.Compile("Guard: Halt!\nWho goes there?");

        // Assert
        program.Errors.ShouldBeEmpty();
        program.NodeNames.ShouldBe([DialogueCompiler.DefaultNodeName]);
    }

    [TestCase("", "1: The script is empty.")]
    [TestCase("tags: a\n---\nHi.\n===", "2: This node has no 'title:' header.")]
    [TestCase(
        "title: A\n---\nHi.\n===\ntitle: A\n---\nBye.\n===",
        "5: There's already a node called 'A'."
    )]
    [TestCase(
        "title: Two words\n---\nHi.\n===",
        "1: 'Two words' is not a valid node title: use letters, digits, '_' and '.'."
    )]
    [TestCase(
        "title: Start\n---\nHi.\n<<jump Nowhere>>\n===",
        "4: There's no node called 'Nowhere'."
    )]
    [TestCase("<<if visited(\"Gate\")>>\nHi.\n<<endif>>", "1: There's no node called 'Gate'.")]
    [TestCase("Hi.\n<<if true>>\nThere.", "2: This <<if>> has no <<endif>>.")]
    [TestCase("Hi.\n<<endif>>", "2: <<endif>> without a matching <<if>>.")]
    [TestCase(
        "<<if true>>\nA\n<<else>>\nB\n<<elseif false>>\nC\n<<endif>>",
        "5: <<elseif>> can't follow <<else>>."
    )]
    [TestCase("<<if>>\nA\n<<endif>>", "1: <<if>> needs a condition.")]
    [TestCase("<<set $a to 1", "1: <<set is missing its closing '>>'.")]
    [TestCase("<<set gold to 1>>", "1: Expected <<set $name to value>>.")]
    [TestCase(
        "Hi.\n<<if $gold = 10>>\nA\n<<endif>>",
        "2: In '$gold = 10': Use '==' (or 'is') to compare values."
    )]
    [TestCase("-> Pay <<if $gold > >>", "1: In '$gold >': The expression ends too early.")]
    [TestCase("You have {$gold coins.", "1: '{' has no closing '}'.")]
    [TestCase(
        "<<if gold > 1>>\nA\n<<endif>>",
        "1: In 'gold > 1': Unknown name 'gold'. Variables start with '$', strings are quoted, and functions need '()'."
    )]
    public void Compile_WithAMistake_ReportsItsLine(string source, string expected)
    {
        // Act
        var program = DialogueCompiler.Compile(source, "test.yarn");

        // Assert
        program.Errors.ShouldBe([$"test.yarn:{expected}"]);
    }

    [TestCase]
    public void Compile_WithSeveralMistakes_ReportsEach()
    {
        // Act
        var program = DialogueCompiler.Compile(
            "title: Start\nwhen: once\n---\n=> A\n<<once>>\nHi.\n<<endonce>>\n<<detour Start>>\n===",
            "test.yarn"
        );

        // Assert
        program.Errors.ShouldBe([
            "test.yarn:2: Node groups ('when:' headers) aren't supported.",
            "test.yarn:4: Line groups ('=>') aren't supported.",
            "test.yarn:5: <<once>> isn't supported.",
            "test.yarn:7: <<endonce>> isn't supported.",
            "test.yarn:8: <<detour>> isn't supported.",
        ]);
    }
}
