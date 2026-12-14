using System.Collections.Generic;

namespace ProjectRimFactory.AutoMachineTool;

internal sealed class ScheduledActions<T>
{
    private Dictionary<int, HashSet<T>> byTick = new();
    private readonly Dictionary<T, HashSet<int>> byAction = new();

    internal void Add(int tick, T action)
    {
        if (!byTick.TryGetValue(tick, out var atTick)) byTick.Add(tick, atTick = new());
        if (!atTick.Add(action)) return;
        if (!byAction.TryGetValue(action, out var ticks)) byAction.Add(action, ticks = new());
        ticks.Add(tick);
    }

    internal HashSet<T> AtTick(int tick) => byTick.GetValueOrDefault(tick);

    internal void Complete(int tick)
    {
        if (!byTick.Remove(tick, out var actions)) return;
        foreach (var action in actions)
        {
            var ticks = byAction[action];
            ticks.Remove(tick);
            if (ticks.Count == 0) byAction.Remove(action);
        }
    }

    internal void Cancel(T action)
    {
        if (!byAction.Remove(action, out var ticks)) return;
        foreach (int tick in ticks)
        {
            var actions = byTick[tick];
            actions.Remove(action);
            if (actions.Count == 0) byTick.Remove(tick);
        }
    }

    internal void Shift(int offset)
    {
        if (offset == 0) return;
        var previous = byTick;
        byTick = new Dictionary<int, HashSet<T>>(previous.Count);
        byAction.Clear();
        foreach (var (tick, actions) in previous)
        {
            foreach (var action in actions) Add(tick + offset, action);
        }
    }
}
