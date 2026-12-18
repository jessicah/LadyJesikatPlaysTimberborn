using ChooChoo.Conductors;

namespace ChooChooConductorHours;

[HarmonyPatch]
public static class TrainRideExecutorPatch
{
    [HarmonyPatch(typeof(TrainRideExecutor), nameof(TrainRideExecutor.AreWorkingHours)), HarmonyPrefix]
    public static bool AreWorkingHoursPrefix(TrainRideExecutor __instance, ref bool __result)
    {
        var conductorWorkingHours = __instance.GetComponent<ConductorWorkingHours>();

        __result = conductorWorkingHours == null || conductorWorkingHours.AreWorkingHours;

        return false;
    }
}
