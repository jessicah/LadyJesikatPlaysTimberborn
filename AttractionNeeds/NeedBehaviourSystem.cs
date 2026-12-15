using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Reflection;
using Timberborn.Effects;
using Timberborn.NeedBehaviorSystem;
using Timberborn.NeedSpecs;
using Timberborn.NeedSystem;
using Timberborn.TimeSystem;
using UnityEngine;
using static Timberborn.NeedBehaviorSystem.DistrictNeedBehaviorService;

namespace AttractionNeeds;

#if false
[HarmonyPatch]
public static class Instant
{
    public static MethodBase TargetMethod() => AccessTools.Method(typeof(DistrictNeedBehaviorService), nameof(DistrictNeedBehaviorService.GetNeedBehaviors), [typeof(IReadOnlyList<InstantEffectSpec>)]);

    public static bool Prefix(DistrictNeedBehaviorService __instance, ref NeedBehaviorGroup __result, IReadOnlyList<InstantEffectSpec> effectSpecs)
    {
        string key = __instance._needBehaviorKeyGenerator.GenerateKey(effectSpecs);
        if (!__instance._needBehaviors.TryGetValue(key, out var value))
        {
            IEnumerable<string> needs = effectSpecs.Select((InstantEffectSpec effect) => effect.NeedId);
            IEnumerable<InstantEffect> effects = effectSpecs.Select((InstantEffectSpec effect) => InstantEffect.FromSpec(effect, 100));
            value = new NeedBehaviorGroup(needs, effects);
            __instance._needBehaviors[key] = value;
        }
        __result = value;

        return false;
    }
}
#endif

#if false
[HarmonyPatch]
public static class Continuous
{
    public static MethodBase TargetMethod() => AccessTools.Method(typeof(DistrictNeedBehaviorService), nameof(DistrictNeedBehaviorService.GetNeedBehaviors), [typeof(IReadOnlyList<ContinuousEffectSpec>)]);

    public static bool Prefix(DistrictNeedBehaviorService __instance, ref NeedBehaviorGroup __result, IReadOnlyList<ContinuousEffectSpec> effectSpecs)
    {
        string key = __instance._needBehaviorKeyGenerator.GenerateKey(effectSpecs);
        if (!__instance._needBehaviors.TryGetValue(key, out var value))
        {
            IEnumerable<string> needs = effectSpecs.Select((ContinuousEffectSpec effect) => effect.NeedId);
            IEnumerable<InstantEffect> effects = effectSpecs.Select((ContinuousEffectSpec effect) => InstantEffect.DiscretizeContinuousEffect(effect.NeedId));
            value = new NeedBehaviorGroup(needs, effects);
            __instance._needBehaviors[key] = value;
        }
        __result = value;

        return false;
    }
}
#endif

