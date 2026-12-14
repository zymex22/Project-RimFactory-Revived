using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>Restart deferred farm searches after switching crops.</summary>
[HarmonyPatch]
internal static class Patch_Zone_Growing_SetPlantDefToGrow
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Zone_Growing), nameof(Zone_Growing.SetPlantDefToGrow));
        yield return AccessTools.Method(typeof(Building_PlantGrower), nameof(Building_PlantGrower.SetPlantDefToGrow));
    }

    private static void Postfix(IPlantToGrowSettable __instance) =>
        DroneGrowerSearch.NotifyChanged(__instance is Zone_Growing zone ? zone.Map : ((Building_PlantGrower)__instance).Map);
}
