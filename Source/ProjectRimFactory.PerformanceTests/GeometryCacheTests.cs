using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class GeometryCacheTests
{
    [Fact]
    public void SameKeyReusesTheGeometryAndClearInvalidatesIt()
    {
        var cache = new GeometryCache<int, int>();
        Assert.False(cache.Matches(1));
        Assert.True(cache.Set(1, [5, 9]));
        Assert.True(cache.Matches(1));
        Assert.Equal(new[] { 5, 9 }, cache.Cells);
        cache.Clear();
        Assert.False(cache.Matches(1));
        Assert.Null(cache.Cells);
    }

    [Fact]
    public void DifferentSettingsWithEquivalentCellsKeepTheExistingSnapshot()
    {
        var cache = new GeometryCache<(int Rotation, float Range), int>();
        Assert.True(cache.Set((0, 1f), [5, 9]));
        var original = cache.Cells;
        Assert.False(cache.Matches((1, 1.1f)));
        Assert.False(cache.Set((1, 1.1f), [5, 9]));
        Assert.Same(original, cache.Cells);
        Assert.True(cache.Matches((1, 1.1f)));
        Assert.True(cache.Set((1, 2f), [5, 9, 10]));
        Assert.NotSame(original, cache.Cells);
    }
}
