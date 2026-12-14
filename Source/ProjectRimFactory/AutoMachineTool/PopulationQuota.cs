using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.AutoMachineTool;

internal static class PopulationQuota
{
    internal static IEnumerable<T> Select<T>(IReadOnlyCollection<T> animals, int keep, bool adult,
        Func<T, bool> eligible, Func<T, long> age)
    {
        int surplus = animals.Count - keep;
        if (surplus <= 0) return [];
        var candidates = animals.Where(eligible);
        return (adult ? candidates.OrderByDescending(age) : candidates.OrderBy(age)).Take(surplus);
    }
}
