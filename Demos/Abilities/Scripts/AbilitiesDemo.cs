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
/// <c>AbilityActivated</c>. A standalone <see cref="Cooldown"/> paces the auto-attack.
/// </summary>
public partial class AbilitiesDemo : Control
{
    private const float MaxMana = 100f;
    private const float ManaPerSecond = 6f;
    private const float AutoAttackDamage = 5f;

    [Export]
    public HealthComponent? Health { get; private set; }

    [Export]
    public AbilityComponent? Abilities { get; private set; }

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
    public RichTextLabel? EventLog { get; private set; }

    private float _mana = MaxMana;

    public override void _Ready()
    {
        if (Health is null || Abilities is null || DummyHealth is null || AutoAttack is null)
        {
            GD.PushError(
                "AbilitiesDemo: Health, Abilities, DummyHealth and AutoAttack must be assigned."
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
        DummyHealth.HealthChanged += OnDummyHealthChanged;
        DummyHealth.HealthDepleted += OnDummyDepleted;
        OnDummyHealthChanged(DummyHealth.CurrentHealth, DummyHealth.MaxHealth);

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
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        // The number keys activate the abilities in bar order.
        if (
            Abilities is null
            || @event is not InputEventKey { Pressed: true, Echo: false } key
            || key.Keycode < Key.Key1
            || key.Keycode > Key.Key9
        )
        {
            return;
        }

        var abilities = Abilities.GetAbilities();
        var index = (int)(key.Keycode - Key.Key1);
        if (index < abilities.Length)
        {
            Abilities.Activate(abilities[index].Id);
        }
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
