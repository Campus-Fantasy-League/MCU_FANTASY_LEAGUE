using FantasyLeague.Web.Models;

namespace FantasyLeague.Web.Services;

public record SquadRules(
    decimal Budget = 100m,
    int SquadSize = 15,
    int MaxPerTeam = 3,
    int Goalkeepers = 2,
    int Defenders = 5,
    int Midfielders = 5,
    int Forwards = 3);

public record SquadPick(int PlayerId, int TeamId, Position Position, decimal Price);

public class SquadValidator
{
    private readonly SquadRules _rules;

    public SquadValidator(SquadRules rules) => _rules = rules;

    /// <returns>Human-readable errors. An empty list means the squad is valid.</returns>
    public IReadOnlyList<string> Validate(IReadOnlyCollection<SquadPick> picks, int captainId, int viceCaptainId)
    {
        var errors = new List<string>();

        if (picks.Count != _rules.SquadSize)
            errors.Add($"Squad must have exactly {_rules.SquadSize} players (you picked {picks.Count}).");

        if (picks.Select(p => p.PlayerId).Distinct().Count() != picks.Count)
            errors.Add("Squad contains duplicate players.");

        var total = picks.Sum(p => p.Price);
        if (total > _rules.Budget)
            errors.Add($"Squad costs {total}m, which is over the {_rules.Budget}m budget.");

        foreach (var group in picks.GroupBy(p => p.TeamId).Where(g => g.Count() > _rules.MaxPerTeam))
            errors.Add($"Too many players from one team (max {_rules.MaxPerTeam}).");

        CheckPosition(picks, Position.Goalkeeper, _rules.Goalkeepers, errors);
        CheckPosition(picks, Position.Defender, _rules.Defenders, errors);
        CheckPosition(picks, Position.Midfielder, _rules.Midfielders, errors);
        CheckPosition(picks, Position.Forward, _rules.Forwards, errors);

        if (picks.All(p => p.PlayerId != captainId))
            errors.Add("Captain must be in the squad.");
        if (picks.All(p => p.PlayerId != viceCaptainId))
            errors.Add("Vice-captain must be in the squad.");
        if (captainId == viceCaptainId)
            errors.Add("Captain and vice-captain must be different players.");

        return errors;
    }

    public IReadOnlyList<string> ValidateLineup(IReadOnlyCollection<SquadPick> picks,
        IReadOnlyList<int> startingIds, IReadOnlyList<int> benchIds, int captainId, int viceCaptainId)
    {
        var errors = Validate(picks, captainId, viceCaptainId).ToList();
        var byId = picks.GroupBy(p => p.PlayerId).ToDictionary(g => g.Key, g => g.First());
        var starters = startingIds.Where(byId.ContainsKey).Select(id => byId[id]).ToList();
        if (startingIds.Count != 11 || startingIds.Distinct().Count() != 11 || starters.Count != 11)
            errors.Add("Choose exactly 11 distinct starters from your squad.");
        if (benchIds.Count != 4 || benchIds.Distinct().Count() != 4 ||
            benchIds.Any(id => !byId.ContainsKey(id)) || benchIds.Intersect(startingIds).Any() ||
            startingIds.Concat(benchIds).Distinct().Count() != _rules.SquadSize)
            errors.Add("Choose four distinct substitutes from your squad, without repeating starters.");
        if (starters.Count == 11)
        {
            var counts = starters.GroupBy(p => p.Position).ToDictionary(g => g.Key, g => g.Count());
            if (counts.GetValueOrDefault(Position.Goalkeeper) != 1 ||
                counts.GetValueOrDefault(Position.Defender) < 3 ||
                counts.GetValueOrDefault(Position.Midfielder) < 2 ||
                counts.GetValueOrDefault(Position.Forward) < 1)
                errors.Add("Starting XI needs 1 goalkeeper, at least 3 defenders, 2 midfielders and 1 forward.");
        }
        if (benchIds.Count == 4 && byId.ContainsKey(benchIds[0]) &&
            byId[benchIds[0]].Position != Position.Goalkeeper)
            errors.Add("The first substitute slot is reserved for a goalkeeper.");
        if (benchIds.Skip(1).Any(id => byId.TryGetValue(id, out var p) && p.Position == Position.Goalkeeper))
            errors.Add("Outfield substitute slots cannot hold a goalkeeper.");
        if (!startingIds.Contains(captainId) || !startingIds.Contains(viceCaptainId))
            errors.Add("Captain and vice-captain must both start.");
        return errors;
    }

    private static void CheckPosition(IEnumerable<SquadPick> picks, Position position, int required, List<string> errors)
    {
        var count = picks.Count(p => p.Position == position);
        if (count != required)
            errors.Add($"Squad needs {required} {position} players (you picked {count}).");
    }
}
