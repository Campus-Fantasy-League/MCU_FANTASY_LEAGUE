using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using FantasyLeague.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Controllers;

[Authorize]
public class SquadController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<IdentityUser> _users;
    private readonly SquadValidator _validator;
    private readonly SquadRules _rules;

    public SquadController(AppDbContext db, UserManager<IdentityUser> users, SquadValidator validator, SquadRules rules)
    {
        _db = db;
        _users = users;
        _validator = validator;
        _rules = rules;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _users.GetUserId(User)!;
        var squad = await _db.Squads.AsNoTracking().Include(s => s.Players).FirstOrDefaultAsync(s => s.UserId == userId);

        var model = await BuildModel(
            squad?.TeamName ?? string.Empty,
            squad?.Players.Select(p => p.PlayerId).ToList() ?? new List<int>(),
            squad?.Players.FirstOrDefault(p => p.IsCaptain)?.PlayerId ?? 0,
            squad?.Players.FirstOrDefault(p => p.IsViceCaptain)?.PlayerId ?? 0,
            new List<string>());
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(SquadForm form)
    {
        var userId = _users.GetUserId(User)!;
        var ids = form.PlayerIds?.Distinct().ToList() ?? new List<int>();

        var players = await _db.Players.AsNoTracking().Where(p => p.IsActive && ids.Contains(p.Id)).ToListAsync();
        var picks = players.Select(p => new SquadPick(p.Id, p.TeamId, p.Position, p.Price)).ToList();

        var errors = _validator.Validate(picks, form.CaptainId, form.ViceCaptainId).ToList();
        if (ids.Count != players.Count)
            errors.Add("One or more selected players are unavailable.");
        if (string.IsNullOrWhiteSpace(form.TeamName))
            errors.Add("Give your team a name.");

        if (errors.Count > 0)
            return View("Index", await BuildModel(form.TeamName, ids, form.CaptainId, form.ViceCaptainId, errors));

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var squad = await _db.Squads.Include(s => s.Players).FirstOrDefaultAsync(s => s.UserId == userId);
        if (squad == null)
        {
            squad = new Squad { UserId = userId };
            _db.Squads.Add(squad);
        }
        squad.TeamName = form.TeamName.Trim();
        squad.Budget = _rules.Budget;
        if (squad.Players.Count > 0)
            _db.SquadPlayers.RemoveRange(squad.Players);
        await _db.SaveChangesAsync();

        var openGameweekIds = await _db.Gameweeks
            .Where(g => g.Deadline > DateTime.UtcNow)
            .Select(g => g.Id).ToListAsync();
        var previousPicks = await _db.SquadGameweekPicks
            .Where(p => p.SquadId == squad.Id && openGameweekIds.Contains(p.GameweekId))
            .ToListAsync();
        _db.SquadGameweekPicks.RemoveRange(previousPicks);
        await _db.SaveChangesAsync();

        _db.SquadPlayers.AddRange(ids.Select(id => new SquadPlayer
        {
            SquadId = squad.Id,
            PlayerId = id,
            IsCaptain = id == form.CaptainId,
            IsViceCaptain = id == form.ViceCaptainId
        }));
        _db.SquadGameweekPicks.AddRange(openGameweekIds.SelectMany(gameweekId => ids.Select(id => new SquadGameweekPick
        {
            SquadId = squad.Id,
            GameweekId = gameweekId,
            PlayerId = id,
            IsCaptain = id == form.CaptainId,
            IsViceCaptain = id == form.ViceCaptainId
        })));
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "Squad saved!";
        return RedirectToAction(nameof(Index));
    }

    private async Task<SquadViewModel> BuildModel(string teamName, List<int> selected, int captainId, int viceId, List<string> errors)
    {
        var players = await _db.Players.AsNoTracking().Include(p => p.Team)
            .Where(p => p.IsActive || selected.Contains(p.Id)).ToListAsync();
        return new SquadViewModel
        {
            TeamName = teamName,
            Players = players.OrderBy(p => p.Position).ThenBy(p => p.Team!.Name).ThenBy(p => p.Name).ToList(),
            SelectedIds = selected.ToHashSet(),
            CaptainId = captainId,
            ViceCaptainId = viceId,
            Rules = _rules,
            NextDeadline = await _db.Gameweeks.Where(g => g.Deadline > DateTime.UtcNow)
                .OrderBy(g => g.Deadline).Select(g => (DateTime?)g.Deadline).FirstOrDefaultAsync(),
            Errors = errors
        };
    }
}
