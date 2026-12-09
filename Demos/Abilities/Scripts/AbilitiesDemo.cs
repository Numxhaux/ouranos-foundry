using System;
using Godot;
using Ouranos.Foundry.Features.Abilities.Nodes;
using Ouranos.Foundry.Features.Abilities.Resources;
using Ouranos.Foundry.Features.Abilities.Types;
using Ouranos.Foundry.Features.Health.Nodes;

namespace Ouranos.Foundry.Demos.Abilities;

/// <summary>
/// The abilities are plain resources. This script owns the mana pool, tells the component
/// how each <c>CostType</c> is paid, and gives the abilities their effects through
/// <c>AbilityActivated</c>. An <see cref="AbilityLoadout"/> equips four of them at a time,
/// and a standalone <see cref="Cooldown"/> paces the auto-attack.
/// </summary>
public partial class AbilitiesDemo : Control
{
    private const float MaxMana = 100f;
    private const float ManaPerSecond = 6f;
    private const float AutoAttackDamage = 5f;
    private const float BeamDamagePerSecond = 30f;

    // Where the jumper stands in its area, which is also how high a full charge takes it.
    private const float JumperGroundY = 86f;

    [Export]
    public HealthComponent? Health { get; private set; }

    [Export]
    public AbilityComponent? Abilities { get; private set; }

    [Export]
    public AbilityLoadout? Loadout { get; private set; }

    [Export]
    public HealthComponent? DummyHealth { get; private set; }

    [Export]
    public Cooldown? AutoAttack { get; private set; }

    [Export]
    public Label? ManaLabel { get; private set; }

    [Export]
    public ProgressBar? ManaBar { get; private set; }

    [Export]
    public Label? DummyLabel { get; private set; }

    [Export]
    public ProgressBar? AutoAttackBar { get; private set; }

    [Export]
    public Container? ActionButtons { get; private set; }

    [Export]
    public OptionButton? SlotPicker { get; private set; }

    [Export]
    public Container? EquipButtons { get; private set; }

    [Export]
    public RichTextLabel? EventLog { get; private set; }

    [Export]
    public Control? Jumper { get; private set; }

    private float _mana = MaxMana;

    public override void _Ready()
    {
        if (
            Health is null
            || Abilities is null
            || Loadout is null
            || DummyHealth is null
            || AutoAttack is null
        )
        {
            GD.PushError(
                "AbilitiesDemo: Health, Abilities, Loadout, DummyHealth and AutoAttack must be assigned."
            );
            return;
        }

        // The component never touches a pool itself: it asks whether the cost can be
        // paid, then asks for it to be paid.
        Abilities.CostCheck = CanPay;
        Abilities.CostPayer = Pay;

        Abilities.AbilityActivated += OnAbilityActivated;
        Abilities.ActivationFailed += OnActivationFailed;
        Abilities.AbilityReady += OnAbilityReady;
        Abilities.ChargeStarted += OnChargeStarted;
        Abilities.ChargeCancelled += OnChargeCancelled;
        DummyHealth.HealthChanged += OnDummyHealthChanged;
        DummyHealth.HealthDepleted += OnDummyDepleted;
        OnDummyHealthChanged(DummyHealth.CurrentHealth, DummyHealth.MaxHealth);

        // The player picks the loadout here, so it starts from a chosen one rather than
        // from AutoEquip.
        string[] starting = ["fireball", "knives", "spark", "leap"];
        var slots = Loadout.GetSlots();
        for (var i = 0; i < slots.Length && i < starting.Length; i++)
        {
            Loadout.Equip(slots[i], starting[i]);
        }

        Loadout.SlotChanged += OnSlotChanged;
        BuildEquipControls();

        AutoAttack.BecameReady += OnAutoAttackReady;
        AutoAttack.Start();

        var reset = new Button { Text = "Reset cooldowns" };
        reset.Connect(BaseButton.SignalName.Pressed, Callable.From(Abilities.ResetCooldowns));
        ActionButtons?.AddChild(reset);

        var silence = new CheckButton { Text = "Silenced" };
        silence.Connect(
            BaseButton.SignalName.Toggled,
            Callable.From((bool silenced) => Abilities.SetEnabled(!silenced))
        );
        ActionButtons?.AddChild(silence);
    }

    public override void _ExitTree()
    {
        if (Abilities is not null)
        {
            Abilities.CostCheck = null;
            Abilities.CostPayer = null;
            Abilities.AbilityActivated -= OnAbilityActivated;
            Abilities.ActivationFailed -= OnActivationFailed;
            Abilities.AbilityReady -= OnAbilityReady;
            Abilities.ChargeStarted -= OnChargeStarted;
            Abilities.ChargeCancelled -= OnChargeCancelled;
        }

        if (Loadout is not null)
        {
            Loadout.SlotChanged -= OnSlotChanged;
        }

        if (DummyHealth is not null)
        {
            DummyHealth.HealthChanged -= OnDummyHealthChanged;
            DummyHealth.HealthDepleted -= OnDummyDepleted;
        }

        if (AutoAttack is not null)
        {
            AutoAttack.BecameReady -= OnAutoAttackReady;
        }
    }

