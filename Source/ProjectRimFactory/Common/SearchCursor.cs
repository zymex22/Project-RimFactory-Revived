using System;

namespace ProjectRimFactory.Common;

internal enum SearchProgress
{
    Pending,
    Found,
    Exhausted
}

internal sealed class SearchCursor<T>
{
    private readonly int retryTicks;
    private int next;
    private int retryAt;
    private bool found;
    private T candidate;

    internal SearchCursor(int retryTicks)
    {
        this.retryTicks = retryTicks;
    }

    internal SearchProgress Status(int tick)
    {
        if (found) return SearchProgress.Found;
        return tick < retryAt ? SearchProgress.Exhausted : SearchProgress.Pending;
    }

    internal bool Advance(int tick, int count, int limit, Func<int, (bool, T)> inspect)
    {
        if (Status(tick) != SearchProgress.Pending) return false;
        while (next < count && limit-- > 0)
        {
            var (accepted, value) = inspect(next++);
            if (!accepted) continue;
            candidate = value;
            found = true;
            return false;
        }
        if (next < count) return true;
        next = 0;
        retryAt = tick + retryTicks;
        return false;
    }

    internal T Take()
    {
        var value = candidate;
        candidate = default;
        found = false;
        return value;
    }

    internal void Reset()
    {
        next = 0;
        retryAt = 0;
        found = false;
        candidate = default;
    }
}
