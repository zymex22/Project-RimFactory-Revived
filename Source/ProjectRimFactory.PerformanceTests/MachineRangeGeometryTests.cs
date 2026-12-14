using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class MachineRangeGeometryTests
{
    [Fact]
    public void AThirdPartyRangeCanBeRecheckedWithTheSameKeyAndStillUpdateChangedCells()
    {
        var range = new GeometryCache<string, int>();
        Assert.True(range.Set("custom shape", [12, 13, 14]));
        Assert.False(range.Set("custom shape", [12, 13, 14]));
        Assert.True(range.Set("custom shape", [12, 14, 13]));
        Assert.Equal(new[] { 12, 14, 13 }, range.Cells);
    }
}
