using System.Collections.Generic;
using Ouranos.Foundry.Features.Abilities.Nodes;
using Ouranos.Foundry.Features.Abilities.Resources;

namespace Ouranos.Foundry.Tests.Features.Abilities;

/// <summary>
/// Overrides every virtual hook: scales costs and cooldowns, blocks ids, and pays from
/// its own pool when <see cref="Pool"/> is set.
/// </summary>
public partial class TunableAbilityComponent : AbilityComponent
{
    public float CostMultiplier { get; set; } = 1f;

    public double CooldownMultiplier { get; set; } = 1d;

    public HashSet<string> Unusable { get; } = [];

    public float? Pool { get; set; }

    protected override float GetCost(AbilityInstance ability, float charge)
    {
        return base.GetCost(ability, charge) * CostMultiplier;
    }

    protected override double GetCooldown(AbilityInstance ability)
    {
        return base.GetCooldown(ability) * CooldownMultiplier;
    }

    protected override bool CanUse(AbilityInstance ability)
    {
        return !Unusable.Contains(ability.Id);
    }

    protected override bool CanPayCost(AbilityInstance ability, float cost)
    {
        return Pool is { } pool ? pool >= cost : base.CanPayCost(ability, cost);
    }

    protected override void PayCost(AbilityInstance ability, float cost)
    {
        if (Pool is null)
        {
            base.PayCost(ability, cost);
            return;
        }

        Pool -= cost;
    }
}
