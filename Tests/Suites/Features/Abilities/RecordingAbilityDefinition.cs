using System.Collections.Generic;
using Ouranos.Foundry.Features.Abilities.Nodes;
using Ouranos.Foundry.Features.Abilities.Resources;

namespace Ouranos.Foundry.Tests.Features.Abilities;

/// <summary>
/// Appends its hook calls to a shared log.
/// </summary>
public partial class RecordingAbilityDefinition : AbilityDefinition
{
    public List<string> Log { get; set; } = [];

    public override void OnActivated(AbilityComponent component, AbilityInstance ability)
    {
        Log.Add($"OnActivated({ability.Id},{ability.Charges})");
    }
}
