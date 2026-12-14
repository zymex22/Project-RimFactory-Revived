using System.Collections.Generic;
using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>Give vanilla's two standard grower scanners a bounded source during PRF drone searches.</summary>
[HarmonyPatch(typeof(WorkGiver_Grower), nameof(WorkGiver_Grower.PotentialWorkCellsGlobal))]
internal static class Patch_WorkGiver_Grower_PotentialWorkCellsGlobal
{
    private static bool Prefix(WorkGiver_Grower __instance, Pawn pawn, ref IEnumerable<IntVec3> __result)
    {
        var attempt = DroneGrowerAttempt.For(pawn);
        if (attempt == null || !DroneGrowerAttempt.IsSupported(__instance)) return true;
        __result = attempt.Candidates(__instance);
        return false;
    }
}
