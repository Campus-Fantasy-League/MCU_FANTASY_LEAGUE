using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public class SquadValidatorTests
{
    private readonly SquadValidator _validator = new(new SquadRules());

    /// <summary>15 players: 2 GK, 5 DEF, 5 MID, 3 FWD, spread so each of 5 teams has 3.</summary>
    private static List<SquadPick> ValidPicks(decimal price = 6m)
    {
        var picks = new List<SquadPick>();
        var layout = new[]
        {
            (Position.Goalkeeper, 2), (Position.Defender, 5), (Position.Midfielder, 5), (Position.Forward, 3)
        };
        var id = 1;
        foreach (var (position, count) in layout)
            for (var i = 0; i < count; i++)
            {
                picks.Add(new SquadPick(id, (id - 1) % 5 + 1, position, price));
                id++;
            }
        return picks;
    }

    [Fact]
    public void Valid_squad_has_no_errors()
    {
        Assert.Empty(_validator.Validate(ValidPicks(), captainId: 1, viceCaptainId: 2));
    }

    [Fact]
    public void Over_budget_is_rejected()
    {
        var errors = _validator.Validate(ValidPicks(price: 7m), 1, 2); // 15 x 7 = 105
        Assert.Contains(errors, e => e.Contains("budget"));
    }

    [Fact]
    public void Too_many_from_one_team_is_rejected()
    {
        var picks = ValidPicks().Select(p => p with { TeamId = 1 }).ToList();
        var errors = _validator.Validate(picks, 1, 2);
        Assert.Contains(errors, e => e.Contains("one team"));
    }

    [Fact]
    public void Captain_must_be_in_squad()
    {
        var errors = _validator.Validate(ValidPicks(), captainId: 999, viceCaptainId: 2);
        Assert.Contains(errors, e => e.Contains("Captain must be in the squad"));
    }

    [Fact]
    public void Wrong_squad_size_is_rejected()
    {
        var errors = _validator.Validate(ValidPicks().Take(14).ToList(), 1, 2);
        Assert.Contains(errors, e => e.Contains("exactly 15"));
    }

    [Fact]
    public void Forward_cannot_occupy_goalkeeper_bench_slot()
    {
        var picks = ValidPicks();
        var starters = new[] { 1, 3, 4, 5, 8, 9, 10, 11, 13, 14, 15 };
        var bench = new[] { 12, 2, 6, 7 }; // midfielder in the reserve GK slot
        var errors = _validator.ValidateLineup(picks, starters, bench, 1, 3);
        Assert.Contains(errors, e => e.Contains("reserved for a goalkeeper"));
    }

    [Fact]
    public void Valid_lineup_has_eleven_starters_and_position_locked_bench()
    {
        var picks = ValidPicks();
        var starters = new[] { 1, 3, 4, 5, 8, 9, 10, 11, 13, 14, 15 };
        var bench = new[] { 2, 6, 7, 12 };
        Assert.Empty(_validator.ValidateLineup(picks, starters, bench, 1, 3));
    }
}
