using System.Collections.Generic;
using System.Linq;

namespace ProjectRimFactory.Common;

internal sealed class GeometryCache<TKey, TCell>
{
    private TKey key;
    public List<TCell> Cells { get; private set; }
    public bool Matches(TKey current) => Cells != null && EqualityComparer<TKey>.Default.Equals(key, current);

    public bool Set(TKey current, IEnumerable<TCell> cells)
    {
        var next = new List<TCell>(cells);
        key = current;
        if (Cells != null && Cells.SequenceEqual(next))
        {
            return false;
        }
        Cells = next;
        return true;
    }

    public void Clear()
    {
        key = default;
        Cells = null;
    }
}
