using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Common;

internal static class ClosestCandidate
{
    internal static KeyValuePair<float, TValue> Find<TCandidate, TValue>(IEnumerable<TCandidate> candidates,
        Func<TCandidate, float> distance, Func<TCandidate, bool> allowed, Func<TCandidate, TValue> value, float maximum)
    {
        KeyValuePair<float, TValue> closest = default;
        foreach (var candidate in candidates)
        {
            float current = distance(candidate);
            if (!(current < maximum) || !allowed(candidate)) continue;
            closest = new KeyValuePair<float, TValue>(current, value(candidate));
            maximum = current;
        }
        return closest;
    }
}
