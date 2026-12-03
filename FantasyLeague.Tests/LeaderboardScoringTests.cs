using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public class LeaderboardScoringTests
{
    [Fact]
    public void Scores_only_players_selected_for_each_gameweek()
    {
        var picks = new[]
        {
            new SquadGameweekPick { GameweekId = 1, PlayerId = 1, IsCaptain = true },
            new SquadGameweekPick { GameweekId = 2, PlayerId = 2, IsCaptain = true }
        };
        var points = new Dictionary<(int GameweekId, int PlayerId), int>
        {
            [(1, 1)] = 5,
            [(1, 2)] = 10,
            [(2, 1)] = 20,
            [(2, 2)] = 3
        };

        Assert.Equal(16, LeaderboardScoring.Total(picks, points));
    }
}
