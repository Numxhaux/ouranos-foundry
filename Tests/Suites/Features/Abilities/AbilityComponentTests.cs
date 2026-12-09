using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Ouranos.Foundry.Core.Types;
using Ouranos.Foundry.Features.Abilities.Nodes;
using Ouranos.Foundry.Features.Abilities.Resources;
using Shouldly;

namespace Ouranos.Foundry.Tests.Features.Abilities;

[TestSuite]
[RequireGodotRuntime]
public class AbilityComponentTests
{
    private static (TunableAbilityComponent component, List<string> log) CreateComponent(
        UpdateMode updateMode = UpdateMode.Manual
    )
    {
        var log = new List<string>();
        var component = new TunableAbilityComponent().With(
            AbilityComponent.PropertyName.UpdateMode,
            (int)updateMode
        );
        component.AbilityGranted += ability => log.Add($"Granted({ability.Id})");
        component.AbilityRevoked += ability => log.Add($"Revoked({ability.Id})");
        component.AbilityActivated += ability => log.Add($"Activated({ability.Id})");
        component.ActivationFailed += (ability, reason) =>
            log.Add($"Failed({ability.Id},{reason})");
        component.ChargeRestored += ability =>
            log.Add($"ChargeRestored({ability.Id},{ability.Charges})");
        component.AbilityReady += ability => log.Add($"Ready({ability.Id})");
        return (component, log);
    }

    private static AbilityDefinition MakeAbility(
        string id = "fireball",
        float cost = 0f,
        string costType = "",
        double cooldown = 4,
        int maxCharges = 1
    )
    {
        return new AbilityDefinition
        {
            Id = id,
            Cost = cost,
            CostType = costType,
            Cooldown = cooldown,
            MaxCharges = maxCharges,
        };
    }

    /// <summary>
    /// A pool of 100 wired through the cost delegates, with a log of what was paid.
    /// </summary>
    private static (float[] pool, List<string> payments) WirePool(AbilityComponent component)
    {
        float[] pool = [100f];
        var payments = new List<string>();
        component.CostCheck = (_, cost) => pool[0] >= cost;
        component.CostPayer = (ability, cost) =>
        {
            pool[0] -= cost;
            payments.Add($"{ability.Id}:{cost}:{ability.Definition.CostType}");
        };
        return (pool, payments);
    }

    // ---- Grant and revoke ----

    [TestCase]
    public void Ready_GrantsTheExportedAbilitiesInOrder()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Set(
            AbilityComponent.PropertyName.Abilities,
            new Godot.Collections.Array<AbilityDefinition>
            {
                MakeAbility(id: "fireball"),
                MakeAbility(id: "dash"),
            }
        );

        // Act
        component._Ready();

        // Assert
        component
            .GetAbilities()
            .Select(ability => ability.Id.ToString())
            .ShouldBe(["fireball", "dash"]);
        log.ShouldBe(["Granted(fireball)", "Granted(dash)"]);

