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
        manager.SceneChangeFinished += path => log.Add($"Finished({path})");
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
        log.ShouldBe([$"Started({path})", $"Changed({path})", $"Finished({path})"]);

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
        log.ShouldBe([$"Started({first})", $"Changed({first})", $"Finished({first})"]);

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
        log.ShouldBe([$"Started({path})", $"Failed({path})", $"Finished({path})"]);
        ((FadeTransition)manager.Transition).IsCovering.ShouldBeFalse();

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WhenTheTransitionIsFreedWithTheOutgoingScene_StillEnds()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        var old = new Node { Name = "Old" };
        var transition = new StuckTransition();
        old.AddChild(transition);
        container.AddChild(old);

        // Act
        manager.ChangeScene(SaveNode("ManagerFreedTransitionFirst"), transition);
        await TestWait.Until(() => !manager.IsChanging);
        var accepted = manager.ChangeScene(SaveNode("ManagerFreedTransitionSecond"));
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        accepted.ShouldBeTrue();
        manager.CurrentScene!.Name.ToString().ShouldBe("ManagerFreedTransitionSecond");

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WhenTheTransitionLeavesTheTreeWhileRevealing_StillEnds()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var transition = new StuckTransition();
        MainTree.Root.AddChild(transition);
        var path = SaveNode("ManagerDepartingTransition");
        manager.ChangeScene(path, transition);
        await TestWait.Until(() => log.Contains($"Changed({path})"));

        // Act
        transition.Free();
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        log.ShouldBe([$"Started({path})", $"Changed({path})", $"Finished({path})"]);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WhenRevealThrows_StillEnds()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var transition = new StuckTransition { ThrowOnReveal = true };
        manager.AddChild(transition);
        var path = SaveNode("ManagerThrowingTransition");

        // Act
        manager.ChangeScene(path, transition);
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        log.ShouldBe([$"Started({path})", $"Changed({path})", $"Finished({path})"]);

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
    public async Task ChangeScene_WithData_SetsSceneDataBeforeTheSceneEntersTheTree()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        var seenOnEntering = "";
        container.ChildEnteredTree += _ => seenOnEntering = manager.SceneData["spawn"].AsString();

        // Act
        manager.ChangeScene(SaveNode("ManagerDataTarget"), data: new() { ["spawn"] = "B" });
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        seenOnEntering.ShouldBe("B");

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WithoutData_EmptiesSceneData()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        manager.ChangeScene(SaveNode("ManagerDataFirst"), data: new() { ["spawn"] = "B" });
        await TestWait.Until(() => !manager.IsChanging);

        // Act
        manager.ChangeScene(SaveNode("ManagerDataSecond"));
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        manager.SceneData.Count.ShouldBe(0);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ChangeScene_WhenItFails_KeepsSceneData()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        manager.ChangeScene(SaveNode("ManagerDataKept"), data: new() { ["spawn"] = "B" });
        await TestWait.Until(() => !manager.IsChanging);
        const string path = "user://scene_flow_tests/data_not_a_scene.tres";
        ResourceSaver.Save(new Gradient(), path).ShouldBe(Error.Ok);

        // Act
        manager.ChangeScene(path, data: new() { ["spawn"] = "C" });
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        manager.SceneData["spawn"].AsString().ShouldBe("B");

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task ReloadCurrentScene_KeepsSceneData()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        manager.ChangeScene(SaveNode("ManagerDataReload"), data: new() { ["spawn"] = "B" });
        await TestWait.Until(() => !manager.IsChanging);

        // Act
        manager.ReloadCurrentScene();
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        manager.SceneData["spawn"].AsString().ShouldBe("B");

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task HoldReveal_KeepsTheSceneCoveredUntilReleased()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var held = false;
        container.ChildEnteredTree += _ => held = manager.HoldReveal();
        var path = SaveNode("ManagerHeldTarget");

        // Act
        manager.ChangeScene(path);
        await TestWait.Until(() => log.Contains($"Changed({path})"));
        await NextFrames(5);
        var changingWhileHeld = manager.IsChanging;
        var coveredWhileHeld = ((FadeTransition)manager.Transition).IsCovering;
        manager.ReleaseReveal();
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        held.ShouldBeTrue();
        changingWhileHeld.ShouldBeTrue();
        coveredWhileHeld.ShouldBeTrue();
        ((FadeTransition)manager.Transition).IsCovering.ShouldBeFalse();
        log.ShouldBe([$"Started({path})", $"Changed({path})", $"Finished({path})"]);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task HoldReveal_WhenTheSceneIsFreedWithoutReleasing_StillEnds()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        manager.SceneChanged += _ => manager.HoldReveal();
        var path = SaveNode("ManagerHeldThenFreed");
        manager.ChangeScene(path);
        await TestWait.Until(() => log.Contains($"Changed({path})"));

        // Act
        manager.CurrentScene!.Free();
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        log.ShouldBe([$"Started({path})", $"Changed({path})", $"Finished({path})"]);

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task HoldReveal_AfterTheReveal_ReturnsFalseAndDoesNotHoldTheNextChange()
    {
        // Arrange
        var (manager, container, _) = CreateInTree();
        manager.ChangeScene(SaveNode("ManagerLateHoldFirst"));
        await TestWait.Until(() => !manager.IsChanging);

        // Act
        var held = manager.HoldReveal();
        manager.ChangeScene(SaveNode("ManagerLateHoldSecond"));
        await TestWait.Until(() => !manager.IsChanging);

        // Assert
        held.ShouldBeFalse();
        manager.CurrentScene!.Name.ToString().ShouldBe("ManagerLateHoldSecond");

        FreeAll(manager, container);
    }

    [TestCase]
    public async Task HoldReveal_WithALoadingScreen_KeepsItUntilReleased()
    {
        // Arrange
        var (manager, container, log) = CreateInTree();
        var screenScene = new PackedScene();
        var screenRoot = new LoadingScreen { Name = "Loading" };
        screenScene.Pack(screenRoot);
        screenRoot.Free();
        manager
            .With(SceneManager.PropertyName.LoadingScreen, screenScene)
            .With(SceneManager.PropertyName.LoadingScreenDelay, 0f)
            .With(SceneManager.PropertyName.MinimumLoadingScreenTime, 0f);
        manager.SceneChanged += _ => manager.HoldReveal();
        var path = SaveNode("ManagerHeldLoadingTarget");

        // Act
        manager.ChangeScene(path);
        await TestWait.Until(() => log.Contains($"Changed({path})"));
        await NextFrames(5);
        var shownWhileHeld = manager.GetNodeOrNull("LoadingScreenLayer") is not null;
        manager.ReleaseReveal();
        await TestWait.Until(() => !manager.IsChanging);
        await NextFrames(1);

        // Assert
        shownWhileHeld.ShouldBeTrue();
        manager.GetNodeOrNull("LoadingScreenLayer").ShouldBeNull();

        FreeAll(manager, container);
    }

    private static async Task NextFrames(int count)
    {
        for (var i = 0; i < count; i++)
        {
            await MainTree.ToSignal(MainTree, SceneTree.SignalName.ProcessFrame);
        }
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
