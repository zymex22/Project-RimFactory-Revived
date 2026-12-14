using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class IngredientAmountsTests
{
    [Fact]
    public void RepeatedUseOfOneStackCountsAgainstTheSameLiveAmount()
    {
        (int Stack, int Count)[] split = [(7, 4), (7, 6), (9, 10)];
        Assert.True(IngredientAmounts.CanTake(split, x => x.Stack, x => x.Count, _ => 10));
        Assert.False(IngredientAmounts.CanTake(split, x => x.Stack, x => x.Count, id => id == 7 ? 9 : 10));
    }

    [Fact]
    public void AReservedOrMissingStackInvalidatesTheEntireSelection()
    {
        (int Stack, int Count)[] split = [(0, 4), (7, 6)];
        Assert.False(IngredientAmounts.CanTake(split, x => x.Stack, x => x.Count, id => id == 7 ? 0 : 10));
    }
}
