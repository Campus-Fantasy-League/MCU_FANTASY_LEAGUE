using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Services;

public static class PlayerScoutService
{
    public static async Task<IReadOnlyDictionary<int, PlayerScoutInfo>> BuildAsync(
        AppDbContext db, IReadOnlyCollection<Player> players)
    {
        var pointRows = await db.PlayerPoints.AsNoTracking().ToListAsync();
        var weeks = await db.Gameweeks.AsNoTracking().ToListAsync();
        var weekById = weeks.ToDictionary(w => w.Id, w => w.Number);
        var recentWeeks = pointRows.Select(row => weekById.GetValueOrDefault(row.GameweekId))
            .Where(number => number > 0).Distinct().OrderDescending().Take(4).ToList();
        var points = pointRows
            .Where(row => weekById.ContainsKey(row.GameweekId))
            .ToDictionary(row => (row.PlayerId, weekById[row.GameweekId]), row => row.Points);

        var fixtures = await db.LeagueFixtures.AsNoTracking()
            .Where(f => f.Status == "scheduled" &&
                (!f.KickoffAt.HasValue || f.KickoffAt >= DateTime.UtcNow))
            .OrderBy(f => f.Matchweek).ThenBy(f => f.KickoffAt).ToListAsync();
        var teams = await db.Teams.AsNoTracking().ToDictionaryAsync(t => t.Id);
        var nextByTeam = teams.Keys.ToDictionary(id => id, id =>
            (IReadOnlyList<UpcomingOpponent>)fixtures.Where(f => f.HomeTeamId == id || f.AwayTeamId == id)
                .Take(3).Select(f =>
                {
                    var home = f.HomeTeamId == id;
                    var opponent = teams[home ? f.AwayTeamId : f.HomeTeamId];
                    return new UpcomingOpponent(f.Matchweek,
                        string.IsNullOrWhiteSpace(opponent.ShortName) ? opponent.Name : opponent.ShortName,
                        home, f.KickoffAt);
                }).ToList());

        return players.ToDictionary(player => player.Id, player => new PlayerScoutInfo(
            recentWeeks.Select(week => new RecentWeekPoints(week,
                points.TryGetValue((player.Id, week), out var score) ? score : null)).ToList(),
            nextByTeam.GetValueOrDefault(player.TeamId) ?? []));
    }
}
