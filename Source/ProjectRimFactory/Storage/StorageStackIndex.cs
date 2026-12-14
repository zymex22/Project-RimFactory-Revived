using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Storage;

internal sealed class StorageStackIndex<TItem, TDef>
{
    private readonly List<TItem> ordered = new();
    private readonly Dictionary<TItem, int> ordinal = new();
    private readonly Dictionary<TDef, List<TItem>> byDef = new();
    private int lastRevision = -1;
    private int rebuiltAt = -1;

    internal IReadOnlyList<TItem> Ordered => ordered;
    internal IEnumerable<TDef> Definitions => byDef.Keys;

    internal IReadOnlyList<TItem> OfDef(TDef def) => byDef.TryGetValue(def, out var matches) ? matches : [];

    internal TItem First(Func<TDef, bool> allowsDef, Func<TItem, bool> allowsItem)
    {
        var found = default(TItem);
        int earliest = ordered.Count;
        foreach (var (def, items) in byDef)
        {
            if (!allowsDef(def)) continue;
            foreach (var item in items)
            {
                int position = ordinal[item];
                if (position >= earliest) break;
                if (!allowsItem(item)) continue;
                found = item;
                earliest = position;
                break;
            }
        }
        return found;
    }

    internal void Refresh(IEnumerable<TItem> items, Func<TItem, TDef> getDef, int revision, int tick)
    {
        // The periodic refresh also covers external mods that touch the public storage list.
        if (revision == lastRevision && tick >= rebuiltAt && tick - rebuiltAt < 60) return;
        lastRevision = revision;
        rebuiltAt = tick;
        ordered.Clear();
        byDef.Clear();
        ordinal.Clear();
        foreach (var item in items)
        {
            if (item == null || !ordinal.TryAdd(item, ordered.Count)) continue;
            var def = getDef(item);
            if (!byDef.TryGetValue(def, out var group))
            {
                group = new List<TItem>();
                byDef.Add(def, group);
            }
            group.Add(item);
            ordered.Add(item);
        }
    }
}
