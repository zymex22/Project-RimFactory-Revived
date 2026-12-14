using System.Collections.Generic;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class GridSearchCursorTests
{
    [Fact]
    public void ALongStackListAndEmptyCellsEachConsumeTheSharedSlice()
    {
        var cursor = new GridSearchCursor<int>();
        var visits = new List<(int, int)>();
        (bool, bool, int) Inspect(int cell, int item)
        {
            visits.Add((cell, item));
            return cell == 0 && item < 48 ? (true, false, 0)
                : cell == 2 && item == 0 ? (true, true, 34)
                : default;
        }
        for (int i = 0; i < 3; i++)
            Assert.Equal(SearchProgress.Pending, cursor.Advance(3, 16, Inspect, out _));
        Assert.Equal(48, visits.Count);
        Assert.Equal(SearchProgress.Found, cursor.Advance(3, 16, Inspect, out int found));
        Assert.Equal(34, found);
        Assert.Equal((2, 0), visits[^1]);
        Assert.Equal(SearchProgress.Exhausted, cursor.Advance(3, 16, Inspect, out _));
        cursor.Advance(3, 1, Inspect, out _);
        Assert.Equal((0, 0), visits[^1]);
    }
}
