using RimWorld;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Drones
{
    public abstract class Building_WorkGiverDroneStation : Building_DroneStation
    {
        public Dictionary<WorkTypeDef, bool> WorkSettingsDict => WorkSettings;

        private DroneGrowerSearch launchSearch;
        internal bool GrowingEnabled => WorkSettings.TryGetValue(WorkTypeDefOf.Growing, out bool enabled) && enabled;
        internal bool IsSleeping => CachedSleepTimeList.Contains(GenLocalDate.HourOfDay(this));
        internal IReadOnlyList<IntVec3> GrowingCoverage => CashedGetCoverageCells;

        internal override SearchProgress BeforeDroneLaunch()
        {
            if (IsSleeping) return SearchProgress.Exhausted;
            if (!GrowingEnabled)
            {
                launchSearch?.Cancel();
                return SearchProgress.Found;
            }

            launchSearch ??= new DroneGrowerSearch(this);
            if (WorkSettings.All(setting => !setting.Value || setting.Key == WorkTypeDefOf.Growing)
                && WorkTypeDefOf.Growing.workGiversByPriority.All(definition => DroneGrowerAttempt.IsSupported(definition.Worker)))
            {
                return launchSearch.PrepareLaunch();
            }

            if (launchSearch.BlockedOnSowing is bool sowing && launchSearch.Request(sowing) == SearchProgress.Pending)
            {
                return SearchProgress.Pending;
            }
            return SearchProgress.Found;
        }

        public override Job TryGiveJob(Pawn pawn) => FindDroneJob(pawn, false, out _);

        internal override Job FindDroneJob(Pawn pawn, bool launching, out SearchProgress progress)
        {
            progress = SearchProgress.Exhausted;
            if (!CanSearchForJobs || IsSleeping) return null;
            if (pawn.workSettings == null || pawn is Pawn_Drone { WorkSettingsInitialized: false })
            {
                pawn.workSettings = new Pawn_WorkSettings(pawn);
                pawn.workSettings.EnableAndInitialize();
                pawn.workSettings.DisableAll();
                if (pawn is Pawn_Drone initializedDrone) initializedDrone.WorkSettingsInitialized = true;
            }

            bool allowsEmergency = false;
            foreach (var (def, enabled) in WorkSettings)
            {
                int priority = enabled ? 3 : 0;
                if (pawn.workSettings.GetPriority(def) != priority) pawn.workSettings.SetPriority(def, priority);
                if (enabled && StaticEmergencyWorkTypes.EmergencyWorkTypes.Contains(def)) allowsEmergency = true;
            }

            var giver = new JobGiver_Work { emergency = true };
            var job = allowsEmergency ? giver.TryIssueJobPackage(pawn, default).Job : null;
            if (job != null)
            {
                progress = SearchProgress.Found;
                return job;
            }

            giver.emergency = false;
            if (!GrowingEnabled || pawn is not Pawn_Drone drone || drone.BaseStation != this)
            {
                job = giver.TryIssueJobPackage(pawn, default).Job;
                progress = job == null ? SearchProgress.Exhausted : SearchProgress.Found;
                return job;
            }

            var search = launching ? launchSearch ??= new DroneGrowerSearch(this)
                : drone.GrowerSearch ??= new DroneGrowerSearch(this);
            using var attempt = new DroneGrowerAttempt(pawn, search);
            job = giver.TryIssueJobPackage(pawn, default).Job;
            search.BlockedOnSowing = job == null ? attempt.PausedAt : null;
            progress = job != null ? SearchProgress.Found
                : attempt.PausedAt.HasValue ? SearchProgress.Pending : SearchProgress.Exhausted;
            return job;
        }

        public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
        {
            launchSearch?.Cancel();
            launchSearch = null;
            base.DeSpawn(mode);
        }
    }
}
