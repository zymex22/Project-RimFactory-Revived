using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>Restart deferred farm searches when a player edits an allowed area.</summary>
[HarmonyPatch]
internal static class Patch_Area_Set
{
    private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Area), "Set");
        yield return AccessTools.Method(typeof(Area), nameof(Area.Clear));
        yield return AccessTools.Method(typeof(Area), nameof(Area.Invert));
    }

    private static void Postfix(Area __instance) => DroneGrowerSearch.NotifyChanged(__instance);
}
