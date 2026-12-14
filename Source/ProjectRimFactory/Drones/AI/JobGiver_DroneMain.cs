using ProjectRimFactory.Common;
using RimWorld;
using Verse;
using Verse.AI;

namespace ProjectRimFactory.Drones.AI
{
    public class JobGiver_DroneMain : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            var drone = (Pawn_Drone)pawn;
            if (drone.BaseStation is not Building_WorkGiverDroneStation baseStation) return null;
            if (!baseStation.Spawned || baseStation.Map != pawn.Map)
            {
                return new Job(PRFDefOf.PRFDrone_SelfTerminate);
            }

            var job = baseStation.FindDroneJob(drone, false, out var progress);
            if (job != null) return job;
            if (progress == SearchProgress.Pending)
            {
                var wait = JobMaker.MakeJob(JobDefOf.Wait);
                wait.expiryInterval = 8;
                return wait;
            }
            return new Job(PRFDefOf.PRFDrone_ReturnToStation, baseStation);
        }
    }
}
