using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.Interaction.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Interaction;

[TestSuite]
[RequireGodotRuntime]
public partial class Interactor3DTests
{
    private static Node TreeRoot => ((SceneTree)Engine.GetMainLoop()).Root;

    private static T WithShape<T>(T area, Vector3 position)
        where T : Area3D
    {
        area.Position = position;
        area.AddChild(new CollisionShape3D { Shape = new BoxShape3D() });
        return area;
    }

    [TestCase]
    public async Task Overlap_FocusesTheNearestInteractable()
    {
        // Arrange
        var world = new Node3D();
        var interactor = WithShape(new Interactor3D(), Vector3.Zero);
        var near = WithShape(new Interactable3D(), new Vector3(0.2f, 0f, 0f));
        var far = WithShape(new Interactable3D(), new Vector3(0.6f, 0f, 0f));
        world.AddChild(interactor);
        world.AddChild(far);
        world.AddChild(near);

        // Act
        TreeRoot.AddChild(world);
        await TestWait.Until(() => interactor.Focused == near);

        // Assert
        far.OverlapsArea(interactor).ShouldBeTrue();

        world.Free();
    }

    [TestCase]
    public async Task Ray_FocusesWhatItHitsAndIgnoresWhatTheAreaOverlaps()
    {
        // Arrange
        var world = new Node3D();
        var ray = new RayCast3D { TargetPosition = new Vector3(0f, 0f, -5f) };
        var interactor = WithShape(new Interactor3D(), Vector3.Zero)
            .With(Interactor3D.PropertyName.Ray, ray);
        var ahead = WithShape(new Interactable3D(), new Vector3(0f, 0f, -3f));
        var touching = WithShape(new Interactable3D(), new Vector3(0.6f, 0f, 0f));
        world.AddChild(ray);
        world.AddChild(interactor);
        world.AddChild(ahead);
        world.AddChild(touching);
        Node? used = null;
        interactor.Interacted += target => used = target;

        // Act
        TreeRoot.AddChild(world);
        await TestWait.Until(() => interactor.Focused is not null);
        interactor.BeginInteract();

        // Assert
        interactor.Focused.ShouldBe(ahead);
        used.ShouldBe(ahead);

        world.Free();
    }
}
