using System;
using System.Linq;
using Timberborn.Attractions;
using Timberborn.NeedSpecs;

namespace AttractionNeeds;

#if false
[HarmonyPatch]
public static class Attractions
{
    [HarmonyPatch(typeof(Attraction), nameof(Attraction.Awake)), HarmonyPostfix]
    public static void AwakePostfix(Attraction __instance)
    {
        var allEffects = __instance.GetComponent<AttractionSpec>().Effects;

        if (allEffects.Any(item => item.NeedId.Contains("Filth", StringComparison.OrdinalIgnoreCase)))
        {
            var factionEffects = allEffects.Where((ContinuousEffectSpec spec) => __instance._factionNeedService.IsCurrentFactionNeed(spec.NeedId)).ToList();
        }
    }
}
#endif
