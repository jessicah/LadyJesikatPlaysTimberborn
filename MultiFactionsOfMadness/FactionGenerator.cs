using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Timberborn.AssetSystem;
using Timberborn.BlueprintSystem;
using Timberborn.Common;
using Timberborn.FactionSystem;
using Timberborn.GameFactionSystem;
using Timberborn.GoodCollectionSystem;
using Timberborn.NeedCollectionSystem;
using Timberborn.TemplateCollectionSystem;
using Timberborn.TemplateSystem;
using Timberborn.TimbermeshMaterials;
using UnityEngine;
using UnityEngine.UIElements;

namespace MultiFactionsOfMadness;

public static class Utilities
{
    public sealed class AssetRefPathComparer<T> : IEqualityComparer<AssetRef<T>> where T : UnityEngine.Object
    {
        public bool Equals(AssetRef<T> x, AssetRef<T> y) =>
            StringComparer.OrdinalIgnoreCase.Equals(x.Path, y.Path);

        public int GetHashCode(AssetRef<T> obj) =>
            StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Path);
    }

    public static IEnumerable<string> MultiFactionIds(IEnumerable<ImmutableArray<string>> originalCollections)
    {
        foreach (var collection in originalCollections)
        {
            foreach (var id in collection)
            {
                var index = id.LastIndexOf('.');
                if (index < 0)
                {
                    yield return $"{id}.MultiFactionOfMadness";
                }
                else
                {
                    yield return $"{id[..index]}.MultiFactionOfMadness";
                }
            }
        }
    }
}

[HarmonyPatch]
public static class FactionGenerator
{
    public static FactionSpec? TheMultiFaction { get; private set; }

    public static IEnumerable<string> TemplateCollectionIds { get; private set; } = [];
    public static IEnumerable<string> MaterialCollectionIds { get; private set; } = [];
    public static IEnumerable<string> GoodCollectionIds { get; private set; } = [];
    public static IEnumerable<string> NeedCollectionIds { get; private set; } = [];

    private static bool LoadInternal(FactionSpecService service)
    {
        var factions = service._specService.GetSpecs<FactionSpec>();

        var brokenKart = factions.FirstOrDefault(spec => spec.StartingBuildingId.Contains("BrokenKart", StringComparison.Ordinal));

        List<string> templateCollectionIds = [];

        foreach (var faction in factions)
        {
            Debug.LogWarning($"Processing faction: {faction.DisplayName}");

            foreach (var collectionId in faction.TemplateCollectionIds)
            {
                templateCollectionIds.Add(collectionId);
            }
        }

        if (TheMultiFaction == null)
        {
            TheMultiFaction = factions.Single(spec => spec.DisplayName.Value.Contains("Folk"))
                with
            {
                Id = "MultiFactionOfMadness",
                TemplateCollectionIds = ["TemplateCollection.MultiFactionOfMadness"],
                MaterialCollectionIds = ["MaterialCollection.MultiFactionOfMadness"],
                GoodCollectionIds = ["GoodCollection.MultiFactionOfMadness"],
                NeedCollectionIds = ["NeedCollection.MultiFactionOfMadness"],
                DisplayName = new Timberborn.LocalizationSerialization.LocalizedText("MultiFactionOfMadness"),
                Description = new Timberborn.LocalizationSerialization.LocalizedText("Automatically builds a new faction from multiple"),
                StartingBuildingId = brokenKart is null ? factions.First().StartingBuildingId : brokenKart.StartingBuildingId,
            };

            TemplateCollectionIds = [.. factions.SelectMany(spec => spec.TemplateCollectionIds).Distinct()];
            MaterialCollectionIds = [.. factions.SelectMany(spec => spec.MaterialCollectionIds).Distinct()];
            GoodCollectionIds = [.. factions.SelectMany(spec => spec.GoodCollectionIds).Distinct()];
            NeedCollectionIds = [.. factions.SelectMany(spec => spec.NeedCollectionIds).Distinct()];
        }

        service.Factions = [.. factions, TheMultiFaction];

        return false;
    }

