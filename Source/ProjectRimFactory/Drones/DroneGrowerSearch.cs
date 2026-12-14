using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ProjectRimFactory.Common;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Drones;

internal sealed class DroneGrowerSearch
{
    private const int EmptyRetryTicks = 120;
    private static readonly ConditionalWeakTable<Map, Revision> maps = new();
    private static readonly ConditionalWeakTable<Area, Revision> areas = new();
    private sealed class Revision { internal int Value; }

    private readonly Building_WorkGiverDroneStation station;
    private readonly TickWorkQueue queue;
    private readonly SearchCursor<IntVec3> harvest = new(EmptyRetryTicks);
    private readonly SearchCursor<IntVec3> sow = new(EmptyRetryTicks);
    private readonly Func<int, bool> advanceHarvest;
    private readonly Func<int, bool> advanceSow;
    private (int Coverage, int Farm, int Allowed, int AreaId) revision;
    private bool hasRevision;
    private int prepaidTick = -1;
    private bool prepaidSowing;

    internal bool? BlockedOnSowing { get; set; }

    internal DroneGrowerSearch(Building_WorkGiverDroneStation station)
    {
        this.station = station;
        queue = Current.Game.GetComponent<PRFGameComponent>().DeferredSearch;
        advanceHarvest = limit => Advance(false, limit);
        advanceSow = limit => Advance(true, limit);
    }

    internal static void NotifyChanged(Map map)
    {
        if (map != null) maps.GetOrCreateValue(map).Value++;
    }

    internal static void NotifyChanged(Area area)
    {
        if (area is Area_Allowed) areas.GetOrCreateValue(area).Value++;
    }

    private SearchCursor<IntVec3> Cursor(bool sowing) => sowing ? sow : harvest;
    private Func<int, bool> Step(bool sowing) => sowing ? advanceSow : advanceHarvest;

    private void UpdateRevision()
    {
        var area = station.DroneAllowedArea;
        var current = (station.CoverageVersion, maps.GetOrCreateValue(station.Map).Value,
            area == null ? 0 : areas.GetOrCreateValue(area).Value, area?.ID ?? -1);
        if (hasRevision && revision == current) return;
        Cancel();
        revision = current;
        hasRevision = true;
    }

    internal void Cancel()
    {
        queue.Cancel(advanceHarvest);
        queue.Cancel(advanceSow);
        queue.CancelValidation(harvest);
        queue.CancelValidation(sow);
        harvest.Reset();
        sow.Reset();
        hasRevision = false;
        prepaidTick = -1;
    }

    internal SearchProgress Request(bool sowing)
    {
        UpdateRevision();
        var status = Cursor(sowing).Status(Find.TickManager.TicksGame);
        if (status == SearchProgress.Pending) queue.Enqueue(Step(sowing));
        return status;
    }

    internal SearchProgress PrepareLaunch() => DroneGrowerOrder.Prepare(Request, PrepayValidation);

    private bool PrepayValidation(bool sowing)
    {
        int tick = Find.TickManager.TicksGame;
        if (!queue.TryValidate(Cursor(sowing), tick)) return false;
        prepaidTick = tick;
        prepaidSowing = sowing;
        return true;
    }

    internal bool TryTake(bool sowing, out IntVec3 cell)
    {
        cell = IntVec3.Invalid;
        var cursor = Cursor(sowing);
        int tick = Find.TickManager.TicksGame;
        if (cursor.Status(tick) != SearchProgress.Found) return false;
        if (prepaidTick != tick || prepaidSowing != sowing)
        {
            if (!queue.TryValidate(cursor, tick)) return false;
        }
        prepaidTick = -1;
        cell = cursor.Take();
        return true;
    }

    private bool Advance(bool sowing, int limit)
    {
        if (!station.CanSearchForJobs || !station.GrowingEnabled || station.IsSleeping)
        {
            Cancel();
            return false;
        }
        UpdateRevision();
        Map map = station.Map;
        var area = station.DroneAllowedArea;
        IReadOnlyList<IntVec3> local = area is DroneArea ? station.GrowingCoverage : null;
        int count = local == null ? map.cellIndices.NumGridCells : local.Count + 1;
        return Cursor(sowing).Advance(Find.TickManager.TicksGame, count, limit, index =>
        {
            IntVec3 cell = local == null ? map.cellIndices.IndexToCell(index)
                : index < local.Count ? local[index] : station.Position;
            if (local != null && index < local.Count && cell == station.Position) return default;
            if (area != null && !area[cell]) return default;
            return (MightHaveWork(map, cell, sowing), cell);
        });
    }

    private static bool MightHaveWork(Map map, IntVec3 cell, bool sowing)
    {
        var zone = cell.GetZone(map) as Zone_Growing;
        var grower = cell.GetPlantToGrowSettable(map) as Building_PlantGrower;
        if (zone == null && grower == null) return false;
        var plant = cell.GetPlant(map);
        if (!sowing)
        {
            return plant != null && plant.HarvestableNow && plant.LifeStage == PlantLifeStage.Mature
                && plant.def.plant.autoHarvestable;
        }
        if (zone is { allowSow: false } && grower == null) return false;
        if (grower != null && !grower.CanAcceptSowNow() && zone is not { allowSow: true }) return false;
        // The anchor initializes the same settable as vanilla's grower scanner.
        var anchor = grower?.Position ?? zone.Position;
        var wanted = WorkGiver_Grower.CalculateWantedPlantDef(anchor, map);
        return wanted != null && plant?.def != wanted
            && cell.GetVacuum(map) < 0.5f && PlantUtility.GrowthSeasonNow(cell, map, wanted);
    }
}
