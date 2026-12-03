using FantasyLeague.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Data;

public static class GameweekSnapshotBackfill
{
    // Existing databases have no historical picks. Preserve their current leaderboard
    // as a one-time baseline; later saves cannot rewrite those closed gameweeks.
    public static async Task RunAsync(AppDbContext db)
    {
        var gameweeks = await db.Gameweeks.AsNoTracking().ToListAsync();
        var gameweekIds = gameweeks.Select(g => g.Id).ToList();
        if (gameweekIds.Count == 0) return;

        var squads = await db.Squads.AsNoTracking().Include(s => s.Players).ThenInclude(p => p.Player).ToListAsync();
        var existing = (await db.SquadGameweekPicks.AsNoTracking()
            .Where(p => gameweekIds.Contains(p.GameweekId))
            .Select(p => new { p.SquadId, p.GameweekId }).Distinct().ToListAsync())
            .Select(p => (p.SquadId, p.GameweekId)).ToHashSet();
        var squadsWithSnapshots = existing.Select(p => p.SquadId).ToHashSet();

        foreach (var squad in squads.Where(s => s.Players.Count > 0 && !squadsWithSnapshots.Contains(s.Id)))
        {
            var starters = squad.Players.GroupBy(p => p.Player!.Position)
                .SelectMany(g => g.OrderBy(p => p.PlayerId).Take(g.Key switch
                {
                    Position.Goalkeeper => 1, Position.Defender => 3,
                    Position.Midfielder => 4, Position.Forward => 3, _ => 0
                })).Select(p => p.PlayerId).ToHashSet();
            var bench = squad.Players.Where(p => !starters.Contains(p.PlayerId))
                .OrderBy(p => p.Player!.Position == Position.Goalkeeper ? 0 : 1)
                .ThenBy(p => p.PlayerId).Select(p => p.PlayerId).ToList();
            foreach (var gameweekId in gameweekIds)
                if (!existing.Contains((squad.Id, gameweekId)))
                    db.SquadGameweekPicks.AddRange(squad.Players.Select(p => new SquadGameweekPick
                    {
                        SquadId = squad.Id,
                        GameweekId = gameweekId,
                        PlayerId = p.PlayerId,
                        IsCaptain = p.IsCaptain,
                        IsViceCaptain = p.IsViceCaptain,
                        IsStarter = starters.Contains(p.PlayerId),
                        BenchOrder = bench.IndexOf(p.PlayerId) is var order && order >= 0 ? order : null
                    }));
        }
        // Fixtures scheduled after a manager joined inherit the most recently
        // saved lineup. Never create a new snapshot for an already closed week.
        var futureIds = gameweeks.Where(g => g.Deadline > DateTime.UtcNow)
            .Select(g => g.Id).ToList();
        foreach (var squad in squads.Where(s => s.Players.Count == 15 && squadsWithSnapshots.Contains(s.Id)))
            foreach (var gameweekId in futureIds.Where(id => !existing.Contains((squad.Id, id))))
                db.SquadGameweekPicks.AddRange(squad.Players.Select(p => new SquadGameweekPick
                {
                    SquadId = squad.Id,
                    GameweekId = gameweekId,
                    PlayerId = p.PlayerId,
                    IsCaptain = p.IsCaptain,
                    IsViceCaptain = p.IsViceCaptain,
                    IsStarter = p.IsStarter,
                    BenchOrder = p.BenchOrder
                }));

        // Upgrade snapshots written before starting XIs existed, without changing
        // snapshots that a manager has already configured under the new rules.
        var oldPicks = await db.SquadGameweekPicks
            .Where(p => !p.IsStarter && p.BenchOrder == null).ToListAsync();
        var playerPositions = await db.Players.AsNoTracking()
            .ToDictionaryAsync(p => p.Id, p => p.Position);
        foreach (var group in oldPicks.GroupBy(p => (p.SquadId, p.GameweekId))
                     .Where(g => g.Count() == 15))
        {
            var starterIds = group.GroupBy(p => playerPositions.GetValueOrDefault(p.PlayerId))
                .SelectMany(g => g.OrderBy(p => p.PlayerId).Take(g.Key switch
                {
                    Position.Goalkeeper => 1, Position.Defender => 3,
                    Position.Midfielder => 4, Position.Forward => 3, _ => 0
                })).Select(p => p.PlayerId).ToHashSet();
            var benchIds = group.Where(p => !starterIds.Contains(p.PlayerId))
                .OrderBy(p => playerPositions.GetValueOrDefault(p.PlayerId) == Position.Goalkeeper ? 0 : 1)
                .ThenBy(p => p.PlayerId).Select(p => p.PlayerId).ToList();
            foreach (var pick in group)
            {
                pick.IsStarter = starterIds.Contains(pick.PlayerId);
                pick.BenchOrder = benchIds.IndexOf(pick.PlayerId) is var order && order >= 0 ? order : null;
            }
        }
        var oldSquadPicks = await db.SquadPlayers
            .Where(p => !p.IsStarter && p.BenchOrder == null).ToListAsync();
        foreach (var group in oldSquadPicks.GroupBy(p => p.SquadId).Where(g => g.Count() == 15))
        {
            var starterIds = group.GroupBy(p => playerPositions.GetValueOrDefault(p.PlayerId))
                .SelectMany(g => g.OrderBy(p => p.PlayerId).Take(g.Key switch
                {
                    Position.Goalkeeper => 1, Position.Defender => 3,
                    Position.Midfielder => 4, Position.Forward => 3, _ => 0
                })).Select(p => p.PlayerId).ToHashSet();
            var benchIds = group.Where(p => !starterIds.Contains(p.PlayerId))
                .OrderBy(p => playerPositions.GetValueOrDefault(p.PlayerId) == Position.Goalkeeper ? 0 : 1)
                .ThenBy(p => p.PlayerId).Select(p => p.PlayerId).ToList();
            foreach (var pick in group)
            {
                pick.IsStarter = starterIds.Contains(pick.PlayerId);
                pick.BenchOrder = benchIds.IndexOf(pick.PlayerId) is var order && order >= 0 ? order : null;
            }
        }

        await db.SaveChangesAsync();
    }
}
