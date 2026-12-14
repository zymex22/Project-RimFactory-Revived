using System.Linq;
using ProjectRimFactory.Storage;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class StorageStackIndexTests
{
    private sealed record Stack(int Id, int Def);

    [Fact]
    public void ReusesIndexAcrossPortsAndPreservesStackOrderWithoutDuplicates()
    {
        var index = new StorageStackIndex<Stack, int>();
        Stack[] stacks = [new(1, 5), new(2, 7), new(3, 5), new(1, 5)];
        int inspected = 0;
        int GetDef(Stack stack)
        {
            inspected++;
            return stack.Def;
        }

        for (int port = 0; port < 12; port++) index.Refresh(stacks, GetDef, 1, 20 + port);
        Assert.Equal(3, inspected);
        Assert.Equal(new[] { 1, 2, 3 }, index.Ordered.Select(stack => stack.Id));
        Assert.Equal(new[] { 1, 3 }, index.OfDef(5).Select(stack => stack.Id));
        Assert.Empty(index.OfDef(12));
        Assert.Equal(2, index.First(_ => true, stack => stack.Id != 1).Id);
        Assert.Equal(3, index.First(def => def == 5, stack => stack.Id != 1).Id);
    }

    [Fact]
    public void AChangedRevisionRefreshesImmediatelyEvenAtTheSameTick()
    {
        var index = new StorageStackIndex<Stack, int>();
        index.Refresh([new(1, 5)], stack => stack.Def, 1, 20);
        index.Refresh([new(2, 6)], stack => stack.Def, 2, 20);
        Assert.Empty(index.OfDef(5));
        Assert.Equal(2, Assert.Single(index.OfDef(6)).Id);
    }

    [Fact]
    public void PeriodicRefreshReconcilesChangesMadeOutsideTheStorageHooks()
    {
        var index = new StorageStackIndex<Stack, int>();
        index.Refresh([new(1, 5)], stack => stack.Def, 1, 20);
        index.Refresh([new(2, 6)], stack => stack.Def, 1, 80);
        Assert.Empty(index.OfDef(5));
        Assert.Equal(2, Assert.Single(index.OfDef(6)).Id);
    }

    [Fact]
    public void IntakeAndRemovalKeepTheWarmIndexCurrentEvenAtTheSameTick()
    {
        var index = new StorageStackIndex<Stack, int>();
        Stack first = new(1, 5);
        Stack second = new(2, 7);
        Stack third = new(3, 5);
        index.Refresh([first, second, third], stack => stack.Def, 1, 20);
        index.Append(new(4, 7), 7);
        index.Remove(first);
        index.Remove(third);
        index.Append(new(5, 5), 5);

        // A second port sees the live updates without enumerating the storage.
        index.Refresh([], _ => throw new System.InvalidOperationException(), 1, 20);
        Assert.Equal(new[] { 2, 4, 5 }, index.Ordered.Select(stack => stack.Id));
        Assert.Equal(2, index.First(_ => true, _ => true).Id);
        Assert.Equal(5, Assert.Single(index.OfDef(5)).Id);
        Assert.Equal(new[] { 2, 4 }, index.OfDef(7).Select(stack => stack.Id));
    }
}
