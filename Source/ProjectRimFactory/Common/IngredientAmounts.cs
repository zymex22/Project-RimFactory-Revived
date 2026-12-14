using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Common;

internal static class IngredientAmounts
{
    internal static bool CanTake<T, TStack>(IEnumerable<T> selection, Func<T, TStack> stackOf,
        Func<T, int> quantityOf, Func<TStack, int> available)
    {
        var totals = new Dictionary<TStack, int>();
        foreach (var entry in selection)
        {
            int count = quantityOf(entry);
            if (count <= 0) continue;
            var stack = stackOf(entry);
            int previous = totals.GetValueOrDefault(stack);
            if (count > available(stack) - previous) return false;
            totals[stack] = previous + count;
        }
        return true;
    }
}
