using ProjectRimFactory.AutoMachineTool;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class ScheduledActionsTests
{
    [Fact]
    public void CancellationRemovesEveryOccurrenceAndKeepsOtherActions()
    {
        var queue = new ScheduledActions<string>();
        queue.Add(5, "a");
        queue.Add(5, "a");
        queue.Add(5, "b");
        queue.Add(9, "a");
        queue.Add(11, "b");
        Assert.Equal(2, queue.AtTick(5).Count);
        queue.Cancel("a");
        Assert.Equal("b", Assert.Single(queue.AtTick(5)));
        Assert.Null(queue.AtTick(9));
        Assert.Equal("b", Assert.Single(queue.AtTick(11)));
    }

    [Fact]
    public void CompletionAndTimeShiftPreserveNewlyScheduledWork()
    {
        var queue = new ScheduledActions<string>();
        queue.Add(5, "a");
        queue.Add(6, "a");
        queue.Complete(5);
        queue.Shift(40);
        Assert.Null(queue.AtTick(5));
        Assert.Null(queue.AtTick(6));
        Assert.Equal("a", Assert.Single(queue.AtTick(46)));
        queue.Cancel("a");
        Assert.Null(queue.AtTick(46));
    }
}
