using System;
using System.Collections.Generic;
using System.Linq;
using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class TickWorkQueueTests
{
    [Fact]
    public void QueueBoundsWorkAndRotatesAcrossTicksWithoutDuplicatingRequests()
    {
        var queue = new TickWorkQueue();
        var visits = new List<int>();
        Func<int, bool>[] jobs = Enumerable.Range(0, 12).Select<int, Func<int, bool>>(id => size =>
        {
            Assert.Equal(16, size);
            visits.Add(id);
            return true;
        }).ToArray();
        foreach (var job in jobs)
        {
            queue.Enqueue(job);
            queue.Enqueue(job);
        }
        queue.Run(100);
        queue.Run(100);
        Assert.Equal(Enumerable.Range(0, 8), visits);
        queue.Cancel(jobs[2]);
        queue.Run(101);
        Assert.Equal(new[] { 8, 9, 10, 11, 0, 1, 3, 4 }, visits.Skip(8));
    }

    [Fact]
    public void WaitingValidationKeepsItsTurnAndCancellationReleasesTheSlot()
    {
        var queue = new TickWorkQueue();
        var first = Enumerable.Range(0, 4).Select(_ => new object()).ToArray();
        foreach (var key in first) Assert.True(queue.TryValidate(key, 100));

        var waiting = Enumerable.Range(0, 4).Select(_ => new object()).ToArray();
        foreach (var key in waiting) Assert.False(queue.TryValidate(key, 100));
        Assert.True(queue.TryValidate(first[0], 101));
        Assert.False(queue.TryValidate(first[1], 101));
        queue.CancelValidation(waiting[0]);
        foreach (var key in waiting.Skip(1)) Assert.True(queue.TryValidate(key, 101));
        Assert.False(queue.TryValidate(new object(), 101));
    }

    [Fact]
    public void ARequestThatStopsPollingCannotStarveNewWork()
    {
        var queue = new TickWorkQueue();
        for (int i = 0; i < 8; i++) queue.TryValidate(new object(), 20);
        Assert.True(queue.TryValidate(new object(), 85));
    }

    [Fact]
    public void CancellingAnotherRequestCannotAwardASecondSliceInTheSameTick()
    {
        var queue = new TickWorkQueue();
        int visits = 0;
        Func<int, bool> cancelled = _ => throw new InvalidOperationException();
        queue.Enqueue(_ =>
        {
            visits++;
            queue.Cancel(cancelled);
            return true;
        });
        queue.Enqueue(cancelled);
        queue.Run(100);
        Assert.Equal(1, visits);
    }

    [Fact]
    public void AFailedSliceStillLeavesTheNextRequestRunnable()
    {
        var queue = new TickWorkQueue();
        var calls = new List<string>();
        queue.Enqueue(_ => throw new InvalidOperationException("failed"));
        queue.Enqueue(_ =>
        {
            calls.Add("next");
            return false;
        });
        queue.Run(100, error => calls.Add(error.Message));
        Assert.Equal(new[] { "failed", "next" }, calls);
    }
}
