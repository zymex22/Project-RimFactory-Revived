using System.Collections.Generic;
using ProjectRimFactory.Common;
using ProjectRimFactory.Drones;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class DroneGrowerOrderTests
{
    [Fact]
    public void PendingHarvestBlocksSowingAndDoesNotUseAnAdmission()
    {
        var visits = new List<bool>();
        var status = DroneGrowerOrder.Prepare(sow =>
        {
            visits.Add(sow);
            return SearchProgress.Pending;
        }, _ => throw new System.InvalidOperationException());
        Assert.Equal(SearchProgress.Pending, status);
        Assert.Equal(new[] { false }, visits);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SowingAfterExhaustedHarvestWaitsForAValidationSlot(bool available)
    {
        var visits = new List<bool>();
        var status = DroneGrowerOrder.Prepare(sow =>
        {
            visits.Add(sow);
            return sow ? SearchProgress.Found : SearchProgress.Exhausted;
        }, sow =>
        {
            Assert.True(sow);
            return available;
        });
        Assert.Equal(available ? SearchProgress.Found : SearchProgress.Pending, status);
        Assert.Equal(new[] { false, true }, visits);
    }
}
