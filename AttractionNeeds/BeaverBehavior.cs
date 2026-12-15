using Bobingabout.BeaverFactionSplitNeeds;
using Timberborn.BeaverBehavior;
using Timberborn.BehaviorSystem;
using Timberborn.GameDistricts;
using Timberborn.NeedBehaviorSystem;
using Timberborn.TimeSystem;
using UnityEngine;

namespace AttractionNeeds;

#if false
[HarmonyPatch]
public static class BeaverBehavior
{
    [HarmonyPatch(typeof(BeaverNeedBehaviorPicker), nameof(BeaverNeedBehaviorPicker.GetBestNeedBehavior), [typeof(NeedFilter)]), HarmonyPrefix]
    public static bool GetBestNeedBehaviorPrefix(BeaverNeedBehaviorPicker __instance, ref Behavior __result, NeedFilter needFilter)
    {
        if (__instance._citizen.Name.Contains("Testable", System.StringComparison.OrdinalIgnoreCase))
        {
            float num = __instance._dayNightCycle.HoursToNextStartOf(TimeOfDay.Daytime);
            EssentialAction essentialAction = __instance._essentialBehavior.GetEssentialAction();
            float num2 = __instance._actionDurationCalculator.FullyEffectiveDurationInHours(in essentialAction);
            float hoursLeftForNonEssentialActions = num - num2;
            AppraisedAction bestNonEssentialAction = __instance.GetBestNonEssentialAction(essentialAction.Position, hoursLeftForNonEssentialActions, needFilter);
            __instance._needsBeingCriticallySatisfied.Clear();
            if (__instance.ShouldPickEssentialAction(essentialAction, num2, bestNonEssentialAction, num))
            {
                __instance.AddCriticallySatisfiedNeed(essentialAction.Effect.NeedId);
                __result = __instance._essentialBehavior;
                return true;
            }
            Behavior needBehavior = bestNonEssentialAction.NeedBehavior;
            if (needBehavior != null)
            {
                __instance.AddCriticallySatisfiedNeeds(bestNonEssentialAction.AffectedNeeds);
                __result = needBehavior;
                return true;
            }
            __result = null;

            return true;
        }

        return true;
    }

    [HarmonyPatch(typeof(BeaverNeedBehaviorPicker), nameof(BeaverNeedBehaviorPicker.GetBestNonEssentialAction)), HarmonyPrefix]
    public static bool GetBestNonEssentialActionPrefix(BeaverNeedBehaviorPicker __instance, ref AppraisedAction __result, Vector3 essentialActionPosition, float hoursLeftForNonEssentialActions, NeedFilter needFilter)
    {
        if (__instance._citizen.Name.Contains("Testable", System.StringComparison.OrdinalIgnoreCase))
        {
            // Theory: supply the NeedManager from the citizen's SplitNeeds component...
            if (__instance._citizen.TryGetComponent<BeaverFactionSplitNeeds>(out var splitNeeds))
            {
                var needs = splitNeeds._needManager.NeedSpecs;
            }

            if (__instance._citizen.HasAssignedDistrict)
            {
                AppraisedAction? appraisedAction = __instance._citizen.AssignedDistrict.GetComponent<DistrictNeedBehaviorService>().PickBestAction(__instance._needManager, essentialActionPosition, hoursLeftForNonEssentialActions, needFilter);
                if (appraisedAction.HasValue)
                {
                    __result = appraisedAction.GetValueOrDefault();
                    return true;
                }
            }
            __result = default;
        }

        return true;
    }
}
#endif