    public override void _Process(double delta)
    {
        _mana = Math.Min(_mana + ManaPerSecond * (float)delta, MaxMana);

        ManaBar?.Value = _mana;
        ManaLabel?.Text = $"Mana {_mana:F0} / {MaxMana:F0}";
        AutoAttackBar?.Value = AutoAttack?.Progress ?? 0;

        // The beam's effect lasts as long as it's held; the component drains its cost.
        if (Abilities?.GetAbility("beam") is { IsCharging: true })
        {
            DummyHealth?.Damage(BeamDamagePerSecond * (float)delta);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        // The number keys activate the slots in bar order. Charged abilities are held
        // while the key is.
        if (
            Abilities is null
            || Loadout is null
            || @event is not InputEventKey { Echo: false } key
            || key.Keycode < Key.Key1
            || key.Keycode > Key.Key9
        )
        {
            return;
        }

        var slots = Loadout.GetSlots();
        var index = (int)(key.Keycode - Key.Key1);
        if (index >= slots.Length || Loadout.GetSlot(slots[index]) is not { } ability)
        {
            return;
        }

        if (!key.Pressed)
        {
            Abilities.ReleaseCharge(ability.Id);
        }
        else if (ability.Definition.IsCharged)
        {
            Abilities.BeginCharge(ability.Id);
        }
        else
        {
            Abilities.Activate(ability.Id);
        }
    }

    private void BuildEquipControls()
    {
        if (Abilities is null || Loadout is null || SlotPicker is null || EquipButtons is null)
        {
            return;
        }

        for (var i = 0; i < Loadout.Slots.Count; i++)
        {
            var kind = Loadout.Slots[i].Kind;
            SlotPicker.AddItem(kind.IsEmpty ? $"Slot {i + 1}" : $"Slot {i + 1} ({kind} only)");
        }

        foreach (var ability in Abilities.GetAbilities())
        {
            var button = new Button { Text = ability.Definition.DisplayName };
            button.Connect(
                BaseButton.SignalName.Pressed,
                Callable.From(() => EquipInPickedSlot(ability))
            );
            EquipButtons.AddChild(button);
        }

        var clear = new Button { Text = "Clear slot" };
        clear.Connect(
            BaseButton.SignalName.Pressed,
            Callable.From(() => Loadout.Unequip(Loadout.GetSlots()[SlotPicker.Selected]))
        );
        EquipButtons.AddChild(clear);
    }

    private void EquipInPickedSlot(AbilityInstance ability)
    {
        if (Loadout is null || SlotPicker is null)
        {
            return;
        }

        // Refused when the slot's kind isn't the ability's.
        if (!Loadout.Equip(Loadout.GetSlots()[SlotPicker.Selected], ability.Id))
        {
            Log(
                $"{SlotPicker.GetItemText(SlotPicker.Selected)} doesn't take "
                    + $"{ability.Definition.DisplayName}."
            );
        }
    }

    private void OnSlotChanged(StringName slot, AbilityInstance? ability)
    {
        Log(
            ability is null
                ? $"{slot} is empty."
                : $"{slot} holds {ability.Definition.DisplayName}."
        );
    }

    private bool CanPay(AbilityInstance ability, float cost)
    {
        // Paying in health must not kill the caster.
        return ability.Definition.CostType == "health"
            ? Health is not null && Health.CurrentHealth > cost
            : _mana >= cost;
    }

    private void Pay(AbilityInstance ability, float cost)
    {
        if (ability.Definition.CostType == "health")
        {
            Health?.Damage(cost);
        }
        else
        {
            _mana -= cost;
        }
    }

    private void OnAbilityActivated(AbilityInstance ability)
    {
        Log($"{ability.Definition.DisplayName}!");

        switch (ability.Id.ToString())
        {
            case "fireball":
                DummyHealth?.Damage(40f);
                break;
            case "knives":
                DummyHealth?.Damage(12f);
                break;
            case "spark":
                DummyHealth?.Damage(6f);
                break;
            case "second_wind":
                Health?.Heal(40f);
                break;
            case "blood_pact":
                _mana = Math.Min(_mana + 50f, MaxMana);
                break;
            case "leap":
                // The charge is still set here, and the cost was scaled by it.
                Jump(JumperGroundY * ability.Charge);
                Log(
                    $"Jumped at {ability.Charge:P0} charge for "
                        + $"{ability.Definition.Cost * ability.Charge:F0} mana."
                );
                break;
            case "beam":
                Log($"Held for {ability.ChargeTime:F1}s.");
                break;
        }
    }

    private void OnActivationFailed(AbilityInstance ability, AbilityFailureReason reason)
    {
        Log($"{ability.Definition.DisplayName} failed: {reason}.");
    }

    private void OnAbilityReady(AbilityInstance ability)
    {
        Log($"{ability.Definition.DisplayName} is ready.");
    }

    private void OnChargeStarted(AbilityInstance ability)
    {
        Log($"Holding {ability.Definition.DisplayName}...");
    }

    private void OnChargeCancelled(AbilityInstance ability)
    {
        Log($"{ability.Definition.DisplayName} was let go too early.");
    }

    private void Jump(float height)
    {
        if (Jumper is null)
        {
            return;
        }

        var tween = CreateTween();
        tween
            .TweenProperty(Jumper, "position:y", JumperGroundY - height, 0.25)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.Out);
        tween
            .TweenProperty(Jumper, "position:y", JumperGroundY, 0.25)
            .SetTrans(Tween.TransitionType.Quad)
            .SetEase(Tween.EaseType.In);
    }

    private void OnAutoAttackReady()
    {
        DummyHealth?.Damage(AutoAttackDamage);
        AutoAttack?.Start();
    }

    private void OnDummyHealthChanged(float current, float max)
    {
        DummyLabel?.Text = $"Training dummy HP {current:F0} / {max:F0}";
    }

    private void OnDummyDepleted()
    {
        Log("The training dummy falls apart and is rebuilt.");
        DummyHealth?.Heal(DummyHealth.MaxHealth);
    }

    private void Log(string message)
    {
        EventLog?.AppendText($"{message}\n");
    }
}
