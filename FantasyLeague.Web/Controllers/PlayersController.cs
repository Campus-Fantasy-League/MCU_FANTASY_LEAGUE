using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Controllers;

public class PlayersController : Controller
{
    private readonly AppDbContext _db;

    public PlayersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(Position? position, int? teamId)
    {
        var query = _db.Players.AsNoTracking().Include(p => p.Team).Where(p => p.IsActive).AsQueryable();
        if (position.HasValue)
        {
            var pos = position.Value;
            query = query.Where(p => p.Position == pos);
        }
        if (teamId.HasValue)
        {
            var tid = teamId.Value;
            query = query.Where(p => p.TeamId == tid);
        }

        var players = await query.ToListAsync();
        var model = new PlayersViewModel
        {
            Players = players.OrderBy(p => p.Position).ThenBy(p => p.Team!.Name).ThenBy(p => p.Name).ToList(),
            Teams = await _db.Teams.AsNoTracking().Where(t => t.Players.Any(p => p.IsActive))
                .OrderBy(t => t.Name).ToListAsync(),
            Position = position,
            TeamId = teamId,
            Scout = await PlayerScoutService.BuildAsync(_db, players)
        };
        return View(model);
    }
}
