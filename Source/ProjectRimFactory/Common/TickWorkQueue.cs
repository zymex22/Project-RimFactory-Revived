using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace ProjectRimFactory.Common;

internal sealed class TickWorkQueue
{
    internal const int SliceSize = 16;
    internal const int MaxSlices = 8;
    internal const int MaxValidations = 4;
    private const int ValidationWaitTicks = 64;

    private readonly LinkedList<Func<int, bool>> queue = new();
    private readonly HashSet<Func<int, bool>> serviced = new();
    private readonly Dictionary<Func<int, bool>, LinkedListNode<Func<int, bool>>> queued = new();
    private readonly LinkedList<ValidationRequest> waiting = new();
    private readonly Dictionary<object, LinkedListNode<ValidationRequest>> requests = new();
    private int lastTick = -1;
    private int validationTick = -1;
    private int validations;

    private readonly record struct ValidationRequest(object Key, int LastSeen);

    internal TimeSpan LastSliceTime { get; private set; }

    internal void Enqueue(Func<int, bool> work)
    {
        if (!queued.ContainsKey(work)) queued.Add(work, queue.AddLast(work));
    }

    internal void Cancel(Func<int, bool> work)
    {
        if (queued.Remove(work, out var node)) queue.Remove(node);
    }

    internal void Run(int tick, Action<Exception> reportError = null)
    {
        if (lastTick == tick) return;
        lastTick = tick;
        if (queue.Count == 0)
        {
            LastSliceTime = TimeSpan.Zero;
            return;
        }

        long started = Stopwatch.GetTimestamp();
        int slices = Math.Min(queue.Count, MaxSlices);
        for (int i = 0; i < slices && queue.First != null; i++)
        {
            var work = queue.First.Value;
            if (!serviced.Add(work)) break;
            Cancel(work);
            try
            {
                if (work(SliceSize)) Enqueue(work);
            }
            catch (Exception exception) when (reportError != null)
            {
                reportError(exception);
            }
        }
        serviced.Clear();
        LastSliceTime = Stopwatch.GetElapsedTime(started);
    }

    internal bool TryValidate(object key, int tick)
    {
        if (validationTick != tick)
        {
            validationTick = tick;
            validations = 0;
            // Bound cleanup too. Cancelled requests cannot block the queue indefinitely.
            for (int i = 0; i < MaxValidations && waiting.First is { } head; i++)
            {
                if (tick - head.Value.LastSeen <= ValidationWaitTicks) break;
                CancelValidation(head.Value.Key);
            }
        }
        int slots = MaxValidations - validations;
        requests.TryGetValue(key, out var request);
        for (var node = waiting.First; node != null && slots > 0; node = node.Next, slots--)
        {
            if (node == request)
            {
                CancelValidation(key);
                validations++;
                return true;
            }
        }
        // Leave one slot available while older requests are between their polling ticks.
        // The other slots stay available to the oldest requests.
        if (request == null && (slots > 0 || validations == 0))
        {
            validations++;
            return true;
        }

        var updated = new ValidationRequest(key, tick);
        if (request == null) requests.Add(key, waiting.AddLast(updated));
        else request.Value = updated;
        return false;
    }

    internal void CancelValidation(object key)
    {
        if (requests.Remove(key, out var node)) waiting.Remove(node);
    }
}
