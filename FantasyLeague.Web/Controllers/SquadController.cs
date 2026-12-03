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
            squad?.Players.Where(p => p.IsStarter).Select(p => p.PlayerId).ToList() ?? new List<int>(),
            squad?.Players.Where(p => !p.IsStarter).OrderBy(p => p.BenchOrder).Select(p => p.PlayerId).ToList() ?? new List<int>(),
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

        var starters = form.StartingIds ?? new List<int>();
        var bench = form.BenchIds ?? new List<int>();
        var errors = _validator.ValidateLineup(picks, starters, bench, form.CaptainId, form.ViceCaptainId).ToList();
        if (ids.Count != players.Count)
            errors.Add("One or more selected players are unavailable.");
        if (string.IsNullOrWhiteSpace(form.TeamName))
            errors.Add("Give your team a name.");

        if (errors.Count > 0)
            return View("Index", await BuildModel(form.TeamName, ids, starters, bench, form.CaptainId, form.ViceCaptainId, errors));

        await using var transaction = await _db.Database.BeginTransactionAsync();
        var squad = await _db.Squads.Include(s => s.Players).FirstOrDefaultAsync(s => s.UserId == userId);
        if (squad == null)
        {
            squad = new Squad { UserId = userId };
            _db.Squads.Add(squad);
        }
        var incoming = ids.Except(squad.Players.Select(p => p.PlayerId)).Count();
        var wasExisting = squad.Id != 0;
        squad.TeamName = form.TeamName.Trim();
        squad.Budget = _rules.Budget;
        if (squad.Players.Count > 0)
            _db.SquadPlayers.RemoveRange(squad.Players);
        await _db.SaveChangesAsync();

        var nextWeek = await _db.Gameweeks.Where(g => g.Deadline > DateTime.UtcNow)
            .OrderBy(g => g.Deadline).FirstOrDefaultAsync();
        if (wasExisting && incoming > 0 && nextWeek != null)
        {
            var completed = await _db.SquadGameweekPicks.AsNoTracking()
                .Where(p => p.SquadId == squad.Id)
                .Join(_db.Gameweeks.Where(g => g.Deadline <= DateTime.UtcNow),
                    p => p.GameweekId, g => g.Id, (p, g) => new { g.Id, g.Number })
                .Distinct().OrderBy(g => g.Number).Select(g => g.Id).ToListAsync();
            if (completed.Count > 0)
            {
                var used = await _db.SquadGameweekTransfers.Where(t => t.SquadId == squad.Id)
                    .ToDictionaryAsync(t => t.GameweekId, t => t.TransfersUsed);
                var free = TransferRules.Available(completed, used);
                var state = await _db.SquadGameweekTransfers
                    .FirstOrDefaultAsync(t => t.SquadId == squad.Id && t.GameweekId == nextWeek.Id);
                if (state == null)
                {
                    state = new SquadGameweekTransfer { SquadId = squad.Id, GameweekId = nextWeek.Id };
                    _db.SquadGameweekTransfers.Add(state);
                }
                state.TransfersUsed += incoming;
                state.HitPoints = TransferRules.HitPoints(state.TransfersUsed, free);
            }
        }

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
            IsViceCaptain = id == form.ViceCaptainId,
            IsStarter = starters.Contains(id),
            BenchOrder = bench.IndexOf(id) is var order && order >= 0 ? order : null
        }));
        _db.SquadGameweekPicks.AddRange(openGameweekIds.SelectMany(gameweekId => ids.Select(id => new SquadGameweekPick
        {
            SquadId = squad.Id,
            GameweekId = gameweekId,
            PlayerId = id,
            IsCaptain = id == form.CaptainId,
            IsViceCaptain = id == form.ViceCaptainId,
            IsStarter = starters.Contains(id),
            BenchOrder = bench.IndexOf(id) is var order && order >= 0 ? order : null
        })));
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = "Squad saved!";
        return RedirectToAction(nameof(Index));
    }

    private async Task<SquadViewModel> BuildModel(string teamName, List<int> selected, List<int> starters,
        List<int> bench, int captainId, int viceId, List<string> errors)
    {
        var userId = _users.GetUserId(User)!;
        var existingSquad = await _db.Squads.AsNoTracking().Include(s => s.Players)
            .FirstOrDefaultAsync(s => s.UserId == userId);
        int? freeTransfers = null;
        var transfersUsed = 0;
        var hitPoints = 0;
        if (existingSquad != null)
        {
            var completed = await _db.SquadGameweekPicks.AsNoTracking()
                .Where(p => p.SquadId == existingSquad.Id)
                .Join(_db.Gameweeks.Where(g => g.Deadline <= DateTime.UtcNow),
                    p => p.GameweekId, g => g.Id, (p, g) => new { g.Id, g.Number })
                .Distinct().OrderBy(g => g.Number).Select(g => g.Id).ToListAsync();
            if (completed.Count > 0)
            {
                var states = await _db.SquadGameweekTransfers.AsNoTracking()
                    .Where(t => t.SquadId == existingSquad.Id).ToListAsync();
                freeTransfers = TransferRules.Available(completed,
                    states.ToDictionary(t => t.GameweekId, t => t.TransfersUsed));
                var nextWeekId = await _db.Gameweeks.Where(g => g.Deadline > DateTime.UtcNow)
                    .OrderBy(g => g.Deadline).Select(g => g.Id).FirstOrDefaultAsync();
                var current = states.FirstOrDefault(t => t.GameweekId == nextWeekId);
                transfersUsed = current?.TransfersUsed ?? 0;
                hitPoints = current?.HitPoints ?? 0;
            }
        }
        var players = await _db.Players.AsNoTracking().Include(p => p.Team)
            .Where(p => p.IsActive || selected.Contains(p.Id)).ToListAsync();
        return new SquadViewModel
        {
            TeamName = teamName,
            Players = players.OrderBy(p => p.Position).ThenBy(p => p.Team!.Name).ThenBy(p => p.Name).ToList(),
            Scout = await PlayerScoutService.BuildAsync(_db, players),
            SelectedIds = selected.ToHashSet(),
            OriginalIds = existingSquad?.Players.Select(p => p.PlayerId).ToHashSet() ?? new HashSet<int>(),
            StartingIds = starters.ToHashSet(),
            BenchIds = bench,
            CaptainId = captainId,
            ViceCaptainId = viceId,
            Rules = _rules,
            NextDeadline = await _db.Gameweeks.Where(g => g.Deadline > DateTime.UtcNow)
                .OrderBy(g => g.Deadline).Select(g => (DateTime?)g.Deadline).FirstOrDefaultAsync(),
            Errors = errors,
            FreeTransfers = freeTransfers,
            TransfersUsed = transfersUsed,
            HitPoints = hitPoints
        };
    }
}
