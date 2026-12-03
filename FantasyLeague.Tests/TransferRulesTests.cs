using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public class TransferRulesTests
{
    [Fact]
    public void Unused_free_transfers_roll_to_five()
    {
        Assert.Equal(5, TransferRules.Available(new[] { 1, 2, 3, 4, 5, 6, 7 },
            new Dictionary<int, int>()));
    }

    [Fact]
    public void Extra_transfers_cost_four_points_each()
    {
        Assert.Equal(8, TransferRules.HitPoints(3, 1));
        Assert.Equal(1, TransferRules.Available(new[] { 1, 2 },
            new Dictionary<int, int> { [2] = 1 }));
    }
}
