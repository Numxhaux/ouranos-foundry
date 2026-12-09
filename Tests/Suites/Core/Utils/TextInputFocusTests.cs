using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Utils;
using Shouldly;

namespace Ouranos.Foundry.Tests.Core.Utils;

[TestSuite]
[RequireGodotRuntime]
public class TextInputFocusTests
{
    private static T AddToRoot<T>(T node)
        where T : Node
    {
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(node);
        return node;
    }

    [TestCase]
    public void IsTyping_WhileALineEditIsBeingEdited_IsTrue()
    {
        // Arrange
        var line = AddToRoot(new LineEdit());
        var gameplay = AddToRoot(new Node());

        // Act
        var before = TextInputFocus.IsTyping(gameplay);
        line.Edit();
        var editing = TextInputFocus.IsTyping(gameplay);
        line.Unedit();
        var stopped = TextInputFocus.IsTyping(gameplay);

        // Assert
        before.ShouldBeFalse();
        editing.ShouldBeTrue();
        stopped.ShouldBeFalse();

        line.Free();
        gameplay.Free();
    }

    [TestCase]
    public void IsTyping_WithAFocusedTextEdit_FollowsEditable()
    {
        // Arrange
        var text = AddToRoot(new TextEdit());
        var gameplay = AddToRoot(new Node());
        text.GrabFocus();

        // Act
        var editable = TextInputFocus.IsTyping(gameplay);
        text.Editable = false;
        var readOnly = TextInputFocus.IsTyping(gameplay);

        // Assert
        editable.ShouldBeTrue();
        readOnly.ShouldBeFalse();

        text.Free();
        gameplay.Free();
    }

    [TestCase]
    public void IsTyping_WithAFocusedButton_IsFalse()
    {
        // Arrange
        var button = AddToRoot(new Button());
        button.GrabFocus();

        // Act
        var typing = TextInputFocus.IsTyping(button);

        // Assert
        typing.ShouldBeFalse();

        button.Free();
    }

    [TestCase]
    public void IsTyping_FromASubViewport_SeesATextFieldInTheRootWindow()
    {
        // Arrange
        var line = AddToRoot(new LineEdit());
        var world = AddToRoot(new SubViewport());
        var gameplay = new Node();
        world.AddChild(gameplay);
        line.Edit();

        // Act
        var typing = TextInputFocus.IsTyping(gameplay);

        // Assert
        typing.ShouldBeTrue();

        line.Free();
        world.Free();
    }

    [TestCase]
    public void IsTyping_OutsideTheTree_IsFalse()
    {
        // Arrange
        var node = new Node();

        // Act
        var typing = TextInputFocus.IsTyping(node);

        // Assert
        typing.ShouldBeFalse();

        node.Free();
    }
}
