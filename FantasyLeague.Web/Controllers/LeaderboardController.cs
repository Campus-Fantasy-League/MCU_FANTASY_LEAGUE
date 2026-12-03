using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Controllers;

public class LeaderboardController : Controller
{
    private readonly AppDbContext _db;

    public LeaderboardController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var squads = await _db.Squads.AsNoTracking().ToListAsync();

        var points = (await _db.PlayerPoints.AsNoTracking().ToListAsync())
            .ToDictionary(p => (p.GameweekId, p.PlayerId), p => p.Points);
        var picks = await _db.SquadGameweekPicks.AsNoTracking().ToListAsync();
        var positions = await _db.Players.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Position);
        var gameweeks = await _db.Gameweeks.AsNoTracking().ToListAsync();
        var fixtures = await _db.LeagueFixtures.AsNoTracking().ToListAsync();
        var finalizedWeekIds = gameweeks.Where(week =>
        {
            var matches = fixtures.Where(f => f.Matchweek == week.Number).ToList();
            return matches.Count > 0 && matches.All(f => f.Status == "played");
        }).Select(week => week.Id).ToHashSet();
        var closedWeekIds = await _db.Gameweeks.AsNoTracking()
            .Where(g => g.Deadline <= DateTime.UtcNow).Select(g => g.Id).ToListAsync();
        var hits = (await _db.SquadGameweekTransfers.AsNoTracking()
            .Where(t => closedWeekIds.Contains(t.GameweekId)).ToListAsync())
            .GroupBy(t => t.SquadId).ToDictionary(g => g.Key, g => g.Sum(t => t.HitPoints));
        var picksBySquad = picks.GroupBy(p => p.SquadId)
            .ToDictionary(g => g.Key, g => g.AsEnumerable());

        var rows = squads
            .Select(s => new LeaderboardRow(
                s.TeamName,
                LeaderboardScoring.Total(picksBySquad.GetValueOrDefault(s.Id) ?? [], points, positions,
                    finalizedWeekIds)
                    - hits.GetValueOrDefault(s.Id)))
            .OrderByDescending(r => r.Points)
            .ToList();

        return View(rows);
    }
}
