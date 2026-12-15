using System;
using System.Linq;
using System.Reflection;
using Timberborn.CharactersBatchControl;
using Timberborn.EntitySystem;
using Timberborn.MortalSystem;
using Timberborn.StatusSystem;
using UnityEngine;

namespace CharacterBatchControl;

// Timberborn.CharactersBatchControl
//
// Handles the population tab panel.
//
// The aim of this mod is to further sub-divide the categories, so
// that it's easier to find beavers with certain status.
//
// Basically, I want a group for dead beavers, and a group for
// beavers with a (negative?) status.

// In Timberborn.StatusSystem/Timberborn/StatusSystemUI, the status
// of characters is handled.
//
// It also looks like the `StatusBatchControlRowItem` provides the
// status icons used in the population tab panel.
//
// Since this needs to get population in the tab panel, it should
// hopefully also be usable for sub-dividing the groups.

// CharactersBatchControl.GetGroupingKey allows splitting by beaver
// that is contaminated.

// CharactersBatchControl.GetSortingKey determines what the overall
// order of the groups is.

[HarmonyPatch]
public static class GroupingKeyPatch
{
    public static MethodBase TargetMethod() => AccessTools.Method(typeof(CharacterBatchControlTab), "GetGroupingKey");

    public static void Postfix(EntityComponent entityComponent, ref string __result)
    {
        GetGroupingKeyPostfix(entityComponent, ref __result);
    }
        
    //[HarmonyPatch(typeof(CharacterBatchControlTab), nameof(CharacterBatchControlTab.GetGroupingKey)), HarmonyPostfix]
    public static void GetGroupingKeyPostfix(EntityComponent entityComponent, ref string __result)
    {
        if (entityComponent.TryGetComponent<StatusSubject>(out var statusSubject))
        {
            Console.WriteLine("have a status subject");

            if (statusSubject.ActiveStatuses.Count > 0)
            {
                __result = "Debuff";
            }
        }

        if (entityComponent.TryGetComponent<DeadStatus>(out var deadStatus))
        {
            Console.WriteLine("have a dead status");

            if (deadStatus._oldAgeDeathStatus.IsActive)
            {
                __result = "DiedOldAge";
            }

            if (deadStatus._tragicalDeathStatus.IsActive)
            {
                __result = "DiedTragically";
            }
        }
    }
}

[HarmonyPatch]
public static class SortingKeyPatch
{
    public static MethodBase TargetMethod() => AccessTools.Method(typeof(CharacterBatchControlTab), "GetSortingKey");

    public static bool Prefix(string locKey, ref string __result)
    {
        return GetSortingKeyPrefix(locKey, ref __result);
    }

    //[HarmonyPatch(typeof(CharacterBatchControlTab), nameof(CharacterBatchControlTab.GetGroupingKey)), HarmonyPostfix]
    public static bool GetSortingKeyPrefix(string locKey, ref string __result)
    {
        if (locKey == "DiedTragically")
        {
            __result = "1";
        }
        else if (locKey == "DiedOldAge")
        {
            __result = "2";
        }
        else if (locKey == "Debuff")
        {
            __result = "3";
        }
        else if (locKey == CharacterBatchControlTab.AdultLocKey)
        {
            __result = "4";
        }
        else if (locKey == CharacterBatchControlTab.ChildLocKey)
        {
            __result = "5";
        }
        else if (locKey == CharacterBatchControlTab.ContaminatedLocKey)
        {
            __result = "6";
        }
        else if (locKey == CharacterBatchControlTab.BotLocKey)
        {
            __result = "7";
        }
        else
        {
            return true;
        }

        return false;
    }
}