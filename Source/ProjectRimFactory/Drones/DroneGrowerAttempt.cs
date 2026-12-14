using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;
using ProjectRimFactory.Common;

namespace ProjectRimFactory.Drones;

// Scope vanilla's grower calls to a single offered cell. Vanilla still selects the
// work giver, applies its pawn requirements and builds the job in this call.
internal sealed class DroneGrowerAttempt : IDisposable
{
    [ThreadStatic]
    internal static DroneGrowerAttempt Current;

    private readonly DroneGrowerAttempt previous;
    private readonly DroneGrowerSearch search;
    internal readonly Pawn Pawn;
    private readonly Dictionary<Zone_Growing, bool> burningZones = new();
    internal bool? PausedAt { get; private set; }

    internal DroneGrowerAttempt(Pawn pawn, DroneGrowerSearch search)
    {
        Pawn = pawn;
        this.search = search;
        previous = Current;
        Current = this;
    }

    internal static bool IsSupported(WorkGiver giver)
    {
        Type type = giver.GetType();
        return type == typeof(WorkGiver_GrowerHarvest) || type == typeof(WorkGiver_GrowerSow);
    }

    internal static DroneGrowerAttempt For(Pawn pawn) => Current?.Pawn == pawn ? Current : null;

    internal IEnumerable<IntVec3> Candidates(WorkGiver_Grower giver)
    {
        bool sowing = giver is WorkGiver_GrowerSow;
        if (search.Request(sowing) == SearchProgress.Exhausted) yield break;
        PausedAt = sowing;
        if (search.TryTake(sowing, out var cell) && IsEligible(giver, cell, sowing))
        {
            yield return cell;
        }
    }

    private bool IsEligible(WorkGiver_Grower giver, IntVec3 cell, bool sowing)
    {
        Map map = Pawn.Map;
        if (!CanUseTarget(cell)) return false;
        var danger = Pawn.NormalMaxDanger();
        var grower = cell.GetPlantToGrowSettable(map) as Building_PlantGrower;
        if (grower != null && grower.Faction == Faction.OfPlayer && (!sowing || grower.CanAcceptSowNow())
            && !grower.IsForbidden(Pawn) && !grower.IsBurning()
            && Pawn.CanReach(grower, PathEndMode.OnCell, danger))
        {
            return Pawn.CanReach(cell, giver.PathEndMode, danger);
        }
        return cell.GetZone(map) is Zone_Growing zone && (!sowing || zone.allowSow)
            && !IsBurning(zone)
            && Pawn.CanReach(zone.Cells[0], PathEndMode.OnCell, danger)
            && Pawn.CanReach(cell, giver.PathEndMode, danger);
    }

    internal bool CanUseTarget(IntVec3 cell)
    {
        Map map = Pawn.Map;
        var area = ((Pawn_Drone)Pawn).BaseStation.DroneAllowedArea;
        return cell.InBounds(map) && (area == null || area[cell]) && !cell.IsForbidden(Pawn)
            && !cell.ContainsStaticFire(map) && (cell.GetPlantToGrowSettable(map) is not Zone_Growing zone || !IsBurning(zone));
    }

    private bool IsBurning(Zone_Growing zone)
    {
        if (burningZones.TryGetValue(zone, out bool burning)) return burning;
        burning = HasListedFire(zone);
        burningZones.Add(zone, burning);
        return burning;
    }

    private static bool HasListedFire(Zone_Growing zone)
    {
        Map map = zone.Map;
        // A static fire anywhere in the zone blocks the vanilla grower. Visiting
        // the map's listed fires avoids rescanning the zone's entire cell grid.
        foreach (var thing in map.listerThings.ThingsInGroup(ThingRequestGroup.Fire))
        {
            if (thing is Fire { parent: null } && thing.Position.GetZone(map) == zone) return true;
        }
        return false;
    }

    public void Dispose() => Current = previous;
}
