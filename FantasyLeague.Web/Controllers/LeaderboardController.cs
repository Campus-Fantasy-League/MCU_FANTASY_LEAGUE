using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Controllers;

public class LeaderboardController : Controller
{
    private readonly AppDbContext _db;

    public LeaderboardController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var squads = await _db.Squads.AsNoTracking().Include(s => s.Players).ToListAsync();

        var totals = await _db.PlayerPoints.AsNoTracking()
            .GroupBy(p => p.PlayerId)
            .Select(g => new { PlayerId = g.Key, Total = g.Sum(x => x.Points) })
            .ToDictionaryAsync(x => x.PlayerId, x => x.Total);

        // Captain's points count double.
        var rows = squads
            .Select(s => new LeaderboardRow(
                s.TeamName,
                s.Players.Sum(sp => totals.GetValueOrDefault(sp.PlayerId) * (sp.IsCaptain ? 2 : 1))))
            .OrderByDescending(r => r.Points)
            .ToList();

        return View(rows);
    }
}
