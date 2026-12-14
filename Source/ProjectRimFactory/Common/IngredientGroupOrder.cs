using System;
using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.Common;

internal static class IngredientGroupOrder
{
    internal static List<T> ByRemainingValue<T>(IEnumerable<T> groups, Func<T, bool> isStuff, Func<T, float> value)
        => groups.OrderByDescending(isStuff).ThenByDescending(value).ToList();
}
