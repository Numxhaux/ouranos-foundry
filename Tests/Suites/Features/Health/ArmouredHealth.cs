using Godot;
using Ouranos.Foundry.Features.Health.Nodes;

namespace Ouranos.Foundry.Tests.Features.Health;

/// <summary>
/// A health component with the kind of rules a game adds by overriding the modify hooks.
/// </summary>
public partial class ArmouredHealth : HealthComponent
{
    public float FireResistance { get; set; }

    public bool SurvivesLethalHits { get; set; }

    public float HealingMultiplier { get; set; } = 1f;

    public GodotObject? LastDamageSource { get; private set; }

    public StringName? LastDamageType { get; private set; }

    protected override float ModifyDamage(float amount, GodotObject? source, StringName damageType)
    {
        LastDamageSource = source;
        LastDamageType = damageType;

        if (damageType == "fire")
        {
            amount *= 1f - FireResistance;
        }

        return SurvivesLethalHits ? Mathf.Min(amount, CurrentHealth - 1f) : amount;
    }

    protected override float ModifyHeal(float amount, GodotObject? source)
    {
        return amount * HealingMultiplier;
    }
}
