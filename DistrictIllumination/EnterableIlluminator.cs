using System.Linq;
using Timberborn.EnterableSystem;
using Timberborn.GameDistricts;
using Timberborn.TubeSystem;
using Timberborn.WorkSystemUI;
using UnityEngine;

namespace DistrictIllumination;

[HarmonyPatch]
public static class EnterableIllumination
{
    private static void UpdateIlluminatorInternal(EnterableIlluminator __instance)
    {
        if (__instance._enterable == null || __instance._illuminatorToggle == null || __instance._illuminatorToggle._illuminator == null)
        {
            return;
        }

        foreach (var enterer in __instance._enterable._enterersInside)
        {
            var character = enterer._character;

            if (character.TryGetComponent<Citizen>(out var citizen) && citizen.AssignedDistrict != null)
            {
                if (citizen.AssignedDistrict.TryGetComponent<IlluminationControlComponent>(out var illuminationControl))
                {
                    if (illuminationControl.DistrictColour != Color.black)
                    {
                        __instance._illuminatorToggle._illuminator.SetColor(100, illuminationControl.DistrictColour);

                        return;
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(EnterableIlluminator), nameof(EnterableIlluminator.UpdateIlluminator), []), HarmonyPostfix]
    public static void UpdateIlluminatorPostfix(EnterableIlluminator __instance)
    {
        UpdateIlluminatorInternal(__instance);
    }
}