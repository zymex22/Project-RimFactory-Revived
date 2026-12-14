using HarmonyLib;
using ProjectRimFactory.Drones;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Common.HarmonyPatches;

/// <summary>Select each crop independently, including the extra cells in a grouped harvest.</summary>
[HarmonyPatch(typeof(WorkGiver_GrowerHarvest), nameof(WorkGiver_GrowerHarvest.HasJobOnCell))]
internal static class Patch_WorkGiver_GrowerHarvest_HasJobOnCell
{
    private static bool Prefix(Pawn pawn, IntVec3 c, ref bool __result, ref ThingDef ___wantedPlantDef,
        out (bool Restore, ThingDef Previous) __state)
    {
        __state = default;
        var attempt = DroneGrowerAttempt.For(pawn);
        if (attempt == null) return true;
        if (!attempt.CanUseTarget(c))
        {
            __result = false;
            return false;
        }
        __state = (true, ___wantedPlantDef);
        ___wantedPlantDef = WorkGiver_Grower.CalculateWantedPlantDef(c, pawn.Map);
        return true;
    }

    private static void Finalizer(ref ThingDef ___wantedPlantDef, (bool Restore, ThingDef Previous) __state)
    {
        if (__state.Restore) ___wantedPlantDef = __state.Previous;
    }
}
