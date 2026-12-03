using Godot;
using Ouranos.Foundry.Features.SceneFlow.Nodes;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.SceneFlow;

/// <summary>Scene files written to user:// so a SceneManager can load them by path.</summary>
internal static class SceneFlowTestScenes
{
    private const string Directory = "user://scene_flow_tests";

    public static SceneTree MainTree => (SceneTree)Engine.GetMainLoop();

    /// <summary>Packs <paramref name="root"/> into a scene file, frees it and returns the path.</summary>
    public static string Save(string name, Node root)
    {
        DirAccess.MakeDirRecursiveAbsolute(Directory);
        var path = $"{Directory}/{name}.tscn";
        var scene = new PackedScene();
        scene.Pack(root).ShouldBe(Error.Ok);
        ResourceSaver.Save(scene, path).ShouldBe(Error.Ok);
        root.Free();
        return path;
    }

    public static string SaveNode(string name)
    {
        return Save(name, new Node { Name = name });
    }

    /// <summary>A manager that swaps scenes inside <paramref name="container"/>, with a 0 s fade.</summary>
    public static SceneManager CreateManager(Node container)
    {
        var manager = new SceneManager().With(SceneManager.PropertyName.SceneContainer, container);
        manager.AddChild(new FadeTransition().With(FadeTransition.PropertyName.Duration, 0f));
        return manager;
    }
}
