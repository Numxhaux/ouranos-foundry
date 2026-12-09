using System.Collections.Generic;
using GdUnit4;
using Ouranos.Foundry.Features.Abilities.Types;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Abilities;

[TestSuite]
public class LoadoutTests
{
    private static (Loadout loadout, List<string> log) CreateLoadout(params string[] slots)
    {
        var log = new List<string>();
        var loadout = new Loadout(slots.Length > 0 ? slots : ["q", "w", "e"]);
        loadout.SlotChanged += (slot, previous, current) =>
            log.Add($"{slot}:{previous ?? "-"}>{current ?? "-"}");
        return (loadout, log);
    }

    [TestCase]
    public void Constructor_KeepsTheSlotsInOrderWithoutEmptyOrRepeatedNames()
    {
        // Act
        var (loadout, _) = CreateLoadout("q", "", "w", "q");

        // Assert
        loadout.Slots.ShouldBe(["q", "w"]);
        loadout.HasSlot("w").ShouldBeTrue();
        loadout.HasSlot("e").ShouldBeFalse();
        loadout.Get("q").ShouldBeNull();
    }

    [TestCase]
    public void Equip_WhenTheSlotIsEmpty_HoldsTheId()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();

        // Act
        var equipped = loadout.Equip("q", "fireball");

        // Assert
        equipped.ShouldBeTrue();
        loadout.Get("q").ShouldBe("fireball");
        loadout.SlotOf("fireball").ShouldBe("q");
        log.ShouldBe(["q:->fireball"]);
    }

    [TestCase]
    public void Equip_WhenTheSlotIsTaken_ReplacesWhatItHeld()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        loadout.Equip("q", "dash");

        // Assert
        loadout.Get("q").ShouldBe("dash");
        loadout.SlotOf("fireball").ShouldBeNull();
        log.ShouldBe(["q:fireball>dash"]);
    }

    [TestCase]
    public void Equip_WhenTheIdIsInAnotherSlot_MovesIt()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        loadout.Equip("w", "dash");
        log.Clear();

        // Act
        loadout.Equip("w", "fireball");

        // Assert
        loadout.Get("q").ShouldBeNull();
        loadout.Get("w").ShouldBe("fireball");
        loadout.SlotOf("dash").ShouldBeNull();
        log.ShouldBe(["q:fireball>-", "w:dash>fireball"]);
    }

    [TestCase]
    public void Equip_WhenTheIdIsAlreadyThere_ChangesNothing()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        var equipped = loadout.Equip("q", "fireball");

        // Assert
        equipped.ShouldBeTrue();
        log.ShouldBeEmpty();
    }

    [TestCase]
    public void Equip_WhenTheSlotIsUnknownOrTheIdEmpty_ReturnsFalse()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();

        // Act
        var unknownSlot = loadout.Equip("r", "fireball");
        var emptyId = loadout.Equip("q", "");

        // Assert
        unknownSlot.ShouldBeFalse();
        emptyId.ShouldBeFalse();
        log.ShouldBeEmpty();
    }

    [TestCase]
    public void Unequip_EmptiesTheSlotOnce()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        var first = loadout.Unequip("q");
        var second = loadout.Unequip("q");

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        loadout.Get("q").ShouldBeNull();
        log.ShouldBe(["q:fireball>-"]);
    }

    [TestCase]
    public void Swap_ExchangesTwoSlots()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        loadout.Equip("w", "dash");
        log.Clear();

        // Act
        var swapped = loadout.Swap("q", "w");

        // Assert
        swapped.ShouldBeTrue();
        loadout.Get("q").ShouldBe("dash");
        loadout.Get("w").ShouldBe("fireball");
        log.ShouldBe(["q:fireball>dash", "w:dash>fireball"]);
    }

    [TestCase]
    public void Swap_WithAnEmptySlot_MovesTheId()
    {
        // Arrange
        var (loadout, _) = CreateLoadout();
        loadout.Equip("q", "fireball");

        // Act
        var swapped = loadout.Swap("q", "e");

        // Assert
        swapped.ShouldBeTrue();
        loadout.Get("q").ShouldBeNull();
        loadout.Get("e").ShouldBe("fireball");
    }

    [TestCase]
    public void Swap_WhenThereIsNothingToExchange_ReturnsFalse()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        log.Clear();

        // Act
        var sameSlot = loadout.Swap("q", "q");
        var bothEmpty = loadout.Swap("w", "e");
        var unknownSlot = loadout.Swap("q", "r");

        // Assert
        sameSlot.ShouldBeFalse();
        bothEmpty.ShouldBeFalse();
        unknownSlot.ShouldBeFalse();
        loadout.Get("q").ShouldBe("fireball");
        log.ShouldBeEmpty();
    }

    [TestCase]
    public void SlotChanged_WhenAHandlerReadsTheLoadout_SeesTheWholeChange()
    {
        // Arrange
        var loadout = new Loadout(["q", "w"]);
        loadout.Equip("q", "fireball");
        var seen = new List<string?>();
        loadout.SlotChanged += (_, _, _) => seen.Add(loadout.SlotOf("fireball"));

        // Act
        loadout.Equip("w", "fireball");

        // Assert
        seen.ShouldBe(["w", "w"]);
    }

    [TestCase]
    public void Clear_EmptiesEverySlot()
    {
        // Arrange
        var (loadout, log) = CreateLoadout();
        loadout.Equip("q", "fireball");
        loadout.Equip("e", "dash");
        log.Clear();

        // Act
        loadout.Clear();

        // Assert
        loadout.Get("q").ShouldBeNull();
        loadout.Get("e").ShouldBeNull();
        log.ShouldBe(["q:fireball>-", "e:dash>-"]);
    }
}
