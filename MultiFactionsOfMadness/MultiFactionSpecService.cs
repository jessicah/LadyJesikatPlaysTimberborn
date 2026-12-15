using System.Collections.Immutable;
using System.Linq;
using Timberborn.BlueprintSystem;
using Timberborn.FactionSystem;
using Timberborn.SingletonSystem;
using UnityEngine;

namespace MultiFactionsOfMadness;

public class MultiFactionSpecService(ISpecService specService) : ILoadableSingleton
{
    private readonly ISpecService _specService = specService;

    public ImmutableArray<MultiFactionSpec> MultiFactions { get; private set; } = [];

    public ImmutableArray<FactionSpec> EnabledFactions { get; private set; } = [];

    public void Load()
    {
        MultiFactions = [.. _specService.GetSpecs<MultiFactionSpec>()];
        EnabledFactions = [.. _specService.GetSpecs<FactionSpec>()];

        Debug.LogWarning($"Loaded {MultiFactions.Length} multi-faction specs");

        foreach (var spec in MultiFactions)
        {
            Debug.LogWarning($"Loaded multi-faction spec: {spec.Id}");

            foreach (var id in spec.FactionIds)
            {
                Debug.LogWarning($"Contains faction: {id}");

                if (EnabledFactions.Any(faction => faction.Id.Equals(id, System.StringComparison.Ordinal)))
                {
                    Debug.LogWarning($"Found matching faction");
                }
                else
                {
                    Debug.LogWarning($"Unable to find matching faction");
                }
            }
        }

        Debug.LogWarning($"Enabled factions: {EnabledFactions.Length}");

        foreach (var faction in EnabledFactions)
        {
            Debug.LogWarning($"Enabled faction: {faction.Id}");
        }
    }
}
