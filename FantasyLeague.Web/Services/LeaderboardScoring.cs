using FantasyLeague.Web.Models;

namespace FantasyLeague.Web.Services;

public static class LeaderboardScoring
{
    public static int Total(
        IEnumerable<SquadGameweekPick> picks,
        IReadOnlyDictionary<(int GameweekId, int PlayerId), int> points,
        IReadOnlyDictionary<int, Position> positions,
        IReadOnlySet<int>? finalizedGameweekIds = null) =>
        picks.GroupBy(p => p.GameweekId).Sum(week => ScoreWeek(week.ToList(), points, positions,
            finalizedGameweekIds == null || finalizedGameweekIds.Contains(week.Key)));

    // A points row means the player appeared, including a zero-point appearance.
    private static int ScoreWeek(List<SquadGameweekPick> picks,
        IReadOnlyDictionary<(int GameweekId, int PlayerId), int> points,
        IReadOnlyDictionary<int, Position> positions, bool isFinal)
    {
        var weekId = picks[0].GameweekId;
        bool Appeared(int id) => points.ContainsKey((weekId, id));
        int Score(int id) => points.GetValueOrDefault((weekId, id));
        var starters = picks.Where(p => p.IsStarter).ToList();
        var active = starters.Where(p => Appeared(p.PlayerId)).ToList();
        var bench = picks.Where(p => !p.IsStarter).OrderBy(p => p.BenchOrder).ToList();
        var missing = starters.Where(p => !Appeared(p.PlayerId)).ToList();

        foreach (var absent in isFinal ? missing : [])
        {
            var absentPosition = positions.GetValueOrDefault(absent.PlayerId);
            var reserve = bench.FirstOrDefault(p => Appeared(p.PlayerId) &&
                (absentPosition == Position.Goalkeeper
                    ? positions.GetValueOrDefault(p.PlayerId) == Position.Goalkeeper
                    : positions.GetValueOrDefault(p.PlayerId) != Position.Goalkeeper &&
                      ValidFormation(starters.Where(s => s != absent).Concat(new[] { p }), positions)));
            if (reserve == null) continue;
            starters.Remove(absent);
            starters.Add(reserve);
            active.Add(reserve);
            bench.Remove(reserve);
        }

        var total = active.Sum(p => Score(p.PlayerId));
        var captain = picks.FirstOrDefault(p => p.IsCaptain);
        var vice = picks.FirstOrDefault(p => p.IsViceCaptain);
        if (captain != null && active.Contains(captain)) total += Score(captain.PlayerId);
        else if (isFinal && vice != null && active.Contains(vice)) total += Score(vice.PlayerId);
        return total;
    }

    private static bool ValidFormation(IEnumerable<SquadGameweekPick> lineup,
        IReadOnlyDictionary<int, Position> positions)
    {
        var counts = lineup.GroupBy(p => positions.GetValueOrDefault(p.PlayerId))
            .ToDictionary(g => g.Key, g => g.Count());
        return counts.GetValueOrDefault(Position.Goalkeeper) == 1 &&
            counts.GetValueOrDefault(Position.Defender) >= 3 &&
            counts.GetValueOrDefault(Position.Midfielder) >= 2 &&
            counts.GetValueOrDefault(Position.Forward) >= 1;
    }
}
