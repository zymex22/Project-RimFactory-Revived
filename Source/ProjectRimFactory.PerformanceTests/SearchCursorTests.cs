using System.Collections.Generic;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class SearchCursorTests
{
    [Fact]
    public void FindsAValueAfterResumingAndContinuesPastARejectedCandidate()
    {
        var cursor = new SearchCursor<int>(120);
        var inspected = new List<int>();
        (bool, int) Inspect(int index)
        {
            inspected.Add(index);
            return (index == 4, index);
        }

        Assert.True(cursor.Advance(1, 6, 3, Inspect));
        Assert.Equal(SearchProgress.Pending, cursor.Status(1));
        Assert.False(cursor.Advance(2, 6, 3, Inspect));
        Assert.Equal(SearchProgress.Found, cursor.Status(2));
        Assert.Equal(4, cursor.Take());
        Assert.False(cursor.Advance(3, 6, 3, Inspect));
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, inspected);
        Assert.Equal(SearchProgress.Exhausted, cursor.Status(122));
        Assert.Equal(SearchProgress.Pending, cursor.Status(123));
    }

    [Fact]
    public void InvalidationDropsAStaleCandidateAndRestartsAtTheBeginning()
    {
        var cursor = new SearchCursor<int>(120);
        cursor.Advance(1, 4, 4, index => (index == 2, index));
        Assert.Equal(SearchProgress.Found, cursor.Status(1));
        cursor.Reset();
        Assert.Equal(SearchProgress.Pending, cursor.Status(1));
        cursor.Advance(2, 4, 4, index => (true, index));
        Assert.Equal(0, cursor.Take());
    }
}
