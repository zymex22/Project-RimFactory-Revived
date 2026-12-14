using System.Linq;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class TickPhaseTests
{
    [Theory]
    [InlineData(12)]
    [InlineData(35)]
    [InlineData(50)]
    [InlineData(250)]
    public void EachMachineRunsOncePerIntervalAndConsecutiveIdsHaveDifferentPhases(int interval)
    {
        var machines = Enumerable.Range(1000, interval).ToArray();
        foreach (int tick in Enumerable.Range(2000, interval)) Assert.Single(machines, id => TickPhase.IsDue(tick, id, interval));
        foreach (int id in machines) Assert.Single(Enumerable.Range(2000, interval), tick => TickPhase.IsDue(tick, id, interval));
    }

    [Fact]
    public void HopperGeometryRefreshMaintainsItsOriginalCoincidenceWithThePullTick()
    {
        int[] refreshes = Enumerable.Range(0, 700)
            .Where(tick => TickPhase.IsDue(tick, 99, 35) && TickPhase.IsDue(tick, 99, 50)).ToArray();
        Assert.Equal(2, refreshes.Length);
        Assert.Equal(350, refreshes[1] - refreshes[0]);
    }
}
