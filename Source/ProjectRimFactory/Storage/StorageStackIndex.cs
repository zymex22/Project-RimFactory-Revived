using System;
using System.Collections.Generic;

namespace ProjectRimFactory.Storage;

internal sealed class StorageStackIndex<TItem, TDef>
{
    private readonly List<TItem> ordered = new();
    private readonly Dictionary<TItem, (TDef Def, int Position)> ordinal = new();
    private int nextPosition;
    private readonly Dictionary<TDef, List<TItem>> byDef = new();
    private int lastRevision = -1;
    private int rebuiltAt = -1;

    internal IReadOnlyList<TItem> Ordered => ordered;
    internal IEnumerable<TDef> Definitions => byDef.Keys;

    internal IReadOnlyList<TItem> OfDef(TDef def) => byDef.TryGetValue(def, out var matches) ? matches : [];

    internal TItem First(Func<TDef, bool> allowsDef, Func<TItem, bool> allowsItem)
    {
        var found = default(TItem);
        int earliest = nextPosition;
        foreach (var (def, items) in byDef)
        {
            if (!allowsDef(def)) continue;
            foreach (var item in items)
            {
                int position = ordinal[item].Position;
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
        nextPosition = 0;
        foreach (var item in items)
        {
            if (item != null && !ordinal.ContainsKey(item)) Append(item, getDef(item));
        }
    }

    internal void Append(TItem item, TDef def)
    {
        if (rebuiltAt < 0 || !ordinal.TryAdd(item, (def, nextPosition))) return;
        nextPosition++;
        if (!byDef.TryGetValue(def, out var group)) byDef.Add(def, group = new());
        group.Add(item);
        ordered.Add(item);
    }

    internal void Remove(TItem item)
    {
        if (!ordinal.Remove(item, out var entry)) return;
        ordered.Remove(item);
        var group = byDef[entry.Def];
        group.Remove(item);
        if (group.Count == 0) byDef.Remove(entry.Def);
    }
}
