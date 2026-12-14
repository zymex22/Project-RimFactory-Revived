using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using static ProjectRimFactory.AutoMachineTool.Ops;

namespace ProjectRimFactory.AutoMachineTool
{
    public class Building_Slaughterhouse : Building_BaseRange<Pawn>, ISlaughterhouse
    {

        public Dictionary<ThingDef, SlaughterSettings> Settings => slaughterSettings;

        private Dictionary<ThingDef, SlaughterSettings> slaughterSettings = new();

        public override bool ProductLimitationDisable => true;

        public override IntVec3 OutputCell()
        {
            return CompOutputAdjustable.CurrentCell;
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);

            if (!PowerWorkSetting.Props.allowManualRangeTypeChange)
            {
                PowerWorkSetting.RangeTypeRot = Rotation;
            }

        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (var g in base.GetGizmos())
            {
                yield return g;
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref slaughterSettings, "slaughterSettings", LookMode.Def, LookMode.Deep);
        }

        protected override void Reset()
        {
            if (Working != null && Working.jobs != null && Working.jobs.curJob != null && Working.jobs.curJob.def == JobDefOf.Wait_MaintainPosture)
            {
                Working.jobs.EndCurrentJob(JobCondition.InterruptForced, true);
            }
            base.Reset();
        }
        
        private HashSet<Pawn> ShouldSlaughterPawns()
        {
            var groups = new Dictionary<(ThingDef Def, Gender Gender, bool Adult), List<Pawn>>();
            foreach (var pawn in Map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            {
                if (!slaughterSettings.TryGetValue(pawn.def, out var settings) || !settings.doSlaughter) continue;
                var key = (pawn.def, pawn.gender, pawn.IsAdult());
                if (!groups.TryGetValue(key, out var animals)) groups.Add(key, animals = new());
                animals.Add(pawn);
            }

            var result = new HashSet<Pawn>();
            foreach (var (group, animals) in groups)
            {
                var settings = slaughterSettings[group.Def];
                result.UnionWith(PopulationQuota.Select(animals, settings.KeepCount(group.Gender, group.Adult),
                    group.Adult, pawn =>
                        (settings.hasBonds || pawn.relations.GetFirstDirectRelationPawn(PawnRelationDefOf.Bond) == null)
                        && (settings.pregnancy || pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.Pregnant, true) == null)
                        && (settings.trained || !pawn.training.HasLearned(TrainableDefOf.Obedience)),
                    pawn => pawn.ageTracker.AgeChronologicalTicks));
            }
            return result;
        }

        protected override bool WorkInterruption(Pawn working)
        {
            return working.Dead || !working.Spawned;
        }

        protected override bool TryStartWorking(out Pawn target, out float workAmount)
        {
            workAmount = 400f;
            target = null;
            var tmp = GetTargetCells()
                .SelectMany(c => c.GetThingList(Map))
                .Where(t => t.def.category == ThingCategory.Pawn)
                .SelectMany(t => Option(t as Pawn))
                .Where(p => slaughterSettings.ContainsKey(p.def)).ToList();
            if (tmp.Count == 0)
            {
                return false;
            }
            var targets = ShouldSlaughterPawns();
            
            target = tmp.Where(p => targets.Contains(p))
                .FirstOption()
                .GetOrDefault(null);
            if (target != null)
            {
                PawnUtility.ForceWait(target, 15000, null, true);
            }
            return target != null;
        }

        protected override bool FinishWorking(Pawn working, out List<Thing> outputProducts)
        {
            if (working.jobs.curJob.def == JobDefOf.Wait_MaintainPosture)
            {
                working.jobs.EndCurrentJob(JobCondition.InterruptForced, true);
            }
            var num = Mathf.Max(GenMath.RoundRandom(working.BodySize * 8f), 1);
            for (var i = 0; i < num; i++)
            {
                working.health.DropBloodFilth();
            }
            Map.designationManager.AddDesignation(new Designation(working, DesignationDefOf.Slaughter));
            working.Kill(new DamageInfo(DamageDefOf.ExecutionCut, 0));
            outputProducts = new List<Thing>().Append(working.Corpse);
            working.Corpse.DeSpawn();
            working.Corpse.SetForbidden(false);
            return true;
        }

    }

}
