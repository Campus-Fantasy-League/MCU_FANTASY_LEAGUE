using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;

    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() => View(new HomeViewModel(
        await _db.Teams.CountAsync(t => t.Players.Any(p => p.IsActive)),
        await _db.Players.CountAsync(p => p.IsActive),
        await _db.Teams.AnyAsync(t => t.ExternalId != null)));

    public IActionResult Error() => View();
}