        component.Free();
    }

    [TestCase]
    public void Grant_AddsTheAbilityFullyChargedAndEmitsGranted()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var definition = MakeAbility(cooldown: 4, maxCharges: 2);

        // Act
        var ability = component.Grant(definition);

        // Assert
        ability.ShouldNotBeNull();
        ability.Definition.ShouldBe(definition);
        ability.Id.ToString().ShouldBe("fireball");
        ability.Charges.ShouldBe(2);
        ability.MaxCharges.ShouldBe(2);
        ability.IsReady.ShouldBeTrue();
        ability.CooldownRemaining.ShouldBe(0d);
        ability.CooldownDuration.ShouldBe(0d);
        ability.CooldownProgress.ShouldBe(1d);
        component.HasAbility("fireball").ShouldBeTrue();
        component.GetAbility("fireball").ShouldBe(ability);
        log.ShouldBe(["Granted(fireball)"]);

        component.Free();
    }

    [TestCase]
    public void Grant_WhenAlreadyGranted_ReturnsTheExistingInstanceWithoutSignal()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var first = component.Grant(MakeAbility());
        component.Activate("fireball");
        log.Clear();

        // Act
        var second = component.Grant(MakeAbility());

        // Assert
        second.ShouldBe(first);
        second!.Charges.ShouldBe(0);
        component.GetAbilities().Length.ShouldBe(1);
        log.ShouldBeEmpty();

        component.Free();
    }

    [TestCase]
    public void Grant_WhenDefinitionIsNull_ReturnsNull()
    {
        // Arrange
        var (component, log) = CreateComponent();

        // Act
        var ability = component.Grant(null);

        // Assert
        ability.ShouldBeNull();
        component.GetAbilities().ShouldBeEmpty();
        log.ShouldBeEmpty();

        component.Free();
    }

    [TestCase]
    public void Grant_WhenIdIsEmpty_ReturnsNull()
    {
        // Arrange
        var (component, log) = CreateComponent();

        // Act
        var ability = component.Grant(MakeAbility(id: ""));

        // Assert
        ability.ShouldBeNull();
        component.GetAbilities().ShouldBeEmpty();
        log.ShouldBeEmpty();

        component.Free();
    }

    [TestCase]
    public void Revoke_RemovesTheAbilityAndEmitsRevoked()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        log.Clear();

        // Act
        var revoked = component.Revoke("fireball");
        var revokedAgain = component.Revoke("fireball");

        // Assert
        revoked.ShouldBeTrue();
        revokedAgain.ShouldBeFalse();
        component.HasAbility("fireball").ShouldBeFalse();
        component.GetAbility("fireball").ShouldBeNull();
        component.GetAbilities().Single().Id.ToString().ShouldBe("dash");
        log.ShouldBe(["Revoked(fireball)"]);

        component.Free();
    }

    [TestCase]
    public void Grant_AfterRevoke_StartsFullyChargedAgain()
    {
        // Arrange
        var (component, _) = CreateComponent();
        var definition = MakeAbility();
        component.Grant(definition);
        component.Activate("fireball");
        component.Revoke("fireball");

        // Act
        var ability = component.Grant(definition)!;

        // Assert
        ability.IsReady.ShouldBeTrue();

        component.Free();
    }

    // ---- Activation ----

    [TestCase]
    public void Activate_WhenReady_UsesAChargeStartsTheCooldownAndEmitsActivated()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var ability = component.Grant(MakeAbility(cooldown: 4))!;
        log.Clear();

        // Act
        var canActivate = component.CanActivate("fireball");
        var activated = component.Activate("fireball");

        // Assert
        canActivate.ShouldBeTrue();
        activated.ShouldBeTrue();
        ability.Charges.ShouldBe(0);
        ability.IsReady.ShouldBeFalse();
        ability.CooldownRemaining.ShouldBe(4d);
        ability.CooldownDuration.ShouldBe(4d);
        ability.CooldownProgress.ShouldBe(0d);
        log.ShouldBe(["Activated(fireball)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenAbilityIsUnknown_ReturnsFalseWithoutSignal()
    {
        // Arrange
        var (component, log) = CreateComponent();

        // Act
        var canActivate = component.CanActivate("fireball");
        var activated = component.Activate("fireball");

        // Assert
        canActivate.ShouldBeFalse();
        activated.ShouldBeFalse();
        log.ShouldBeEmpty();

        component.Free();
    }

    [TestCase]
    public void Activate_WhenOutOfCharges_FailsWithOnCooldown()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var ability = component.Grant(MakeAbility(cooldown: 4))!;
        component.Activate("fireball");
        component.Advance(1);
        log.Clear();

        // Act
        var canActivate = component.CanActivate("fireball");
        var activated = component.Activate("fireball");

        // Assert
        canActivate.ShouldBeFalse();
        activated.ShouldBeFalse();
        ability.CooldownRemaining.ShouldBe(3d);
        log.ShouldBe(["Failed(fireball,OnCooldown)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenCostCannotBePaid_FailsWithCannotPayAndKeepsTheCharge()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var (pool, payments) = WirePool(component);
        var ability = component.Grant(MakeAbility(cost: 150f))!;
        log.Clear();

        // Act
        var canActivate = component.CanActivate("fireball");
        var activated = component.Activate("fireball");

        // Assert
        canActivate.ShouldBeFalse();
        activated.ShouldBeFalse();
        ability.Charges.ShouldBe(1);
        pool[0].ShouldBe(100f);
        payments.ShouldBeEmpty();
        log.ShouldBe(["Failed(fireball,CannotPay)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenCanUseReturnsFalse_FailsWithBlocked()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        component.Unusable.Add("fireball");
        log.Clear();

        // Act
        var canActivate = component.CanActivate("fireball");
        var activated = component.Activate("fireball");
        var otherActivated = component.Activate("dash");

        // Assert
        canActivate.ShouldBeFalse();
        activated.ShouldBeFalse();
        otherActivated.ShouldBeTrue();
        log.ShouldBe(["Failed(fireball,Blocked)", "Activated(dash)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenSeveralChecksFail_ReportsTheFirstInOrder()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility(cost: 10f));
        component.Activate("fireball");
        component.CostCheck = (_, _) => false;
        log.Clear();

        // Act
        component.Activate("fireball");
        component.SetEnabled(false);
        component.Activate("fireball");

        // Assert
        log.ShouldBe(["Failed(fireball,OnCooldown)", "Failed(fireball,Blocked)"]);

        component.Free();
    }

    [TestCase]
    public void CanActivate_HasNoSideEffects()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var (pool, payments) = WirePool(component);
        var ability = component.Grant(MakeAbility(cost: 10f))!;
        log.Clear();

        // Act
        var canActivate = component.CanActivate("fireball");

        // Assert
        canActivate.ShouldBeTrue();
        ability.Charges.ShouldBe(1);
        pool[0].ShouldBe(100f);
        payments.ShouldBeEmpty();
        log.ShouldBeEmpty();

        component.Free();
    }

    [TestCase]
    public void SetEnabled_WhenFalse_BlocksActivationButCooldownsKeepRunning()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var ability = component.Grant(MakeAbility(id: "fireball", cooldown: 4))!;
        component.Grant(MakeAbility(id: "dash"));
        component.Activate("fireball");
        log.Clear();

        // Act
        component.SetEnabled(false);
        var canActivate = component.CanActivate("dash");
        var activated = component.Activate("dash");
        component.Advance(4);
        component.SetEnabled(true);
        var activatedWhenEnabled = component.Activate("dash");

        // Assert
        canActivate.ShouldBeFalse();
        activated.ShouldBeFalse();
        ability.IsReady.ShouldBeTrue();
        activatedWhenEnabled.ShouldBeTrue();
        component.IsEnabled.ShouldBeTrue();
        log.ShouldBe([
            "Failed(dash,Blocked)",
            "ChargeRestored(fireball,1)",
            "Ready(fireball)",
            "Activated(dash)",
        ]);

        component.Free();
    }

    // ---- Cost ----

    [TestCase]
    public void Activate_WithCostDelegates_PaysTheCostOncePerActivation()
    {
        // Arrange
        var (component, _) = CreateComponent();
        var (pool, payments) = WirePool(component);
        component.Grant(MakeAbility(cost: 30f, costType: "mana", cooldown: 0));

        // Act
        component.Activate("fireball");
        component.Activate("fireball");

        // Assert
        pool[0].ShouldBe(40f);
        payments.ShouldBe(["fireball:30:mana", "fireball:30:mana"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WithoutCostDelegates_IsFreeWhateverTheCost()
    {
        // Arrange
        var (component, _) = CreateComponent();
        component.Grant(MakeAbility(cost: 30f));

        // Act
        var activated = component.Activate("fireball");

        // Assert
        activated.ShouldBeTrue();

        component.Free();
    }

    [TestCase]
    public void Activate_WhenCostIsZero_SkipsTheCostDelegates()
    {
        // Arrange
        var (component, _) = CreateComponent();
        var asked = 0;
        component.CostCheck = (_, _) =>
        {
            asked++;
            return false;
        };
        component.CostPayer = (_, _) => asked++;
        component.Grant(MakeAbility(cost: 0f));

        // Act
        var activated = component.Activate("fireball");

        // Assert
        activated.ShouldBeTrue();
        asked.ShouldBe(0);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenGetCostIsOverridden_ChecksAndPaysTheAdjustedCost()
    {
        // Arrange
        var (component, _) = CreateComponent();
        var (pool, payments) = WirePool(component);
        component.CostMultiplier = 0.5f;
        component.Grant(MakeAbility(cost: 150f));

        // Act
        var activated = component.Activate("fireball");

        // Assert
        activated.ShouldBeTrue();
        pool[0].ShouldBe(25f);
        payments.ShouldBe(["fireball:75:"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenCostVirtualsAreOverridden_UsesThemInsteadOfTheDelegates()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var (pool, _) = WirePool(component);
        component.Pool = 50f;
        component.Grant(MakeAbility(cost: 30f, cooldown: 0));
        log.Clear();

        // Act
        var first = component.Activate("fireball");
        var second = component.Activate("fireball");

        // Assert
        first.ShouldBeTrue();
        second.ShouldBeFalse();
        component.Pool.ShouldBe(20f);
        pool[0].ShouldBe(100f);
        log.ShouldBe(["Activated(fireball)", "Failed(fireball,CannotPay)"]);

        component.Free();
    }

    // ---- Cooldowns and charges ----

    [TestCase]
    public void Advance_WhenTheCooldownFinishes_EmitsChargeRestoredThenReady()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var ability = component.Grant(MakeAbility(cooldown: 4))!;
        component.Activate("fireball");
        log.Clear();

        // Act
        component.Advance(3);
        var progress = ability.CooldownProgress;
        var readyEarly = ability.IsReady;
        component.Advance(1);

        // Assert
        progress.ShouldBe(0.75d);
        readyEarly.ShouldBeFalse();
        ability.IsReady.ShouldBeTrue();
        ability.CooldownRemaining.ShouldBe(0d);
        component.CanActivate("fireball").ShouldBeTrue();
        log.ShouldBe(["ChargeRestored(fireball,1)", "Ready(fireball)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WithCharges_UsesThemUpAndRechargesOneAtATime()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var ability = component.Grant(MakeAbility(cooldown: 4, maxCharges: 2))!;
        log.Clear();

        // Act
        component.Activate("fireball");
        component.Advance(3);
        component.Activate("fireball");
        component.Activate("fireball");
        component.Advance(1);
        var chargesAfterFirstRecharge = ability.Charges;
        var remainingAfterFirstRecharge = ability.CooldownRemaining;
        component.Advance(4);

        // Assert
        chargesAfterFirstRecharge.ShouldBe(1);
        remainingAfterFirstRecharge.ShouldBe(4d);
        ability.Charges.ShouldBe(2);
        log.ShouldBe([
            "Activated(fireball)",
            "Activated(fireball)",
            "Failed(fireball,OnCooldown)",
            "ChargeRestored(fireball,1)",
            "Ready(fireball)",
            "ChargeRestored(fireball,2)",
        ]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenCooldownIsZero_NeverGoesOnCooldown()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var ability = component.Grant(MakeAbility(cooldown: 0))!;
        log.Clear();

        // Act
        component.Activate("fireball");
        component.Activate("fireball");

        // Assert
        ability.IsReady.ShouldBeTrue();
        ability.CooldownRemaining.ShouldBe(0d);
        log.ShouldBe(["Activated(fireball)", "Activated(fireball)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenGetCooldownIsOverridden_UsesItForTheRecharge()
    {
        // Arrange
        var (component, _) = CreateComponent();
        component.CooldownMultiplier = 0.5;
        var ability = component.Grant(MakeAbility(cooldown: 4))!;

        // Act
        component.Activate("fireball");

        // Assert
        ability.CooldownDuration.ShouldBe(2d);
        ability.CooldownRemaining.ShouldBe(2d);

        component.Free();
    }

    [TestCase]
    public void GetCooldown_IsEvaluatedWhenEachRechargeStarts()
    {
        // Arrange
        var (component, _) = CreateComponent();
        var ability = component.Grant(MakeAbility(cooldown: 4, maxCharges: 2))!;
        component.Activate("fireball");
        component.Activate("fireball");

        // Act
        component.CooldownMultiplier = 0.5;
        component.Advance(1);
        var remainingOfRunning = ability.CooldownRemaining;
        component.Advance(3);

        // Assert
        remainingOfRunning.ShouldBe(3d);
        ability.Charges.ShouldBe(1);
        ability.CooldownDuration.ShouldBe(2d);
        ability.CooldownRemaining.ShouldBe(2d);

        component.Free();
    }

    [TestCase]
    public void ResetCooldown_RestoresEveryChargeAndEmitsReadyWhereItApplies()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var fireball = component.Grant(MakeAbility(id: "fireball"))!;
        var dash = component.Grant(MakeAbility(id: "dash", maxCharges: 2))!;
        component.Activate("fireball");
        component.Activate("dash");
        log.Clear();

        // Act
        component.ResetCooldown("fireball");
        component.ResetCooldown("dash");
        component.ResetCooldown("fireball");
        component.ResetCooldown("unknown");

        // Assert
        fireball.IsReady.ShouldBeTrue();
        fireball.CooldownRemaining.ShouldBe(0d);
        dash.Charges.ShouldBe(2);
        log.ShouldBe(["ChargeRestored(fireball,1)", "Ready(fireball)", "ChargeRestored(dash,2)"]);

        component.Free();
    }

    [TestCase]
    public void ResetCooldowns_RestoresEveryAbility()
    {
        // Arrange
        var (component, log) = CreateComponent();
        var fireball = component.Grant(MakeAbility(id: "fireball"))!;
        var dash = component.Grant(MakeAbility(id: "dash"))!;
        component.Grant(MakeAbility(id: "idle"));
        component.Activate("fireball");
        component.Activate("dash");
        log.Clear();

        // Act
        component.ResetCooldowns();

        // Assert
        fireball.IsReady.ShouldBeTrue();
        dash.IsReady.ShouldBeTrue();
        log.ShouldBe([
            "ChargeRestored(fireball,1)",
            "Ready(fireball)",
            "ChargeRestored(dash,1)",
            "Ready(dash)",
        ]);

        component.Free();
    }

    // ---- Hooks and re-entrancy ----

    [TestCase]
    public void Activate_CallsOnActivatedAfterPayingAndBeforeTheSignal()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.CostPayer = (_, cost) => log.Add($"Paid({cost})");
        component.Grant(
            new RecordingAbilityDefinition
            {
                Id = "fireball",
                Cost = 10f,
                Cooldown = 4,
                Log = log,
            }
        );
        log.Clear();

        // Act
        component.Activate("fireball");
        component.Activate("fireball");

        // Assert
        log.ShouldBe([
            "Paid(10)",
            "OnActivated(fireball,0)",
            "Activated(fireball)",
            "Failed(fireball,OnCooldown)",
        ]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenAHandlerActivatesAnotherAbility_BothGoThrough()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility(id: "fireball"));
        component.Grant(MakeAbility(id: "dash"));
        component.AbilityActivated += ability =>
        {
            if (ability.Id == "fireball")
            {
                component.Activate("dash");
                component.Activate("fireball");
            }
        };
        log.Clear();

        // Act
        var activated = component.Activate("fireball");

        // Assert
        activated.ShouldBeTrue();
        log.ShouldBe(["Activated(fireball)", "Activated(dash)", "Failed(fireball,OnCooldown)"]);

        component.Free();
    }

    [TestCase]
    public void Activate_WhenAHandlerRevokesTheAbility_StillSucceeds()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility());
        component.AbilityActivated += ability => component.Revoke(ability.Id);
        log.Clear();

        // Act
        var activated = component.Activate("fireball");

        // Assert
        activated.ShouldBeTrue();
        component.HasAbility("fireball").ShouldBeFalse();
        log.ShouldBe(["Activated(fireball)", "Revoked(fireball)"]);

        component.Free();
    }

    [TestCase]
    public void Advance_WhenAHandlerRevokesAndGrants_SkipsTheRevokedAndLeavesTheNewAlone()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility(id: "fireball"));
        var dash = component.Grant(MakeAbility(id: "dash"))!;
        component.Activate("fireball");
        component.Activate("dash");
        component.AbilityReady += ability =>
        {
            if (ability.Id == "fireball")
            {
                component.Revoke("dash");
                component.Grant(MakeAbility(id: "blink"));
                component.Activate("blink");
            }
        };
        log.Clear();

        // Act
        component.Advance(4);

        // Assert
        dash.IsReady.ShouldBeFalse();
        component.GetAbility("blink")!.CooldownRemaining.ShouldBe(4d);
        log.ShouldBe([
            "ChargeRestored(fireball,1)",
            "Ready(fireball)",
            "Revoked(dash)",
            "Granted(blink)",
            "Activated(blink)",
        ]);

        component.Free();
    }

    // ---- Timing ----

    [TestCase]
    public void Process_WhenUpdateModeIsProcess_AdvancesByDelta()
    {
        // Arrange
        var (component, _) = CreateComponent(UpdateMode.Process);
        var ability = component.Grant(MakeAbility(cooldown: 4))!;
        component.Activate("fireball");

        // Act
        component._Process(1);
        component._PhysicsProcess(1);

        // Assert
        ability.CooldownRemaining.ShouldBe(3d);

        component.Free();
    }

    [TestCase]
    public void PhysicsProcess_WhenUpdateModeIsPhysics_AdvancesByDelta()
    {
        // Arrange
        var (component, _) = CreateComponent(UpdateMode.Physics);
        var ability = component.Grant(MakeAbility(cooldown: 4))!;
        component.Activate("fireball");

        // Act
        component._Process(1);
        component._PhysicsProcess(1);

        // Assert
        ability.CooldownRemaining.ShouldBe(3d);

        component.Free();
    }

    [TestCase]
    public void Advance_WhenUpdateModeIsManual_CountsCooldownsInTurns()
    {
        // Arrange
        var (component, log) = CreateComponent(UpdateMode.Manual);
        var ability = component.Grant(MakeAbility(cooldown: 2))!;
        component.Activate("fireball");
        log.Clear();

        // Act
        component._Process(5);
        component._PhysicsProcess(5);
        var remainingAfterFrames = ability.CooldownRemaining;
        component.Advance(1);
        var readyAfterOneTurn = ability.IsReady;
        component.Advance(1);

        // Assert
        remainingAfterFrames.ShouldBe(2d);
        readyAfterOneTurn.ShouldBeFalse();
        ability.IsReady.ShouldBeTrue();
        log.ShouldBe(["ChargeRestored(fireball,1)", "Ready(fireball)"]);

        component.Free();
    }

    // ---- Use checks ----

    [TestCase]
    public void Activate_WhenAnyUseCheckRefuses_IsBlocked()
    {
        // Arrange
        var (component, log) = CreateComponent();
        component.Grant(MakeAbility(cooldown: 0));
        var allowed = false;
        component.UseChecks += _ => allowed;
        component.UseChecks += _ => true;
        log.Clear();

        // Act
        var whileRefused = component.Activate("fireball");
        var canWhileRefused = component.CanActivate("fireball");
        allowed = true;
        var whileAllowed = component.Activate("fireball");

        // Assert
        whileRefused.ShouldBeFalse();
        canWhileRefused.ShouldBeFalse();
        whileAllowed.ShouldBeTrue();
        log.ShouldBe(["Failed(fireball,Blocked)", "Activated(fireball)"]);

        component.Free();
    }
}
