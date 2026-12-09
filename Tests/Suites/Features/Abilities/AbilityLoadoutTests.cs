using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.Abilities.Nodes;
using Ouranos.Foundry.Features.Abilities.Resources;
using Ouranos.Foundry.Features.Abilities.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Abilities;

[TestSuite]
[RequireGodotRuntime]
public class AbilityLoadoutTests
{
    /// <summary>
    /// Slots "q" and "w" take anything and "passive" only passives. Nothing is equipped
    /// automatically unless <paramref name="autoEquip"/>.
    /// </summary>
    private static (
        Node root,
        AbilityComponent component,
        AbilityLoadout loadout,
        List<string> log
    ) CreateLoadout(bool autoEquip = false, bool requireEquipped = true)
    {
        var root = new Node();
        var component = new AbilityComponent().With(
            AbilityComponent.PropertyName.UpdateMode,
            (int)UpdateMode.Manual
        );
        var loadout = new AbilityLoadout()
            .With(AbilityLoadout.PropertyName.Target, component)
            .With(
                AbilityLoadout.PropertyName.Slots,
                new Godot.Collections.Array<AbilitySlotDefinition>
                {
                    new() { Id = "q" },
                    new() { Id = "w" },
                    new() { Id = "passive", Kind = "passive" },
                }
            )
            .With(AbilityLoadout.PropertyName.AutoEquip, autoEquip)
            .With(AbilityLoadout.PropertyName.RequireEquipped, requireEquipped);
        root.AddChild(component);
        root.AddChild(loadout);

        var log = new List<string>();
        loadout.SlotChanged += (slot, ability) => log.Add($"{slot}:{ability?.Id ?? "-"}");
        loadout._Ready();
        return (root, component, loadout, log);
    }

    private static AbilityDefinition MakeAbility(
        string id = "fireball",
        string slotKind = "",
        double cooldown = 0,
        double maxChargeTime = 0
    )
    {
        return new AbilityDefinition
        {
            Id = id,
            SlotKind = slotKind,
            Cooldown = cooldown,
            MaxChargeTime = maxChargeTime,
        };
    }

    private static string?[] Equipped(AbilityLoadout loadout)
    {
        return [.. loadout.GetSlots().Select(slot => loadout.GetSlot(slot)?.Id.ToString())];
    }

    // ---- Equip, unequip and swap ----

    [TestCase]
    public void GetSlots_ReturnsTheSlotIdsInOrder()
    {
        // Arrange
        var (root, _, loadout, _) = CreateLoadout();

        // Act
        var slots = loadout.GetSlots();

        // Assert
        slots.Select(slot => slot.ToString()).ShouldBe(["q", "w", "passive"]);

        root.Free();
    }

    [TestCase]
    public void Equip_PutsAHeldAbilityInTheSlotAndEmitsSlotChanged()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        var fireball = component.Grant(MakeAbility());

        // Act
        var equipped = loadout.Equip("q", "fireball");

        // Assert
        equipped.ShouldBeTrue();
        loadout.GetSlot("q").ShouldBe(fireball);
        loadout.IsEquipped("fireball").ShouldBeTrue();
        log.ShouldBe(["q:fireball"]);

