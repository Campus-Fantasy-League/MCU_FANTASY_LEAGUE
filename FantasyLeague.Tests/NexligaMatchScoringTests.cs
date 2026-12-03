using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public class NexligaMatchScoringTests
{
    [Fact]
    public void Scores_confirmed_appearances_events_and_clean_sheets()
    {
        var players = new[]
        {
            new SourceMatchPlayer("keeper", "home", Position.Goalkeeper, true),
            new SourceMatchPlayer("defender", "home", Position.Defender, true),
            new SourceMatchPlayer("forward", "home", Position.Forward, true),
            new SourceMatchPlayer("reserve", "home", Position.Midfielder, false),
            new SourceMatchPlayer("unused", "home", Position.Forward, false)
        };
        var events = new[]
        {
            new SourceMatchEvent("substitution", "reserve", "forward", null, 70),
            new SourceMatchEvent("penalty", "forward", null, "defender", 20),
            new SourceMatchEvent("yellow_card", "reserve", null, null, 80)
        };
        var scores = NexligaMatchScoring.Calculate(players, events, "home", "away", 1, 0);
        Assert.Equal(5, scores["keeper"]);
        Assert.Equal(8, scores["defender"]);
        Assert.Equal(5, scores["forward"]);
        Assert.Equal(0, scores["reserve"]);
        Assert.False(scores.ContainsKey("unused"));
    }
}
