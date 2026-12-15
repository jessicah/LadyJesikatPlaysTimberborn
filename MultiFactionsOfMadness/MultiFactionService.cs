using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Timberborn.AssetSystem;
using Timberborn.BlueprintSystem;
using Timberborn.FactionSystem;
using Timberborn.Persistence;
using Timberborn.SingletonSystem;
using Timberborn.SoundSystem;
using Timberborn.WorldPersistence;
using UnityEngine;
using UnityEngine.InputSystem.Utilities;

namespace MultiFactionsOfMadness;

public class MultiFactionService(FactionSpecService factionSpecService, MultiFactionSpecService multiFactionSpecService, ISpecService specService, IAssetLoader assetLoader)
    : ISaveableSingleton, ILoadableSingleton
{
    private static readonly SingletonKey MultiFactionServiceKey = new("MultiFactionService");

    private static readonly PropertyKey<string> IdKey = new("Id");

    private readonly FactionSpecService _factionSpecService = factionSpecService;

    private readonly MultiFactionSpecService _multiFactionSpecService = multiFactionSpecService;

    private readonly ISpecService _specService = specService;

    private readonly IAssetLoader _assetLoader = assetLoader;

    public ImmutableArray<FactionSpec> FactionSpecs { get; private set; } = [];

    public void Load()
    {
        SpecService service = _specService.As<SpecService>();

        if (service is null)
        {
            Debug.LogWarning("[MultiFactionOfMadness] Not a SpecService instance");

            return;
        }

        if (service._cachedBlueprintsBySpecs.TryGetValue(typeof(FactionSpec), out var blueprints) == true)
        {
            // Can we add a new faction here? Might need the SerializedObjectReaderWriter and a raw JSON string...
            Debug.LogWarning("[MultiFactionOfMadness] can we add a new faction here?");

            var original = blueprints.First().Value;

            Debug.LogWarning($"[MultiFactionOfMadness] Original name: {original.Name}");

            var originalFaction = original.GetSpec<FactionSpec>();

            var x = originalFaction with { Id = "MultiFactionOfMadness", Order = 10, DisplayNameLocKey = "Faction.MultiFactionOfMadness.DisplayName" };

            List<ComponentSpec> specs = [];

            original.GetSpecs<ComponentSpec>(specs);

            foreach (var item in specs)
            {
                Debug.LogWarning($"Blueprint: {item.Blueprint.Name}");
            }

            specs.RemoveAll(spec => spec is FactionSpec);
            specs.Add(x);

            blueprints.Add(new System.Lazy<Blueprint>(() => new Blueprint("Faction.MultiFactionOfMadness", specs, [])));

            _factionSpecService.Factions = _factionSpecService.Factions.Add(x);
        }
    }

    public void Save(ISingletonSaver singletonSaver)
    {

    }
}