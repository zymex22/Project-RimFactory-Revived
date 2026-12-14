using System;
using ProjectRimFactory.Common;

namespace ProjectRimFactory.Drones;

internal static class DroneGrowerOrder
{
    internal static SearchProgress Prepare(Func<bool, SearchProgress> request, Func<bool, bool> admit)
    {
        var harvest = request(false);
        bool sowing = harvest == SearchProgress.Exhausted;
        var status = sowing ? request(true) : harvest;
        if (status == SearchProgress.Found && !admit(sowing)) return SearchProgress.Pending;
        return status;
    }
}
