using FantasyLeague.Web.Models;

namespace FantasyLeague.Web.Services;

public record SourceMatchPlayer(string Id, string TeamId, Position Position, bool Started);
public record SourceMatchEvent(string Type, string? PlayerId, string? RelatedPlayerId,
    string? AssistPlayerId, int Minute);

public static class NexligaMatchScoring
{
    // Nexliga publishes match lineups and events, but not the minutes/saves/bonus
    // feed needed for every FPL category. A confirmed starter or incoming
    // substitute gets one appearance point.
    public static Dictionary<string, int> Calculate(IEnumerable<SourceMatchPlayer> players,
        IEnumerable<SourceMatchEvent> events, string homeTeamId, string awayTeamId,
        int homeGoals, int awayGoals)
    {
        var roster = players.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
        var timeline = events.ToList();
        var entered = roster.Values.Where(p => p.Started).ToDictionary(p => p.Id, _ => 0);
        var left = new Dictionary<string, int>();
        foreach (var e in timeline.Where(e => e.Type == "substitution"))
        {
            if (e.PlayerId != null && roster.ContainsKey(e.PlayerId))
                entered.TryAdd(e.PlayerId, e.Minute);
            if (e.RelatedPlayerId != null && entered.ContainsKey(e.RelatedPlayerId))
                left[e.RelatedPlayerId] = e.Minute;
        }
        foreach (var e in timeline.Where(e => e.Type is "goal" or "penalty" or "yellow_card" or "red_card" or "own_goal"))
        {
            if (e.PlayerId != null && roster.ContainsKey(e.PlayerId))
                entered.TryAdd(e.PlayerId, e.Minute);
            if (e.Type is "goal" or "penalty" && e.AssistPlayerId != null &&
                roster.ContainsKey(e.AssistPlayerId))
                entered.TryAdd(e.AssistPlayerId, e.Minute);
        }
        var points = entered.Keys.ToDictionary(id => id, _ => 1);
        foreach (var (id, start) in entered)
        {
            var player = roster[id];
            var conceded = player.TeamId == homeTeamId ? awayGoals :
                player.TeamId == awayTeamId ? homeGoals : int.MaxValue;
            if (conceded == 0 && player.Position is Position.Goalkeeper or Position.Defender &&
                left.GetValueOrDefault(id, 90) - start >= 60)
                points[id] += 4;
        }
        foreach (var e in timeline)
        {
            if (e.PlayerId == null || !points.ContainsKey(e.PlayerId)) continue;
            points[e.PlayerId] += e.Type switch
            {
                "goal" or "penalty" => ScoringRules.PointsFor(roster[e.PlayerId].Position, EventType.Goal),
                "yellow_card" => -1,
                "red_card" => -3,
                "own_goal" => -2,
                _ => 0
            };
            if (e.Type is "goal" or "penalty" && e.AssistPlayerId != null &&
                points.ContainsKey(e.AssistPlayerId))
                points[e.AssistPlayerId] += 3;
        }
        return points;
    }
}