    [HarmonyPatch(typeof(FactionSpecService), nameof(FactionSpecService.Load)), HarmonyPrefix]
    public static bool LoadPrefix(FactionSpecService __instance) => LoadInternal(__instance);

#if false
    [HarmonyPatch(typeof(FactionGoodCollectionIdsProvider), nameof(FactionGoodCollectionIdsProvider.GetGoodCollectionIds)), HarmonyPrefix]
    public static bool GetGoodCollectionIdsPrefix(FactionGoodCollectionIdsProvider __instance, ref IEnumerable<string> __result)
    {
        __result = __instance._factionService._factionSpecService.Factions
            .SelectMany(faction => faction.GoodCollectionIds).Distinct();

        return false;
    }

    [HarmonyPatch(typeof(FactionMaterialCollectionIdsProvider), nameof(FactionMaterialCollectionIdsProvider.GetMaterialCollectionIds)), HarmonyPrefix]
    public static bool GetMaterialCollectionIdsPrefix(FactionMaterialCollectionIdsProvider __instance, ref IEnumerable<string> __result)
    {
        __result = __instance._factionService._factionSpecService.Factions
            .SelectMany(faction => faction.MaterialCollectionIds).Distinct();

        return false;
    }

    [HarmonyPatch(typeof(FactionNeedCollectionIdsProvider), nameof(FactionNeedCollectionIdsProvider.GetNeedCollectionIds)), HarmonyPrefix]
    public static bool GetNeedCollectionIdsPrefix(FactionNeedCollectionIdsProvider __instance, ref IEnumerable<string> __result)
    {
        __result = __instance._factionService._factionSpecService.Factions
            .SelectMany(faction => faction.NeedCollectionIds).Distinct();

        return false;
    }

    [HarmonyPatch(typeof(FactionTemplateCollectionIdProvider), nameof(FactionTemplateCollectionIdProvider.GetTemplateCollectionIds)), HarmonyPrefix]
    public static bool GetTemplateCollectionIdsPrefix(FactionTemplateCollectionIdProvider __instance, ref IEnumerable<string> __result)
    {
        __result = __instance._factionService._factionSpecService.Factions
            .SelectMany(faction => faction.TemplateCollectionIds).Distinct().ToList();

        return false;
    }
#endif
}

