using Verse;

namespace ProjectRimFactory.Common
{
    // ReSharper disable once UnusedType.Global
    public class CompCallTickRareFromTick : ThingComp
    {
        public override void CompTick()
        {
            base.CompTick();
            if (parent != null && TickPhase.IsDue(Find.TickManager.TicksGame, parent.thingIDNumber, 250))
            {
                parent.TickRare();
            }
        }
    }
}
