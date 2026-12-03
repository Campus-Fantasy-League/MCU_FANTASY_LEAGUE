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
        var picksBySquad = picks.GroupBy(p => p.SquadId)
            .ToDictionary(g => g.Key, g => g.AsEnumerable());

        // Captain's points count double.
        var rows = squads
            .Select(s => new LeaderboardRow(
                s.TeamName,
                LeaderboardScoring.Total(picksBySquad.GetValueOrDefault(s.Id) ?? [], points)))
            .OrderByDescending(r => r.Points)
            .ToList();

        return View(rows);
    }
}
