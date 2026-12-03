using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public class NexligaPlayerRulesTests
{
    [Theory]
    [InlineData("Goalkeeper", Position.Goalkeeper)]
    [InlineData("Centre Back", Position.Defender)]
    [InlineData("Left Back", Position.Defender)]
    [InlineData("Right Back", Position.Defender)]
    [InlineData("Defensive Midfielder", Position.Midfielder)]
    [InlineData("Central Midfielder", Position.Midfielder)]
    [InlineData("Attacking Midfielder", Position.Midfielder)]
    [InlineData("Left Winger", Position.Midfielder)]
    [InlineData("Right Winger", Position.Midfielder)]
    [InlineData("Striker", Position.Forward)]
    [InlineData("Second Striker", Position.Forward)]
    [InlineData("CF", Position.Forward)]
    [InlineData("Centre Forward", Position.Forward)]
    public void Maps_every_source_position(string source, Position expected)
    {
        Assert.Equal(expected, NexligaPlayerRules.MapPosition(source));
    }

    [Fact]
    public void New_players_receive_a_bounded_starting_price()
    {
        Assert.Equal(7m, NexligaPlayerRules.InitialPrice(Position.Forward, new NexligaPlayerStats()));
        Assert.Equal(9m, NexligaPlayerRules.InitialPrice(Position.Forward,
            new NexligaPlayerStats { Appearances = 5, Goals = 10 }));
    }

    [Theory]
    [InlineData("#FF00AA", "#ff00aa")]
    [InlineData("red; background:url(x)", "#28c7be")]
    public void Only_hex_team_colors_are_used(string source, string expected)
    {
        Assert.Equal(expected, NexligaPlayerRules.TeamColor(source));
    }
}