[HarmonyPatch]
public static class TemplateCollectionGenerator
{
    private static Blueprint BuildCollection<T>(SpecService specService, string collectionId, IEnumerable<string> sourceCollectionIds, Func<List<T>, T> builder) where T : ComponentSpec
    {
        List<T> specs = [];

        foreach (string sourceCollectionId in sourceCollectionIds)
        {
            if (sourceCollectionId.Equals("Common", StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"Skipping source collection '{sourceCollectionId}' for generated collection '{collectionId}'.");
                continue;
            }

            //var existingBlueprints = specService._cachedBlueprintsByPath.Where(path => path.Key.Contains(sourceCollectionId, StringComparison.OrdinalIgnoreCase)).ToList();
            //var existingBlueprints = specService._cachedBluep
            var existingSpecs = specService.GetSpecs<T>();

            foreach (var spec in existingSpecs)
            {
                if (spec is TemplateCollectionSpec templateCollection && sourceCollectionIds.Contains(templateCollection.CollectionId, StringComparer.OrdinalIgnoreCase))
                {
                    specs.Add(spec);
                }
                else if (spec is MaterialCollectionSpec materialCollectionSpec && sourceCollectionIds.Contains(materialCollectionSpec.CollectionId, StringComparer.OrdinalIgnoreCase))
                {
                    specs.Add(spec);
                }
                else if (spec is GoodCollectionSpec goodCollectionSpec && sourceCollectionIds.Contains(goodCollectionSpec.CollectionId, StringComparer.OrdinalIgnoreCase))
                {
                    specs.Add(spec);
                }
                else if (spec is NeedCollectionSpec needCollectionSpec && sourceCollectionIds.Contains(needCollectionSpec.CollectionId, StringComparer.OrdinalIgnoreCase))
                {
                    specs.Add(spec);
                }
            }
#if false
            foreach (var existingBlueprint in existingBlueprints)
            {
                try
                {
                    var lazyBlueprint = existingBlueprint.Value;
                    var blueprintValue = lazyBlueprint?.Value;

                    if (blueprintValue == null)
                    {
                        Debug.LogWarning($"Blueprint for path '{existingBlueprint.Key}' is null.");
                        continue;
                    }

                    blueprintValue.GetSpecs<T>(specs);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error processing blueprint for path '{existingBlueprint.Key}': {ex.Message}");
                }
            }
#endif
        }

        var componentSpec = builder(specs);

        if (componentSpec is TemplateCollectionSpec templateCollectionSpec)
        {
            var adultSpec = templateCollectionSpec.Blueprints.Where(asset => asset.Path.Contains("Adult", StringComparison.OrdinalIgnoreCase)).ToList();

            // It's possible that there are multiple instances of the same template name in multiple blueprints; I suppose this is so that
            // faction-specific templates can be used by being defined in a faction-specific template collection. In that case, we want to
            // keep the first instance of each template name and discard the rest.
            //
            // We already have the blueprint contents loaded as a string, so need to parse the JSON to get the template name. This is a bit of a hack, but it works.
            HashSet<string> templateNames = [with(StringComparer.OrdinalIgnoreCase)];
            List<string> skippedTemplates = [];

            List<AssetRef<BlueprintAsset>> uniqueBlueprints = [];

            foreach (var childBlueprint in templateCollectionSpec.Blueprints)
            {
                var serializedObject = specService._blueprintDeserializer._serializedObjectReaderWriter.ReadJson(childBlueprint.Asset.Content);

#if false
                // Extract template name from serialized object (this is a simplified example)
                if (serializedObject.GetOrDefault<string>("Name", out var nameToken) && nameToken is string templateName)
                {
                    if (!templateNames.Add(templateName))
                    {
                        Debug.LogWarning($"Duplicate template name '{templateName}' found in blueprint '{childBlueprint.Path}'. Skipping this instance.");
                        continue;
                    }
                }
                else
                {
                    Debug.LogWarning($"Could not find 'Name' property in blueprint '{childBlueprint.Path}'.");
                }
#endif
                var contentBlueprint = specService._blueprintDeserializer.DeserializeBlueprint(serializedObject, true, [], childBlueprint.Path);

                if (contentBlueprint.HasSpec<TemplateSpec>())
                {
                    string templateName = contentBlueprint.GetSpec<TemplateSpec>().TemplateName;

                    if (templateName.Contains("Ladder", StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogWarning($"Skipping template '{templateName}' in blueprint '{childBlueprint.Path}' because it contains 'Ladder' in the name.");
                        continue;
                    }

                    if (templateNames.Add(templateName))
                    {
                        uniqueBlueprints.Add(childBlueprint);
                    }
                    else
                    {
                        Debug.LogWarning($"Duplicate template name '{templateName}' found in blueprint '{childBlueprint.Path}'. Skipping this instance.");
                        skippedTemplates.Add(templateName);
                    }
                }
                else
                {
                    uniqueBlueprints.Add(childBlueprint);
                }
            }

            templateCollectionSpec = new TemplateCollectionSpec
            {
                CollectionId = templateCollectionSpec.CollectionId,
                Blueprints = [.. uniqueBlueprints]
            };

            componentSpec = (T)(ComponentSpec)templateCollectionSpec;

            var ladders = templateCollectionSpec.Blueprints.Where(asset => asset.Path.Contains("Ladder", StringComparison.OrdinalIgnoreCase)).ToList();

            foreach (var ladder in ladders)
            {
                var serializedObject = specService._blueprintDeserializer._serializedObjectReaderWriter.ReadJson(ladder.Asset.Content);
                var contentBlueprint = specService._blueprintDeserializer.DeserializeBlueprint(serializedObject, true, [], ladder.Asset.Path);

                if (contentBlueprint.HasSpec<TemplateSpec>())
                {
                    string templateName = contentBlueprint.GetSpec<TemplateSpec>().TemplateName;
                }
            }
        }

            var blueprint = new Blueprint(collectionId, [componentSpec], []);

        specService._cachedBlueprintsByPath.Add(collectionId.ToLowerInvariant(), new Lazy<Blueprint>(() => blueprint));
        
        foreach (Type specType in blueprint.Specs.Select(spec => spec.GetType()).Distinct())
        {
            specService._cachedBlueprintsBySpecs.GetOrAdd(specType).Add(new Lazy<Blueprint>(() => blueprint));
        }

        return blueprint;
    }

    private static void LoadInternal(TemplateCollectionService service)
    {
        SpecService? specService = service._specService as SpecService;

        if (specService == null)
        {
            Console.WriteLine("Error obtaining the concrete spec service");

            return;
        }

        FactionSpec multiFaction = FactionGenerator.TheMultiFaction
            ?? throw new InvalidOperationException("The multi-faction spec must be loaded before template collections.");

        IEnumerable<Tuple<string,IEnumerable<string>>> baseCollectionIds = [
            Tuple.Create("TemplateCollection.MultiFactionOfMadness", FactionGenerator.TemplateCollectionIds),
            Tuple.Create("MaterialCollection.MultiFactionOfMadness", FactionGenerator.MaterialCollectionIds),
            Tuple.Create("GoodCollection.MultiFactionOfMadness", FactionGenerator.GoodCollectionIds),
            Tuple.Create("NeedCollection.MultiFactionOfMadness", FactionGenerator.NeedCollectionIds)
        ];

        var templateCollectionSpec = BuildCollection<TemplateCollectionSpec>(specService, "TemplateCollection.MultiFactionOfMadness", FactionGenerator.TemplateCollectionIds,
            specs => new TemplateCollectionSpec { CollectionId = "TemplateCollection.MultiFactionOfMadness", Blueprints = [.. specs.SelectMany(s => s.Blueprints).Distinct(new Utilities.AssetRefPathComparer<BlueprintAsset>())] });

        List<Blueprint> multiFactionTemplates = [
            templateCollectionSpec,
        BuildCollection<MaterialCollectionSpec>(specService, "MaterialCollection.MultiFactionOfMadness", FactionGenerator.MaterialCollectionIds,
            specs => new MaterialCollectionSpec { CollectionId = "MaterialCollection.MultiFactionOfMadness", Materials = [..specs.SelectMany(s => s.Materials).Distinct(new Utilities.AssetRefPathComparer<Material>())] }),
        BuildCollection<GoodCollectionSpec>(specService, "GoodCollection.MultiFactionOfMadness", FactionGenerator.GoodCollectionIds,
            specs => new GoodCollectionSpec { CollectionId = "GoodCollection.MultiFactionOfMadness", Goods = [..specs.SelectMany(s => s.Goods).Distinct()] }),
        BuildCollection<NeedCollectionSpec>(specService, "NeedCollection.MultiFactionOfMadness", FactionGenerator.NeedCollectionIds,
            specs => new NeedCollectionSpec { CollectionId = "NeedCollection.MultiFactionOfMadness", Needs = [..specs.SelectMany(s => s.Needs).Distinct()] }),
            ];

        IEnumerable<Blueprint> blueprints = templateCollectionSpec.Specs.Select(spec => (TemplateCollectionSpec)spec).SelectMany(spec => spec.Blueprints).Select(asset => specService.GetBlueprint(asset.Path));

        service.AllTemplates = [
            .. service.AllTemplates,
            .. multiFactionTemplates,
            .. blueprints
            ];

        Debug.LogWarning("MultiFactionsOfMadness: TemplateCollectionService has been patched to include the following templates:");
        foreach (var blueprint in service.AllTemplates)
        {
            Debug.LogWarning($" - {blueprint.Name} ({blueprint.Specs.Count()} specs)");
        }
#if false
        foreach (var (collectionId, sourceCollectionIds) in baseCollectionIds)
        {
            List<ComponentSpec> specs = [];

            foreach (string sourceCollectionId in sourceCollectionIds)
            {
                var existingBlueprints = specService._cachedBlueprintsByPath.Where(path => path.Key.Contains(sourceCollectionId, StringComparison.OrdinalIgnoreCase)).ToList();

                foreach (var existingBlueprint in existingBlueprints)
                {
                    try
                    {
                        var lazyBlueprint = existingBlueprint.Value;
                        var blueprintValue = lazyBlueprint?.Value;
                        if (blueprintValue == null)
                        {
                            Debug.LogWarning($"Blueprint for path '{existingBlueprint.Key}' is null.");
                            continue;
                        }
                        specs.AddRange(blueprintValue.Specs);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error processing blueprint for path '{existingBlueprint.Key}': {ex.Message}");
                    }
                }
            }

            var blueprint = new Blueprint(collectionId, specs, []);

            specService._cachedBlueprintsByPath.Add(collectionId.ToLowerInvariant(), new Lazy<Blueprint>(() => blueprint));

            foreach (Type specType in blueprint.Specs.Select(spec => spec.GetType()).Distinct())
            {
                specService._cachedBlueprintsBySpecs.GetOrAdd(specType).Add(new Lazy<Blueprint>(() => blueprint));
            }
            }
#endif
#if false
            string[] sourceCollectionIds = FactionGenerator.MultiFactionSourceCollectionIds
                .Where(sourceId => string.Equals(
                    Utilities.MultiFactionIds(new[] { ImmutableArray.Create(sourceId) }).Single(),
                    collectionId,
                    StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (sourceCollectionIds.Length == 0)
            {
                throw new InvalidOperationException($"No source collection was found for generated collection '{collectionId}'.");
            }

            var sourceBlueprints = new List<Blueprint>(sourceCollectionIds.Length);
            foreach (string sourceCollectionId in sourceCollectionIds)
            {
                var foundSourceBlueprints = specService._cachedBlueprintsByPath.Where(path => path.Key.EndsWithIgnoreCaseFast($"{sourceCollectionId}.blueprint"));

                if (foundSourceBlueprints.Count() == 0)
                {
                    throw new ArgumentException($"TemplateCollectionService: {sourceCollectionId} not found in cached blueprints", nameof(sourceCollectionId));
                }

                foreach (var sourceBlueprint in foundSourceBlueprints)
                {
                    if (sourceBlueprint.Value == null || sourceBlueprint.Value.Value == null)
                    {
                        throw new ArgumentException($"TemplateCollectionService: {sourceCollectionId} has a null blueprint", nameof(sourceCollectionId));
                    }
                    sourceBlueprints.Add(sourceBlueprint.Value.Value);
                }
            }

            Blueprint firstSourceBlueprint = sourceBlueprints[0];
            ImmutableArray<Blueprint> children = [.. sourceBlueprints.SelectMany(blueprint => blueprint.Children)];
            Blueprint generatedBlueprint = new Blueprint(firstSourceBlueprint.Name, firstSourceBlueprint.Specs, children);
            var lazyBlueprint = new Lazy<Blueprint>(() => generatedBlueprint);
            specService._cachedBlueprintsByPath.Add(collectionId.ToLowerInvariant(), lazyBlueprint);

            foreach (Type specType in generatedBlueprint.Specs.Select(spec => spec.GetType()).Distinct())
            {
                specService._cachedBlueprintsBySpecs.GetOrAdd(specType).Add(lazyBlueprint);
            }
#endif


#if false
        service.AllTemplates = [
            .. service.AllTemplates,
            .. multiFactionTemplates.SelectMany(spec => spec.Blueprints).Select(asset => service._specService.GetBlueprint(asset.Path))
            ];
#endif
    }

    [HarmonyPatch(typeof(TemplateCollectionService), nameof(TemplateCollectionService.Load)), HarmonyPostfix]
    public static void LoadPostfix(TemplateCollectionService __instance) => LoadInternal(__instance);
}