[HarmonyPatch]
public static class NeedBehaviourSystem
{
#if false
    [HarmonyPatch(typeof(DistrictNeedBehaviorService), nameof(DistrictNeedBehaviorService.PickBestAction)), HarmonyPrefix]
    public static bool PickBestActionPrefix(DistrictNeedBehaviorService __instance, ref AppraisedAction? __result, NeedManager needManager, Vector3 essentialActionPosition, float hoursLeftForNonEssentialActions, NeedFilter needFilter)
    {
        __instance.AppraiseNeedBehaviors(needManager, needFilter);
        AppraisedAction? result = __instance.PickShortestAction(needManager, essentialActionPosition, hoursLeftForNonEssentialActions, needFilter.OnlyCriticalStateNeeds);
        __instance._appraisedNeedBehaviors.Clear();
        __result = result;

        return false;
    }
#endif

#if false
    [HarmonyPatch(typeof(DistrictNeedBehaviorService), nameof(DistrictNeedBehaviorService.AppraiseNeedBehaviors)), HarmonyPrefix]
    public static bool AppraiseNeedBehaviorsPrefix(DistrictNeedBehaviorService __instance, NeedManager needManager, NeedFilter needFilter)
    {
        Appraiser component = needManager.GetComponent<Appraiser>();
        foreach (var keyValue in __instance._needBehaviors)
        {
            if (keyValue.Key.Equals("FilthLidoWetFurContinuous", System.StringComparison.Ordinal))
            {
                Console.WriteLine("Have the public bath!");
            }

            var value = keyValue.Value;
            float num = component.AppraiseEffects(value.Effects, needFilter);
            if (num > 0f)
            {
                __instance._appraisedNeedBehaviors.Add(new AppraisedNeedBehaviorGroup(value, num));
            }
        }

        return false;
    }
#endif

#if false
    [HarmonyPatch(typeof(DistrictNeedBehaviorService), nameof(DistrictNeedBehaviorService.PickShortestAction)), HarmonyPrefix]
    public static bool PickShortestActionPrefix(DistrictNeedBehaviorService __instance, ref AppraisedAction? __result, NeedManager needManager, Vector3 essentialActionPosition, float hoursLeftForNonEssentialActions, bool onlyNeedsInCriticalState)
    {
        ActionDurationCalculator component = needManager.GetComponent<ActionDurationCalculator>();
        foreach (AppraisedNeedBehaviorGroup appraisedNeedBehavior in __instance._appraisedNeedBehaviors)
        {
            AppraisedAction? appraisedAction = null;
            float num = float.MaxValue;
            float points = appraisedNeedBehavior.Points;
            NeedBehaviorGroup needBehaviorGroup = appraisedNeedBehavior.NeedBehaviorGroup;
            List<NeedBehavior> needBehaviors = needBehaviorGroup.NeedBehaviors;
            for (int i = 0; i < needBehaviors.Count; i++)
            {
                NeedBehavior needBehavior = needBehaviors[i];
                Vector3? vector = needBehavior.ActionPosition(needManager);
                if (vector.HasValue)
                {
                    Vector3 valueOrDefault = vector.GetValueOrDefault();
                    float num2 = component.DurationWithReturnInHours(valueOrDefault, essentialActionPosition);
                    if (((hoursLeftForNonEssentialActions > num2) | onlyNeedsInCriticalState) && num2 < num)
                    {
                        appraisedAction = new AppraisedAction(needBehavior, needBehaviorGroup.Needs, points);
                        num = num2;
                    }
                }
            }
            if (appraisedAction.HasValue)
            {
                __result = appraisedAction.Value;
                return true;
            }
        }
        __result = null;

        return false;
    }
#endif

#if false
    [HarmonyPatch(typeof(Appraiser), nameof(Appraiser.AppraiseEffects), [typeof(IEnumerable<InstantEffect>)]), HarmonyPrefix]
    public static bool AppraiseEffectsPrefix(Appraiser __instance, ref float __result, IEnumerable<InstantEffect> instantEffects)
    {
        float num = 0f;
        foreach (InstantEffect instantEffect in instantEffects)
        {
            if (__instance._needManager.TryAppraise(instantEffect.NeedId, Effect.From(instantEffect), out var points))
            {
                num += points;
                continue;
            }
            __result = 0f;
            return false;
        }
        __result = num;

        return false;
    }
#endif

#if false
    [HarmonyPatch(typeof(Appraiser), nameof(Appraiser.AppraiseEffect)), HarmonyPrefix]
    public static bool AppraiseEffect(Appraiser __instance, ref float __result, in EssentialAction essentialAction)
    {
        string needId = essentialAction.Effect.NeedId;
        InstantEffect instantEffect = InstantEffect.DiscretizeContinuousEffect(needId);
        if (!__instance._needManager.TryAppraise(needId, Effect.From(instantEffect), out var points))
        {
            __result = 0f;
            return false;
        }
        __result = points;
        return false;
    }
#endif

    [HarmonyPatch(typeof(Appraiser), nameof(Appraiser.AppraiseEffects), [typeof(ImmutableArray<InstantEffect>), typeof(NeedFilter)]), HarmonyPrefix]
    public static bool AppraiseEffects(Appraiser __instance, ref float __result, ImmutableArray<InstantEffect> effects, NeedFilter needFilter)
    {
        float num = 0f;
        bool flag = false;
        for (int i = 0; i < effects.Length; i++)
        {
            InstantEffect instantEffect = effects[i];
            string needId = instantEffect.NeedId;
            if (__instance._needManager.NeedSpecs.Any(spec => spec.Id.Equals(needId, StringComparison.Ordinal)) == false)
            {
                continue;
            }

            if (__instance._needManager.TryAppraise(needId, Effect.From(instantEffect), out var points))
            {
                if (needFilter.Filter(needId) && points > 0f)
                {
                    flag = true;
                }
                num += points;
                continue;
            }
            __result = 0f;
            return false;
        }
        if (!flag)
        {
            __result = 0f;
            return false;
        }
        __result = num;
        return false;
    }
}
