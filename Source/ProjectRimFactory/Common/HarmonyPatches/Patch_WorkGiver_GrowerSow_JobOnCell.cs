using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>Scope the vanilla shared crop field to one call and keep secondary sowing targets in the drone area.</summary>
[HarmonyPatch(typeof(WorkGiver_GrowerSow), nameof(WorkGiver_GrowerSow.JobOnCell))]
internal static class Patch_WorkGiver_GrowerSow_JobOnCell
{
    private static void Prefix(Pawn pawn, IntVec3 c, ref ThingDef ___wantedPlantDef,
        out (bool Restore, ThingDef Previous) __state)
    {
        __state = default;
        if (DroneGrowerAttempt.For(pawn) == null) return;
        __state = (true, ___wantedPlantDef);
        ___wantedPlantDef = WorkGiver_Grower.CalculateWantedPlantDef(c, pawn.Map);
    }

    private static void Postfix(Pawn pawn, ref Job __result)
    {
        var attempt = DroneGrowerAttempt.For(pawn);
        if (attempt == null || __result == null || attempt.CanUseTarget(__result.targetA.Cell)) return;
        JobMaker.ReturnToPool(__result);
        __result = null;
    }

    private static void Finalizer(ref ThingDef ___wantedPlantDef, (bool Restore, ThingDef Previous) __state)
    {
        if (__state.Restore) ___wantedPlantDef = __state.Previous;
    }
}
