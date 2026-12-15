using System.Linq;
using Timberborn.GameDistricts;
using Timberborn.TubeSystem;
using Timberborn.WorkSystemUI;
using UnityEngine;

namespace DistrictIllumination;

[HarmonyPatch]
public static class TubeIllumination
{
    private static void UpdateIlluminatorInternal(TubeIlluminator __instance)
    {
        if (__instance._tube == null || __instance._illuminatorColorizer == null)
        {
            return;
        }

        if (__instance._tube.HasAnyVisitor && !__instance._tube.HasBotVisitor)
        {
            var totalBeavers = __instance._tube._beaverVisitors.Count;
            var index = UnityEngine.Random.RandomRangeInt(0, totalBeavers);

            var citizen = __instance._tube._beaverVisitors.ElementAt(index).GetComponent<Citizen>();

            if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
            {
                __instance._illuminatorColorizer.SetColor(illuminationControl.DistrictColour);

                return;
            }
#if false
            foreach (var beaver in __instance._tube._beaverVisitors)
            {
                var citizen = beaver.GetComponent<Citizen>();

                if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
                {
                    __instance._illuminatorColorizer.SetColor(illuminationControl.DistrictColour);

                    return;
                }
                var districtName = citizen.AssignedDistrict.DistrictName;

                if (districtName.Equals("Whitechapel", System.StringComparison.OrdinalIgnoreCase))
                {
                    // Got a whitechapel beaver
                    __instance._illuminatorColorizer.SetColor(new Color(1, 1, 1));
                }
                else if (districtName.Equals("Emberdale", System.StringComparison.OrdinalIgnoreCase))
                {
                    __instance._illuminatorColorizer.SetColor(new Color(1, 0, 0));
                }
            }
#endif
        }
    }

    [HarmonyPatch(typeof(TubeIlluminator), nameof(TubeIlluminator.UpdateIlluminator), []), HarmonyPostfix]
    public static void UpdateIlluminatorPostfix(TubeIlluminator __instance)
    {
        UpdateIlluminatorInternal(__instance);
    }

    [HarmonyPatch(typeof(WorkplaceIlluminator), nameof(WorkplaceIlluminator.UpdateIllumination)), HarmonyPostfix]
    public static void UpdateIlluminationPostfix(WorkplaceIlluminator __instance, bool forceUpdate)
    {
        if (__instance._workplace == null || __instance._illuminatorToggle == null || __instance._illuminatorToggle._illuminator == null)
        {
            return;
        }

        foreach (var worker in __instance._workplace.AssignedWorkers)
        {
            try
            {
                var citizen = worker.GetComponent<Citizen>();

                if (citizen != null && citizen.AssignedDistrict != null)
                {
                    if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
                    {
                        if (illuminationControl.DistrictColour != Color.black)
                        {
                            __instance._illuminatorToggle._illuminator.SetColor(100, illuminationControl.DistrictColour);

                            // Found a non-default colour, don't check any others
                            return;
                        }
                    }
                }
            }
            catch
            {

            }
        }
    }
}