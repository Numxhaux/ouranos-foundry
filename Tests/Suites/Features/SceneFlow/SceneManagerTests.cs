using System.Collections.Generic;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Features.SceneFlow.Nodes;
using Shouldly;
using static Ouranos.Foundry.Tests.Features.SceneFlow.SceneFlowTestScenes;

namespace Ouranos.Foundry.Tests.Features.SceneFlow;

[TestSuite]
[RequireGodotRuntime]
public class SceneManagerTests
{
    private static (SceneManager manager, Node container, List<string> log) CreateInTree()
    {
        var container = new Node { Name = "Container" };
        var manager = CreateManager(container);
        var log = new List<string>();
        manager.SceneChangeStarted += path => log.Add($"Started({path})");
        manager.SceneChanged += path => log.Add($"Changed({path})");
        manager.SceneChangeFailed += (path, _) => log.Add($"Failed({path})");
        MainTree.Root.AddChild(container);
        MainTree.Root.AddChild(manager);
        return (manager, container, log);
    }

    private static void FreeAll(SceneManager manager, Node container)
    {
        manager.Free();
        container.Free();
    }

    [TestCase]
    public void ChangeScene_WhenPathDoesNotExist_ReturnsFalseAndEmitsFailed()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        const string path = "res://does/not/exist.tscn";

        // Act
        var started = manager.ChangeScene(path);

        // Assert
        started.ShouldBeFalse();
        manager.IsChanging.ShouldBeFalse();
        log.ShouldBe([$"Failed({path})"]);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WithAScene_ReplacesTheCurrentSceneAndEmitsInOrder()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var old = new Node { Name = "Old" };
        container.AddChild(old);
        var path = SaveNode("ManagerChangeTarget");

        // Act
        var started = manager.ChangeScene(path);
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        started.ShouldBeTrue();
        manager.CurrentScene.ShouldNotBeNull();
        manager.CurrentScene.Name.ToString().ShouldBe("ManagerChangeTarget");
        manager.CurrentScene.SceneFilePath.ShouldBe(path);
        container.GetChildCount().ShouldBe(1);
        log.ShouldBe([$"Started({path})", $"Changed({path})"]);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WhileChanging_ReturnsFalse()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var first = SaveNode("ManagerBusyFirst");
        var second = SaveNode("ManagerBusySecond");
        manager.ChangeScene(first);

        // Act
        var accepted = manager.ChangeScene(second);
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        accepted.ShouldBeFalse();
        manager.CurrentScene!.Name.ToString().ShouldBe("ManagerBusyFirst");
        log.ShouldBe([$"Started({first})", $"Changed({first})"]);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WhenResourceIsNotAScene_EmitsFailedAndKeepsTheCurrentScene()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var current = new Node { Name = "Current" };
        container.AddChild(current);
        const string path = "user://scene_flow_tests/not_a_scene.tres";
        DirAccess.MakeDirRecursiveAbsolute("user://scene_flow_tests");
        ResourceSaver.Save(new Gradient(), path).ShouldBe(Error.Ok);

        // Act
        var started = manager.ChangeScene(path);
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        started.ShouldBeTrue();
        manager.CurrentScene.ShouldBe(current);
        log.ShouldBe([$"Started({path})", $"Failed({path})"]);
        ((FadeTransition)manager.Transition).IsCovering.ShouldBeFalse();

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ReloadCurrentScene_ReplacesItWithAFreshInstance()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        var path = SaveNode("ManagerReloadTarget");
        manager.ChangeScene(path);
        await TestWait.Until(() => !manager.IsChanging);
        var before = manager.CurrentScene;

        // Act
        var started = manager.ReloadCurrentScene();
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        started.ShouldBeTrue();
        manager.CurrentScene.ShouldNotBeNull();
        manager.CurrentScene.ShouldNotBe(before);
        manager.CurrentScene.SceneFilePath.ShouldBe(path);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeSceneToPacked_UsesTheGivenScene()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        var scene = new PackedScene();
        var root = new Node { Name = "Packed" };
        scene.Pack(root);
        root.Free();

        // Act
        var started = manager.ChangeSceneToPacked(scene);
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        started.ShouldBeTrue();
        manager.CurrentScene!.Name.ToString().ShouldBe("Packed");

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WithALoadingScreen_ShowsItWithProgressAndRemovesIt()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        var screenScene = new PackedScene();
        var screenRoot = new LoadingScreen { Name = "Loading" };
        screenScene.Pack(screenRoot);
        screenRoot.Free();
        manager
            .With(SceneManager.PropertyName.LoadingScreen, screenScene)
            .With(SceneManager.PropertyName.LoadingScreenDelay, 0f)
            .With(SceneManager.PropertyName.MinimumLoadingScreenTime, 0.05f);
        var progress = new List<float>();
        LoadingScreen? shown = null;
        manager.LoadProgress += (_, value) =>
        {
            progress.Add(value);
            shown ??= manager.GetNodeOrNull<LoadingScreen>("LoadingScreenLayer/Loading");
        };
        var path = SaveNode("ManagerLoadingTarget");

        // Act
        manager.ChangeScene(path);
        await TestWait.Until(() => !manager.IsChanging);
        await MainTree.ToSignal(MainTree, SceneTree.SignalName.ProcessFrame);

        // Assert
        shown.ShouldNotBeNull();
        progress.ShouldNotBeEmpty();
        progress[^1].ShouldBe(1f);
        manager.GetNodeOrNull("LoadingScreenLayer").ShouldBeNull();

        FreeAll(manager, container);
    }

    [TestCase]
    public void Transition_WithoutAChild_CreatesAFade()
    {
        // Arrange
        var manager = new SceneManager();

        // Act
        var transition = manager.Transition;

        // Assert
        transition.ShouldBeOfType<FadeTransition>();
        transition.GetParent().ShouldBe(manager);

        manager.Free();
    }

    [TestCase]
    public void Find_WhenAManagerIsInTheTree_ReturnsIt()
    {
        // Arrange
        var manager = new SceneManager();
        MainTree.Root.AddChild(manager);

        // Act
        var found = SceneManager.Find(MainTree);

        // Assert
        found.ShouldBe(manager);

        manager.Free();
    }
}
