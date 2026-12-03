using FantasyLeague.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Data;

public static class GameweekSnapshotBackfill
{
    // Existing databases have no historical picks. Preserve their current leaderboard
    // as a one-time baseline; later saves cannot rewrite those closed gameweeks.
    public static async Task RunAsync(AppDbContext db)
    {
        var gameweekIds = await db.Gameweeks.AsNoTracking().Select(g => g.Id).ToListAsync();
        if (gameweekIds.Count == 0) return;

        var squads = await db.Squads.AsNoTracking().Include(s => s.Players).ToListAsync();
        var existing = (await db.SquadGameweekPicks.AsNoTracking()
            .Where(p => gameweekIds.Contains(p.GameweekId))
            .Select(p => new { p.SquadId, p.GameweekId }).Distinct().ToListAsync())
            .Select(p => (p.SquadId, p.GameweekId)).ToHashSet();

        foreach (var squad in squads.Where(s => s.Players.Count > 0))
            foreach (var gameweekId in gameweekIds)
                if (!existing.Contains((squad.Id, gameweekId)))
                    db.SquadGameweekPicks.AddRange(squad.Players.Select(p => new SquadGameweekPick
                    {
                        SquadId = squad.Id,
                        GameweekId = gameweekId,
                        PlayerId = p.PlayerId,
                        IsCaptain = p.IsCaptain,
                        IsViceCaptain = p.IsViceCaptain
                    }));

        await db.SaveChangesAsync();
    }
}
