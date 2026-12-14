using ProjectRimFactory.Common;
using Xunit;

namespace ProjectRimFactory.PerformanceTests;

public class IngredientGroupOrderTests
{
    [Fact]
    public void ReorderingAfterConsumptionKeepsStuffFirstAndPreservesTies()
    {
        string[] groups = ["ordinary", "wood", "steel", "silver"];
        bool Stuff(string group) => group != "ordinary";
        float Units(string group) => group switch { "ordinary" => 100, "wood" => 80, _ => 20 };
        var first = IngredientGroupOrder.ByRemainingValue(groups, Stuff, Units);
        Assert.Equal(new[] { "wood", "steel", "silver", "ordinary" }, first);
        Assert.Equal(new[] { "steel", "silver", "wood", "ordinary" },
            IngredientGroupOrder.ByRemainingValue(first, Stuff, group => group == "wood" ? 10 : Units(group)));
    }
}
