using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public class PointsCalculatorTests
{
    private readonly PointsCalculator _calc = new();

    [Fact]
    public void Forward_goal_and_appearance_is_5()
    {
        var points = _calc.Calculate(Position.Forward, new[] { EventType.Appearance, EventType.Goal });
        Assert.Equal(5, points);
    }

    [Fact]
    public void Defender_clean_sheet_and_goal()
    {
        var points = _calc.Calculate(Position.Defender,
            new[] { EventType.Appearance, EventType.CleanSheet, EventType.Goal });
        Assert.Equal(1 + 4 + 6, points);
    }

    [Fact]
    public void Midfielder_gets_no_clean_sheet_points()
    {
        Assert.Equal(0, ScoringRules.PointsFor(Position.Midfielder, EventType.CleanSheet));
    }

    [Fact]
    public void Cards_subtract_points()
    {
        var points = _calc.Calculate(Position.Midfielder,
            new[] { EventType.Appearance, EventType.YellowCard, EventType.RedCard });
        Assert.Equal(1 - 1 - 3, points);
    }

    [Theory]
    [InlineData(7, true, 14)]
    [InlineData(7, false, 7)]
    public void Captain_doubles_points(int basePoints, bool isCaptain, int expected)
    {
        Assert.Equal(expected, _calc.ApplyCaptain(basePoints, isCaptain));
    }
}
