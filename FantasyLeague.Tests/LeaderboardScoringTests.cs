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
            new SquadGameweekPick { GameweekId = 1, PlayerId = 1, IsCaptain = true, IsStarter = true },
            new SquadGameweekPick { GameweekId = 2, PlayerId = 2, IsCaptain = true, IsStarter = true }
        };
        var points = new Dictionary<(int GameweekId, int PlayerId), int>
        {
            [(1, 1)] = 5,
            [(1, 2)] = 10,
            [(2, 1)] = 20,
            [(2, 2)] = 3
        };

        Assert.Equal(16, LeaderboardScoring.Total(picks, points,
            new Dictionary<int, Position> { [1] = Position.Goalkeeper, [2] = Position.Goalkeeper }));
    }

    [Fact]
    public void Bench_only_replaces_non_appearance_and_respects_position()
    {
        var picks = Enumerable.Range(1, 15).Select(id => new SquadGameweekPick
        {
            GameweekId = 1, PlayerId = id, IsStarter = id <= 11,
            BenchOrder = id > 11 ? id - 12 : null,
            IsCaptain = id == 1, IsViceCaptain = id == 2
        }).ToArray();
        var positions = new Dictionary<int, Position>
        {
            [1] = Position.Goalkeeper, [2] = Position.Defender, [3] = Position.Defender,
            [4] = Position.Defender, [5] = Position.Midfielder, [6] = Position.Midfielder,
            [7] = Position.Midfielder, [8] = Position.Midfielder, [9] = Position.Forward,
            [10] = Position.Forward, [11] = Position.Forward, [12] = Position.Goalkeeper,
            [13] = Position.Defender, [14] = Position.Midfielder, [15] = Position.Forward
        };
        var points = Enumerable.Range(2, 14).Where(id => id != 3)
            .ToDictionary(id => (1, id), id => id == 2 ? 5 : 1);
        // GK 1 and DEF 3 are absent. GK 12 and DEF 13 replace them; vice 2 doubles.
        Assert.Equal(20, LeaderboardScoring.Total(picks, points, positions));
        // Before every fixture finishes, those starters may still play later.
        Assert.Equal(13, LeaderboardScoring.Total(picks, points, positions, new HashSet<int>()));
    }
}
