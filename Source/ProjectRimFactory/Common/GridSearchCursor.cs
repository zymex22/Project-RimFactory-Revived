using System;

namespace ProjectRimFactory.Common;

internal sealed class GridSearchCursor<T>
{
    private int cell;
    private int item;

    internal SearchProgress Advance(int cells, int limit, Func<int, int, (bool Present, bool Match, T Value)> inspect, out T found)
    {
        found = default;
        for (int step = 0; step < limit && cell < cells; step++)
        {
            var entry = inspect(cell, item);
            if (!entry.Present)
            {
                cell++;
                item = 0;
                continue;
            }
            item++;
            if (!entry.Match) continue;
            found = entry.Value;
            return SearchProgress.Found;
        }
        if (cell < cells) return SearchProgress.Pending;
        Reset();
        return SearchProgress.Exhausted;
    }

    internal void Reset()
    {
        cell = 0;
        item = 0;
    }
}
