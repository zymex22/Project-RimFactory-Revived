using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class ClosestCandidateTests
{
    [Fact]
    public void ChoosesTheFirstNearestEligiblePortWithoutCheckingFurtherPorts()
    {
        (string Port, float Cost)[] ports = [("first", 5), ("furthest", 7), ("blocked", 1), ("tie", 5)];
        var closest = ClosestCandidate.Find(ports, port => port.Cost,
            port => port.Port switch
            {
                "first" => true,
                "blocked" => false,
                _ => throw new System.InvalidOperationException("The slower port cannot improve the result.")
            }, port => port.Port, 10);
        Assert.Equal("first", closest.Value);
        Assert.Equal(5, closest.Key);
    }

    [Fact]
    public void TheDistanceLimitIsExclusive()
    {
        Assert.Null(ClosestCandidate.Find(new[] { "port" }, _ => 10, _ => true, port => port, 10).Value);
    }
}
