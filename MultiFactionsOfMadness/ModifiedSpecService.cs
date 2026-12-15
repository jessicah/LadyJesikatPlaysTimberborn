using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Timberborn.AssetSystem;
using Timberborn.BlueprintSystem;
using Timberborn.Common;
using Timberborn.SerializationSystem;
using Timberborn.SingletonSystem;
using UnityEngine;

namespace MultiFactionsOfMadness;

/// <summary>
/// This can't actually override the implementation of the ISpecService, so
/// we don't yet have a way to create blueprints on the fly.
/// 
/// It seems like Harmony is the only way to patch the internal implementation
/// of the ISpecService interface in order to modify how blueprints can be
/// loaded.
/// 
/// The concrete implementation is in Timberborn.BlueprintSystem.SpecService,
/// which is replicated below, just with extra debug logging added.
/// </summary>
public class ModifiedSpecService : ISpecService, ILoadableSingleton
{
    public ModifiedSpecService(SerializedObjectReaderWriter serializedObjectReaderWriter, BlueprintDeserializer blueprintDeserializer, BlueprintFileBundleLoader blueprintFileBundleLoader, BlueprintSourceService blueprintSourceService, IAssetLoader assetLoader, IEnumerable<IBlueprintModifierProvider> blueprintModifierProviders)
    {
        Debug.LogWarning($"ModifiedSpecService::ctor");

        this._serializedObjectReaderWriter = serializedObjectReaderWriter;
        this._blueprintDeserializer = blueprintDeserializer;
        this._blueprintFileBundleLoader = blueprintFileBundleLoader;
        this._blueprintSourceService = blueprintSourceService;
        this._assetLoader = assetLoader;
        this._blueprintModifierProviders = blueprintModifierProviders.ToImmutableArray<IBlueprintModifierProvider>();
    }

    public void Load()
    {
        Debug.LogWarning($"ModifiedSpecService::Load()");

        TextAsset textAsset = this._assetLoader.Load<TextAsset>(SpecService.BlueprintListAssetPath);
        string[] array = this._serializedObjectReaderWriter.ReadJson(textAsset.text).GetArray<string>("Blueprints");
        using (IEnumerator<BlueprintFileBundle> enumerator = this._blueprintFileBundleLoader.GetBundles(string.Empty, array).GetEnumerator())
        {
            while (enumerator.MoveNext())
            {
                BlueprintFileBundle blueprintBundle = enumerator.Current;
                Lazy<Blueprint> lazy = new Lazy<Blueprint>(() => this.Deserialize(blueprintBundle));
                this._cachedBlueprintsByPath.Add(blueprintBundle.Path, lazy);
                SerializedObject serializedObject = this._serializedObjectReaderWriter.ReadJsons(blueprintBundle.Jsons);
                foreach (Type type in this._blueprintDeserializer.GetSpecTypes(serializedObject))
                {
                    this._cachedBlueprintsBySpecs.GetOrAdd(type).Add(lazy);
                }
            }
        }
    }

    public Blueprint GetBlueprint(string blueprintPath)
    {
        Debug.LogWarning($"ModifiedSpecService::GetBlueprint({blueprintPath})");

        string text = AssetPathHelper.NormalizePath(blueprintPath);
        Lazy<Blueprint> lazy;
        if (this._cachedBlueprintsByPath.TryGetValue(text, out lazy))
        {
            return lazy.Value;
        }
        throw new ArgumentException("Blueprint not found at path: " + blueprintPath);
    }

    public T GetSingleSpec<T>() where T : ComponentSpec
    {
        Debug.LogWarning($"ModifiedSpecService::GetSingleSpec<{typeof(T)}>()");

        List<Lazy<Blueprint>> orDefault = this._cachedBlueprintsBySpecs.GetOrDefault(typeof(T));
        int count = orDefault.Count;
        if (count > 1)
        {
            throw new Exception(string.Format("Multiple blueprints found for {0}", typeof(T)));
        }
        if (count == 0)
        {
            throw new Exception(string.Format("No blueprint found for {0}", typeof(T)));
        }
        return orDefault[0].Value.GetSpec<T>();
    }

    public IEnumerable<T> GetSpecs<T>() where T : ComponentSpec
    {
        Debug.LogWarning($"ModifiedSpecService::GetSpecs<{typeof(T)}>()");

        List<Lazy<Blueprint>> orDefault = this._cachedBlueprintsBySpecs.GetOrDefault(typeof(T));
        if (orDefault != null)
        {
            foreach (Lazy<Blueprint> lazy in orDefault)
            {
                yield return lazy.Value.GetSpec<T>();
            }
            List<Lazy<Blueprint>>.Enumerator enumerator = default(List<Lazy<Blueprint>>.Enumerator);
        }
        yield break;
    }

    private Blueprint Deserialize(BlueprintFileBundle blueprintFileBundle)
    {
        Debug.LogWarning($"ModifiedSpecService::Deserialize(name: {blueprintFileBundle.Name}, path: {blueprintFileBundle.Path})");

        foreach (IBlueprintModifierProvider blueprintModifierProvider in this._blueprintModifierProviders)
        {
            foreach (string text in blueprintModifierProvider.GetModifiers(blueprintFileBundle.Path))
            {
                blueprintFileBundle = blueprintFileBundle.AddJson(text, blueprintModifierProvider.ModifierName);
            }
        }
        Blueprint blueprint = this._blueprintDeserializer.DeserializeUnsafe(blueprintFileBundle);
        this._blueprintSourceService.Add(blueprint, blueprintFileBundle);
        return blueprint;
    }

    private static readonly string BlueprintListAssetPath = "Blueprints";

    private readonly SerializedObjectReaderWriter _serializedObjectReaderWriter;

    private readonly BlueprintDeserializer _blueprintDeserializer;

    private readonly BlueprintFileBundleLoader _blueprintFileBundleLoader;

    private readonly BlueprintSourceService _blueprintSourceService;

    private readonly IAssetLoader _assetLoader;

    private readonly ImmutableArray<IBlueprintModifierProvider> _blueprintModifierProviders;

    private readonly Dictionary<string, Lazy<Blueprint>> _cachedBlueprintsByPath = new Dictionary<string, Lazy<Blueprint>>();

    private readonly Dictionary<Type, List<Lazy<Blueprint>>> _cachedBlueprintsBySpecs = new Dictionary<Type, List<Lazy<Blueprint>>>();
}