        root.Free();
    }

    [TestCase]
    public void Equip_WhenTheAbilityIsNotHeldOrTheSlotUnknown_ReturnsFalse()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility());

        // Act
        var notHeld = loadout.Equip("q", "dash");
        var unknownSlot = loadout.Equip("r", "fireball");

        // Assert
        notHeld.ShouldBeFalse();
        unknownSlot.ShouldBeFalse();
        log.ShouldBeEmpty();

        root.Free();
    }

    [TestCase]
    public void Equip_WhenTheSlotKindDiffers_RefusesTheAbility()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "thorns", slotKind: "passive"));

        // Act
        var activeInPassive = loadout.Equip("passive", "fireball");
        var passiveInPassive = loadout.Equip("passive", "thorns");

        // Assert
        activeInPassive.ShouldBeFalse();
        loadout.CanEquip("passive", "fireball").ShouldBeFalse();
        passiveInPassive.ShouldBeTrue();
        log.ShouldBe(["passive:thorns"]);

        root.Free();
    }

    [TestCase]
    public void Equip_WhenTheSlotHasNoKind_TakesAnyAbility()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        component.Grant(MakeAbility(id: "thorns", slotKind: "passive"));

        // Act
        var equipped = loadout.Equip("q", "thorns");

        // Assert
        equipped.ShouldBeTrue();

        root.Free();
    }

    [TestCase]
    public void Equip_WhenTheAbilityIsInAnotherSlot_MovesIt()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility());
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        loadout.Equip("w", "fireball");

        // Assert
        Equipped(loadout).ShouldBe([null, "fireball", null]);
        log.ShouldBe(["q:-", "w:fireball"]);

        root.Free();
    }

    [TestCase]
    public void Unequip_EmptiesTheSlot()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility());
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        var unequipped = loadout.Unequip("q");

        // Assert
        unequipped.ShouldBeTrue();
        loadout.GetSlot("q").ShouldBeNull();
        loadout.IsEquipped("fireball").ShouldBeFalse();
        log.ShouldBe(["q:-"]);

        root.Free();
    }

    [TestCase]
    public void Swap_ExchangesTwoSlots()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        loadout.Equip("q", "fireball");
        loadout.Equip("w", "dash");
        log.Clear();

        // Act
        var swapped = loadout.Swap("q", "w");

        // Assert
        swapped.ShouldBeTrue();
        Equipped(loadout).ShouldBe(["dash", "fireball", null]);
        log.ShouldBe(["q:dash", "w:fireball"]);

        root.Free();
    }

    [TestCase]
    public void Swap_WhenASlotRefusesTheOthersAbility_ChangesNothing()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "thorns", slotKind: "passive"));
        loadout.Equip("q", "fireball");
        loadout.Equip("passive", "thorns");
        log.Clear();

        // Act
        var swapped = loadout.Swap("q", "passive");

        // Assert
        swapped.ShouldBeFalse();
        Equipped(loadout).ShouldBe(["fireball", null, "thorns"]);
        log.ShouldBeEmpty();

        root.Free();
    }

    [TestCase]
    public void Revoke_WhenTheAbilityIsEquipped_EmptiesItsSlot()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        component.Grant(MakeAbility());
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        component.Revoke("fireball");

        // Assert
        loadout.GetSlot("q").ShouldBeNull();
        loadout.IsEquipped("fireball").ShouldBeFalse();
        log.ShouldBe(["q:-"]);

        root.Free();
    }

    [TestCase]
    public void SlotChanged_WhenAHeldAbilityLeavesItsSlot_CancelsTheHold()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        var bow = component.Grant(MakeAbility(id: "bow", maxChargeTime: 2))!;
        loadout.Equip("q", "bow");
        component.BeginCharge("bow");

        // Act
        loadout.Swap("q", "w");

        // Assert
        bow.IsCharging.ShouldBeFalse();

        root.Free();
    }

    // ---- Activation ----

    [TestCase]
    public void ActivateSlot_ActivatesTheAbilityInTheSlot()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        component.Grant(MakeAbility());
        loadout.Equip("q", "fireball");
        var activated = new List<string>();
        component.AbilityActivated += ability => activated.Add(ability.Id);

        // Act
        var filled = loadout.ActivateSlot("q");
        var empty = loadout.ActivateSlot("w");

        // Assert
        filled.ShouldBeTrue();
        empty.ShouldBeFalse();
        activated.ShouldBe(["fireball"]);

        root.Free();
    }

    [TestCase]
    public void Activate_WhenTheAbilityIsNotEquipped_IsBlocked()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        component.Grant(MakeAbility());
        var failures = new List<AbilityFailureReason>();
        component.ActivationFailed += (_, reason) => failures.Add(reason);

        // Act
        var whileUnequipped = component.Activate("fireball");
        loadout.Equip("q", "fireball");
        var whileEquipped = component.Activate("fireball");

        // Assert
        whileUnequipped.ShouldBeFalse();
        failures.ShouldBe([AbilityFailureReason.Blocked]);
        whileEquipped.ShouldBeTrue();

        root.Free();
    }

    [TestCase]
    public void Activate_WhenEquippingIsNotRequired_WorksWhileUnequipped()
    {
        // Arrange
        var (root, component, _, _) = CreateLoadout(requireEquipped: false);
        component.Grant(MakeAbility());

        // Act
        var activated = component.Activate("fireball");

        // Assert
        activated.ShouldBeTrue();

        root.Free();
    }

    [TestCase]
    public void Advance_WhileUnequipped_KeepsTheCooldownRunning()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        var fireball = component.Grant(MakeAbility(cooldown: 4))!;
        loadout.Equip("q", "fireball");
        loadout.ActivateSlot("q");
        loadout.Unequip("q");

        // Act
        component.Advance(4);

        // Assert
        fireball.IsReady.ShouldBeTrue();

        root.Free();
    }

    // ---- Auto-equip ----

    [TestCase]
    public void Ready_WhenAutoEquipping_FillsTheSlotsThatAcceptEachHeldAbility()
    {
        // Arrange
        var root = new Node();
        var component = new AbilityComponent();
        component.Grant(MakeAbility(id: "thorns", slotKind: "passive"));
        component.Grant(MakeAbility(id: "fireball"));
        var loadout = new AbilityLoadout()
            .With(AbilityLoadout.PropertyName.Target, component)
            .With(
                AbilityLoadout.PropertyName.Slots,
                new Godot.Collections.Array<AbilitySlotDefinition>
                {
                    new() { Id = "passive", Kind = "passive" },
                    new() { Id = "active", Kind = "active" },
                    new() { Id = "any" },
                }
            );
        root.AddChild(component);
        root.AddChild(loadout);

        // Act
        loadout._Ready();

        // Assert
        Equipped(loadout).ShouldBe(["thorns", null, "fireball"]);

        root.Free();
    }

    [TestCase]
    public void Grant_WhenAutoEquipping_TakesTheFirstFreeSlotUntilNoneIsLeft()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout(autoEquip: true);

        // Act
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        component.Grant(MakeAbility(id: "leap"));

        // Assert
        Equipped(loadout).ShouldBe(["fireball", "dash", null]);
        loadout.IsEquipped("leap").ShouldBeFalse();

        root.Free();
    }

    // ---- Monitoring ----

    [TestCase]
    public void MonitorAbilityComponent_WhenTheComponentChanges_EmptiesTheSlots()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        component.Grant(MakeAbility());
        loadout.Equip("q", "fireball");
        var other = new AbilityComponent();
        root.AddChild(other);
        other.Grant(MakeAbility(id: "dash"));

        // Act
        loadout.MonitorAbilityComponent(other);

        // Assert
        loadout.Target.ShouldBe(other);
        Equipped(loadout).ShouldBe([null, null, null]);
        loadout.Equip("q", "dash").ShouldBeTrue();
        component.Activate("fireball").ShouldBeTrue();

        root.Free();
    }

    [TestCase]
    public void ExitTree_StopsListeningUntilTheLoadoutReenters()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(root);
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        loadout.Equip("q", "dash");

        // Act
        root.RemoveChild(loadout);
        var whileAway = component.Activate("fireball");
        root.AddChild(loadout);
        var afterReturning = component.Activate("fireball");

        // Assert
        whileAway.ShouldBeTrue();
        afterReturning.ShouldBeFalse();
        Equipped(loadout).ShouldBe(["dash", null, null]);

        root.Free();
    }

    // ---- Saving ----

    [TestCase]
    public void SaveAndLoad_RestoresWhatEachSlotHeld()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        loadout.Equip("w", "fireball");
        var data = loadout.Save();
        loadout.Equip("q", "dash");
        loadout.Unequip("w");

        // Act
        loadout.Load(data);

        // Assert
        Equipped(loadout).ShouldBe([null, "fireball", null]);

        root.Free();
    }

    [TestCase]
    public void Load_WhenTheAbilityIsGrantedLater_FillsItsSlotThen()
    {
        // Arrange
        var (root, component, loadout, log) = CreateLoadout();
        var data = new Godot.Collections.Dictionary<string, Variant>
        {
            ["slots"] = new Godot.Collections.Dictionary<string, string>
            {
                ["w"] = "fireball",
                ["gone"] = "dash",
            },
        };

        // Act
        loadout.Load(data);
        var beforeGrant = loadout.GetSlot("w");
        var fireball = component.Grant(MakeAbility());

        // Assert
        beforeGrant.ShouldBeNull();
        loadout.GetSlot("w").ShouldBe(fireball);
        log.ShouldBe(["w:-", "w:fireball"]);

        root.Free();
    }

    [TestCase]
    public void Load_WhenTheDataHasNoSlots_EmptiesTheLoadout()
    {
        // Arrange
        var (root, component, loadout, _) = CreateLoadout();
        component.Grant(MakeAbility());
        loadout.Equip("q", "fireball");

        // Act
        loadout.Load([]);

        // Assert
        Equipped(loadout).ShouldBe([null, null, null]);

        root.Free();
    }
}
