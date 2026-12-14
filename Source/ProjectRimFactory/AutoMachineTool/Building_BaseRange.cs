using ProjectRimFactory.Common;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;
using static ProjectRimFactory.AutoMachineTool.Ops;

namespace ProjectRimFactory.AutoMachineTool
{
    public interface IRange
    {
        int GetRange();
        IntVec3 Position { get; }
        IntVec2 Size { get; }
        Rot4 Rotation { get; }
        IEnumerable<IntVec3> GetAllTargetCells();
    }

    public abstract class Building_BaseRange<T> : Building_BaseLimitation<T>, IRange, IPowerSupplyMachineHolder where T : Thing
    {
        // public override int MinPowerForRange => this.RangeExtension.minPower;
        // public override int MaxPowerForRange => this.RangeExtension.maxPower;

        public override bool Glowable => false;

        private bool glow = false;
        public override bool Glow
        {
            get => glow;
            set
            {
                if (glow == value) return;
                glow = value;
                ChangeGlow();
            }
        }

        public IntVec2 Size => def.Size;

        private float supplyPowerForRange;

        [Unsaved]
        protected int targetEnumrationCount = 100;

        [Unsaved]
        private bool nextTargetCells = false;

        private readonly record struct RangeKey(IntVec3 Position, Rot4 Rotation, ThingDef Def,
            float Distance, IRangeCells Shape, int GroupSize);

        private readonly GeometryCache<RangeKey, IntVec3> targetCells = new();
        private List<List<IntVec3>> splittedTargetCells;
        private int splittedTargetCellsIndex;

        public IEnumerable<IntVec3> GetAllTargetCells()
        {
            CacheTargetCells();
            return targetCells.Cells;
        }

        private void CacheTargetCells()
        {
            var setting = PowerWorkSetting;
            var shape = setting.RangeSetting ? setting.RangeShape : null;
            var key = new RangeKey(Position, setting.RangeTypeRot, def, setting.GetRange(), shape, targetEnumrationCount);
            bool builtInShape = shape == null || shape.GetType() == typeof(RectRange)
                || shape.GetType() == typeof(CircleRange) || shape.GetType() == typeof(FacingRectRange);
            bool keyChanged = !targetCells.Matches(key);
            if (setting.GetType() == typeof(CompPowerWorkSetting) && builtInShape && !keyChanged) return;

            bool cellsChanged = targetCells.Set(key, setting.GetRangeCells()?.Distinct() ?? []);
            if (!cellsChanged && !keyChanged) return;
            splittedTargetCells = targetEnumrationCount > 0 && targetCells.Cells.Count > targetEnumrationCount
                ? targetCells.Cells.Grouped(targetEnumrationCount) : null;
            splittedTargetCellsIndex = 0;
        }

        private void NextSplittedTargetCells()
        {
            if (splittedTargetCells == null) return;
            splittedTargetCellsIndex = (splittedTargetCellsIndex + 1) % splittedTargetCells.Count;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look<float>(ref supplyPowerForRange, "supplyPowerForRange", 0);
            Scribe_Values.Look<bool>(ref glow, "glow", false);
        }

        private void ChangeGlow()
        {
            Option(this.TryGetComp<CompGlower>()).ForEach(glower =>
            {
                var tmp = this.TryGetComp<CompFlickable>().SwitchIsOn;
                glower.Props.glowRadius = Glow ? (GetRange() + 2f) * 2f : 0;
                glower.Props.overlightRadius = Glow ? (GetRange() + 2.1f) : 0;
                this.TryGetComp<CompFlickable>().SwitchIsOn = !tmp;
                glower.UpdateLit(Map);
                this.TryGetComp<CompFlickable>().SwitchIsOn = tmp;
                glower.UpdateLit(Map);
            });
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            Option(this.TryGetComp<CompGlower>()).ForEach(g =>
            {
                var newProp = new CompProperties_Glower
                {
                    compClass = g.Props.compClass,
                    glowColor = g.Props.glowColor,
                    glowRadius = g.Props.glowRadius,
                    overlightRadius = g.Props.overlightRadius
                };
                g.props = newProp;
            });
            targetCells.Clear();
            ChangeGlow();
        }

        public int GetRange()
        {
            Log.ErrorOnce("ERROR Sniper needs to fix C# Building_BaseRange GetRange()", 684546864);
            return 0;
        }

        protected virtual IEnumerable<IntVec3> GetTargetCells()
        {
            CacheTargetCells();
            if (splittedTargetCells == null) return targetCells.Cells;
            nextTargetCells = true;
            return splittedTargetCells[splittedTargetCellsIndex];
        }

#if DEBUG
        public override void Draw()
        {
            base.Draw();

            if (Find.Selector.FirstSelectedObject == this && this.SplitTargetCells)
            {
                CacheTargetCells();
                GenDraw.DrawFieldEdges(splittedTargetCells?[splittedTargetCellsIndex] ?? targetCells.Cells, Color.red);
            }
        }
#endif

        protected override void Ready()
        {
            base.Ready();
            if (State == WorkingState.Ready && nextTargetCells)
            {
                NextSplittedTargetCells();
                nextTargetCells = false;
            }
        }

    }
}
