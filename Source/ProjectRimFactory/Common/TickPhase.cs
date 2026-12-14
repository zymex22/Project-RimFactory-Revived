namespace ProjectRimFactory.Common;

internal static class TickPhase
{
    internal static bool IsDue(int tick, int thingId, int interval) => interval > 0 && ((long)tick + thingId) % interval == 0;
}
