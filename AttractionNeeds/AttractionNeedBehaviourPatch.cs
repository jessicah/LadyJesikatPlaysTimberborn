using Bobingabout.BeaverFactionSplitNeeds;
using System;
using System.Collections.Generic;
using System.Linq;
using Timberborn.Attractions;
using Timberborn.BehaviorSystem;
using Timberborn.NeedBehaviorSystem;
using Timberborn.NeedSpecs;
using Timberborn.NeedSystem;

namespace AttractionNeeds;

[HarmonyPatch]
public static class AttractionNeedBehaviourPatch
{
    [HarmonyPatch(typeof(AttractionNeedBehavior), nameof(AttractionNeedBehavior.ApplyEffect)), HarmonyPostfix]
    public static void ApplyEffectPostfix(AttractionNeedBehavior __instance, ref Decision __result, ApplyEffectExecutor applyEffectExecutor, float lengthOfStayInHours)
    {
        // undo `if (!_attraction.SatisfiesAnyNeedToMaxValue)` if there exists an effect that doesn't have an accompanying need
        if (__instance._attraction.SatisfiesAnyNeedToMaxValue && __result.ShouldReleaseNow == false && __result.ShouldReturnToBehavior == true)
        {
            foreach (var enterer in __instance._enterable.EnterersInside)
            {
                if (enterer.TryGetComponent<BeaverFactionSplitNeeds>(out var splitNeeds))
                {
                    var needManager = splitNeeds._needManager;

                    foreach (var effect in __instance._attraction.Effects)
                    {
                        // This effect isn't needed, so use the default `ReleaseWhenFinished` decision instead.
                        if (effect.SatisfyToMaxValue && needManager.NeedSpecs.Any(need => effect.NeedId.Equals(need.Id, StringComparison.Ordinal)) == false)
                        {
                            System.Diagnostics.Debug.WriteLine($"Enterer '{enterer.Name}' lacks need {effect.NeedId}");

                            __result = Decision.ReleaseWhenFinished(applyEffectExecutor);

                            return;
                        }
                    }
                }
            }
        }
    }

#if false
    [HarmonyPatch(typeof(AttractionNeedBehavior), nameof(AttractionNeedBehavior.MaxValueNeedsAreActive)), HarmonyPostfix]
    public static void MaxValueNeedsAreActive(AttractionNeedBehavior __instance, ref bool __result, BehaviorAgent agent)
    {
        var enterable = __instance._enterable;

        if (enterable.EnterableSpec.Blueprint.Name.Contains("IrrigationTower", StringComparison.OrdinalIgnoreCase))
        {
            var enterers = enterable.EnterersInside.ToList();
        }
    }
#endif

#if false
    [HarmonyPatch(typeof(AttractionNeedBehavior), nameof(AttractionNeedBehavior.MaxValueNeedsAreActive)), HarmonyPrefix]
    public static bool MaxValueNeedsAreActivePrefix(AttractionNeedBehavior __instance, ref bool __result, BehaviorAgent agent)
    {
        if (agent.TryGetComponent<BeaverFactionSplitNeeds>(out var splitNeeds))
        {
            NeedManager needManager = splitNeeds._needManager;
            __result = false;
            IReadOnlyList<ContinuousEffectSpec> effects = __instance._attraction.Effects;
            foreach (var effect in effects)
            {
                if (effect.SatisfyToMaxValue)
                {
                    if (needManager.NeedSpecs.Any(need => effect.NeedId.Equals(need.Id, StringComparison.Ordinal)) == false)
                    {
                        __result = false;

                        System.Diagnostics.Debug.WriteLine($"MaxValueNeedsAreActive == false, as {effect.NeedId} not in the split need manager");

                        return false;
                    }

                    if (needManager.NeedPointsToMax(effect.NeedId) > AttractionNeedBehavior.MaxValueTolerance)
                    {
                        __result = false;

                        return false;
                    }

                    __result = true;
                }
            }

            return false;
        }

        return true;
    }
#endif
}
