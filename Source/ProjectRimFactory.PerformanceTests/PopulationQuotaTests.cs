using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class PopulationQuotaTests
{
    [Theory]
    [InlineData(false, 1)]
    [InlineData(true, 8)]
    public void ProtectionCountsTowardsPopulationButExcludesTheAnimalFromSelection(bool adult, int expected)
    {
        int[] ages = [1, 4, 8, 10];
        var candidates = PopulationQuota.Select(ages, 3, adult, age => age != 10, age => age);
        Assert.Equal(expected, Assert.Single(candidates));
        Assert.Empty(PopulationQuota.Select(ages, 4, adult, _ => true, age => age));
    }

    [Fact]
    public void EqualAgesMaintainTheOrderWithinTheirGroup()
    {
        var candidates = PopulationQuota.Select(new[] { "one", "two", "three" }, 1, true, _ => true, _ => 3);
        Assert.Equal(new[] { "one", "two" }, candidates);
    }
}
