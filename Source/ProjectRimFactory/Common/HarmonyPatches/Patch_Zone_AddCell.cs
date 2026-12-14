using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>Restart deferred farm searches when growing zone membership changes.</summary>
[HarmonyPatch]
internal static class Patch_Zone_AddCell
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Zone), nameof(Zone.AddCell));
        yield return AccessTools.Method(typeof(Zone), nameof(Zone.RemoveCell));
    }

    private static void Postfix(Zone __instance)
    {
        if (__instance is Zone_Growing) DroneGrowerSearch.NotifyChanged(__instance.Map);
    }
}
