using FantasyLeague.Web.Models;

namespace FantasyLeague.Web.Services;

public static class LeaderboardScoring
{
    public static int Total(
        IEnumerable<SquadGameweekPick> picks,
        IReadOnlyDictionary<(int GameweekId, int PlayerId), int> points) =>
        picks.Sum(p => points.GetValueOrDefault((p.GameweekId, p.PlayerId)) * (p.IsCaptain ? 2 : 1));
}
