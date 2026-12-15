using System;
using Timberborn.Effects;
using Timberborn.NeedSpecs;
using Timberborn.NeedSystem;
using UnityEngine;

namespace AttractionNeeds;

#if false
[HarmonyPatch]
public static class NeedSystem
{
    [HarmonyPatch(typeof(Need), nameof(Need.TryAppraise)), HarmonyPrefix]
    public static bool TryAppraisePrefix(Need __instance, ref bool __result, Effect effect, out float points)
    {
        if (__instance.TryRawAppraise(in effect, out var points2))
        {
            points = __instance.ApplyAttractiveness(Math.Min(points2, __instance.PointsToMax));
            __result = true;
            return false;
        }
        points = 0f;
        __result = false;
        return false;
    }

    [HarmonyPatch(typeof(Need), nameof(Need.TryRawAppraise)), HarmonyPrefix]
    public static bool TryRawAppraisePrefix(Need __instance, ref bool __result, in Effect effect, out float points)
    {
        if (!__instance.Enabled)
        {
            points = 0f;
            __result = true;
            return false;
        }
        float num = effect.Points * __instance.NeedSpec.Effectiveness;
        int num2 = __instance.NonWastingEffectCount(num, effect.Count);
        if (num2 > 0)
        {
            points = num * (float)num2;
            __result = true;
            return false;
        }
        points = 0f;
        __result = false;
        return false;
    }

    [HarmonyPatch(typeof(Need), nameof(Need.NonWastingEffectCount)), HarmonyPrefix]
    public static bool NonWastingEffectCountPrefix(Need __instance, ref int __result, float effectPoints, int effectCount)
    {
        if (__instance.NeedSpec.Wastable)
        {
            __result = effectCount;
            return false;
        }
        int val = Mathf.FloorToInt((effectPoints > 0f) ? (__instance.PointsToMax / effectPoints) : ((0f - __instance.PointToMin) / effectPoints));
        __result = Math.Min(effectCount, val);
        return false;
    }

    [HarmonyPatch(typeof(Need), nameof(Need.ApplyAttractiveness)), HarmonyPrefix]
    public static bool ApplyAttractivenessPrefix(Need __instance, ref float __result, float points)
    {
        float num = 1f + __instance.PointsToMax * 0.1f;
        __result = points * __instance.NeedSpec.ImportanceMultiplier * num;
        return false;
    }
}
#endif
