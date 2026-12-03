using System.Net.Http.Json;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using FantasyLeague.Web.Data;
using FantasyLeague.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FantasyLeague.Web.Services;

public static class NexligaPlayerRules
{
    public static Position MapPosition(string sourcePosition) => sourcePosition switch
    {
        "Goalkeeper" => Position.Goalkeeper,
        "Centre Back" or "Left Back" or "Right Back" => Position.Defender,
        "Defensive Midfielder" or "Central Midfielder" or "Attacking Midfielder" or
            "Left Winger" or "Right Winger" => Position.Midfielder,
        "Striker" or "Second Striker" or "Centre Forward" or "Center Forward" or "CF" => Position.Forward,
        _ => throw new InvalidOperationException($"Unmapped Nexliga position: {sourcePosition}")
    };

    public static decimal InitialPrice(Position position, NexligaPlayerStats stats)
    {
        var basePrice = position switch
        {
            Position.Goalkeeper => 4.5m,
            Position.Defender => 5m,
            Position.Midfielder => 6m,
            Position.Forward => 7m,
            _ => throw new ArgumentOutOfRangeException(nameof(position))
        };
        var points = stats.Appearances + stats.Goals * ScoringRules.PointsFor(position, EventType.Goal)
            + stats.Assists * 3 + stats.CleanSheets * ScoringRules.PointsFor(position, EventType.CleanSheet)
            - stats.YellowCards - stats.RedCards * 3;
        var smoothedForm = (decimal)points / (Math.Max(0, stats.Appearances) + 3);
        var premium = smoothedForm switch
        {
            >= 4m => 2m,
            >= 3m => 1.5m,
            >= 2m => 1m,
            >= 1m => 0.5m,
            _ => 0m
        };
        return basePrice + premium;
    }

    public static string TeamColor(string? sourceColor) =>
        sourceColor is { Length: 7 } && sourceColor[0] == '#' &&
        sourceColor[1..].All(Uri.IsHexDigit)
            ? sourceColor.ToLowerInvariant()
            : "#28c7be";
}

public sealed class NexligaPlayerStats
{
    public int Goals { get; set; }
    public int Assists { get; set; }
    public int YellowCards { get; set; }
    public int RedCards { get; set; }
    public int Appearances { get; set; }
    public int CleanSheets { get; set; }
}

public record NexligaImportResult(int Teams, int Players);

public sealed class NexligaImporter
{
    public const string SourceUrl = "https://nexliga.onrender.com/api/leagues/mcu-allstar-league";

    private readonly HttpClient _http;
    private readonly AppDbContext _db;

    public NexligaImporter(HttpClient http, AppDbContext db)
    {
        _http = http;
        _db = db;
    }

    public async Task<NexligaImportResult> SyncAsync(CancellationToken cancellationToken = default)
    {
        var response = await _http.GetFromJsonAsync<NexligaResponse>(SourceUrl, cancellationToken);
        return await ApplyAsync(response, cancellationToken);
    }

    public async Task<NexligaImportResult> SyncFromJsonAsync(Stream json, CancellationToken cancellationToken = default)
    {
        var response = await JsonSerializer.DeserializeAsync<NexligaResponse>(json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web), cancellationToken);
        return await ApplyAsync(response, cancellationToken);
    }

    private async Task<NexligaImportResult> ApplyAsync(NexligaResponse? response, CancellationToken cancellationToken)
    {
        var sourceTeams = response?.League?.Teams
            ?? throw new InvalidOperationException("Nexliga returned no league teams.");
        if (sourceTeams.Count == 0 || sourceTeams.Any(t => string.IsNullOrWhiteSpace(t.Id)))
            throw new InvalidOperationException("Nexliga returned an empty or invalid team list.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        var existingGameweeks = await _db.Gameweeks.ToDictionaryAsync(g => g.Number, cancellationToken);
        var datedWeeks = response!.League!.Matches
            .Select(m => new { m.Matchweek, Kickoff = m.ParsedKickoff })
            .Where(m => m.Matchweek > 0 && m.Kickoff.HasValue)
            .GroupBy(m => m.Matchweek)
            .Select(g => new { Number = g.Key, Deadline = g.Min(m => m.Kickoff!.Value.UtcDateTime).AddMinutes(-90) });
        foreach (var week in datedWeeks)
        {
            if (!existingGameweeks.TryGetValue(week.Number, out var gameweek))
                _db.Gameweeks.Add(new Gameweek { Number = week.Number, Deadline = week.Deadline });
            else if (gameweek.Deadline > DateTime.UtcNow)
                gameweek.Deadline = week.Deadline;
        }
        var existingTeams = await _db.Teams.Where(t => t.ExternalId != null)
            .ToDictionaryAsync(t => t.ExternalId!, cancellationToken);
        foreach (var source in sourceTeams)
        {
            if (!existingTeams.TryGetValue(source.Id, out var team))
            {
                team = new Team { ExternalId = source.Id };
                _db.Teams.Add(team);
                existingTeams.Add(source.Id, team);
            }
            team.Name = source.Name;
            team.ShortName = source.ShortName;
            team.Color = NexligaPlayerRules.TeamColor(source.Color);
        }
        await _db.SaveChangesAsync(cancellationToken);

        var existingFixtures = await _db.LeagueFixtures.ToDictionaryAsync(f => f.ExternalId, cancellationToken);
        foreach (var source in response.League.Matches.Where(m => !string.IsNullOrWhiteSpace(m.Id) &&
                     existingTeams.ContainsKey(m.HomeTeamId) && existingTeams.ContainsKey(m.AwayTeamId)))
        {
            if (!existingFixtures.TryGetValue(source.Id, out var fixture))
            {
                fixture = new LeagueFixture { ExternalId = source.Id };
                _db.LeagueFixtures.Add(fixture);
                existingFixtures.Add(source.Id, fixture);
            }
            fixture.Matchweek = source.Matchweek;
            fixture.HomeTeamId = existingTeams[source.HomeTeamId].Id;
            fixture.AwayTeamId = existingTeams[source.AwayTeamId].Id;
            fixture.KickoffAt = source.ParsedKickoff?.UtcDateTime;
            fixture.Status = source.Status;
        }
        await _db.SaveChangesAsync(cancellationToken);

        var existingPlayers = await _db.Players.Where(p => p.ExternalId != null)
            .ToDictionaryAsync(p => p.ExternalId!, cancellationToken);
        var seenIds = new HashSet<string>();
        foreach (var sourceTeam in sourceTeams)
        {
            var team = existingTeams[sourceTeam.Id];
            foreach (var source in sourceTeam.Players)
            {
                if (string.IsNullOrWhiteSpace(source.Id) || string.IsNullOrWhiteSpace(source.Name) ||
                    !seenIds.Add(source.Id))
                    throw new InvalidOperationException("Nexliga returned a missing or duplicate player identity.");

                var position = NexligaPlayerRules.MapPosition(source.Position);
                if (!existingPlayers.TryGetValue(source.Id, out var player))
                {
                    player = new Player
                    {
                        ExternalId = source.Id,
                        Price = NexligaPlayerRules.InitialPrice(position, source.Stats ?? new NexligaPlayerStats())
                    };
                    _db.Players.Add(player);
                    existingPlayers.Add(source.Id, player);
                }
                player.Name = source.Name;
                player.TeamId = team.Id;
                player.Position = position;
                player.SourcePosition = source.Position;
                player.ShirtNumber = source.ShirtNumber;
                player.IsActive = true;
                // An existing fantasy price stays fixed when source statistics change.
            }
        }
        foreach (var player in existingPlayers.Values.Where(p => !seenIds.Contains(p.ExternalId!)))
            player.IsActive = false;
        var demoPlayers = await _db.Players.Include(p => p.Team)
            .Where(p => p.ExternalId == null).ToListAsync(cancellationToken);
        foreach (var player in demoPlayers.Where(p => p.Team != null && DevSeed.DemoTeamNames.Contains(p.Team.Name)))
            player.IsActive = false;

        await _db.SaveChangesAsync(cancellationToken);
        var gameweeks = await _db.Gameweeks.ToDictionaryAsync(g => g.Number, cancellationToken);
        var sourceWeekIds = response.League.Matches.Where(m => m.Status == "played")
            .Select(m => m.Matchweek).Where(gameweeks.ContainsKey)
            .Select(number => gameweeks[number].Id).Distinct().ToList();
        var sourcePlayerIds = existingPlayers.Values.Select(p => p.Id).ToList();
        var priorPoints = await _db.PlayerPoints
            .Where(p => sourceWeekIds.Contains(p.GameweekId) && sourcePlayerIds.Contains(p.PlayerId))
            .ToListAsync(cancellationToken);
        _db.PlayerPoints.RemoveRange(priorPoints);
        var scored = new Dictionary<(int GameweekId, int PlayerId), int>();
        foreach (var match in response.League.Matches.Where(m => m.Status == "played" &&
                     m.HomeScore.HasValue && m.AwayScore.HasValue && gameweeks.ContainsKey(m.Matchweek)))
        {
            var participants = match.Squads.SelectMany(squad =>
                squad.Value.Starting.Select(p => (Id: p.Id, Team: squad.Key, Started: true))
                    .Concat(squad.Value.Bench.Select(p => (Id: p.Id, Team: squad.Key, Started: false))))
                .Where(p => existingPlayers.ContainsKey(p.Id))
                .Select(p => new SourceMatchPlayer(p.Id, p.Team, existingPlayers[p.Id].Position, p.Started));
            var events = match.Goals.Select(e => new SourceMatchEvent(e.EventType, e.PlayerId,
                e.RelatedPlayerId, e.AssistPlayerId, e.Minute));
            var matchPoints = NexligaMatchScoring.Calculate(participants, events,
                match.HomeTeamId, match.AwayTeamId,
                match.HomeScore.GetValueOrDefault(), match.AwayScore.GetValueOrDefault());
            foreach (var (externalId, score) in matchPoints)
            {
                var key = (gameweeks[match.Matchweek].Id, existingPlayers[externalId].Id);
                scored[key] = scored.GetValueOrDefault(key) + score;
            }
        }
        await _db.SaveChangesAsync(cancellationToken);
        _db.PlayerPoints.AddRange(scored.Select(p => new PlayerPoints
        {
            GameweekId = p.Key.GameweekId, PlayerId = p.Key.PlayerId, Points = p.Value
        }));
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new NexligaImportResult(sourceTeams.Count, seenIds.Count);
    }

    private sealed class NexligaResponse
    {
        public NexligaLeague? League { get; set; }
    }

    private sealed class NexligaLeague
    {
        public List<NexligaTeam> Teams { get; set; } = new();
        public List<NexligaMatch> Matches { get; set; } = new();
    }

    private sealed class NexligaMatch
    {
        public string Id { get; set; } = string.Empty;
        public int Matchweek { get; set; }
        public string Status { get; set; } = string.Empty;
        [JsonPropertyName("home_team_id")]
        public string HomeTeamId { get; set; } = string.Empty;
        [JsonPropertyName("away_team_id")]
        public string AwayTeamId { get; set; } = string.Empty;
        [JsonPropertyName("home_score")]
        public int? HomeScore { get; set; }
        [JsonPropertyName("away_score")]
        public int? AwayScore { get; set; }
        public List<NexligaEvent> Goals { get; set; } = new();
        public Dictionary<string, NexligaSquad> Squads { get; set; } = new();
        [JsonPropertyName("kickoff_at")]
        public string? KickoffAt { get; set; }
        [JsonIgnore]
        public DateTimeOffset? ParsedKickoff => DateTimeOffset.TryParse(KickoffAt,
            CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var result) ? result : null;
    }

    private sealed class NexligaSquad
    {
        public List<NexligaMatchPlayer> Starting { get; set; } = new();
        public List<NexligaMatchPlayer> Bench { get; set; } = new();
    }

    private sealed class NexligaMatchPlayer
    {
        public string Id { get; set; } = string.Empty;
    }

    private sealed class NexligaEvent
    {
        [JsonPropertyName("event_type")]
        public string EventType { get; set; } = string.Empty;
        [JsonPropertyName("player_id")]
        public string? PlayerId { get; set; }
        [JsonPropertyName("related_player_id")]
        public string? RelatedPlayerId { get; set; }
        [JsonPropertyName("assist_player_id")]
        public string? AssistPlayerId { get; set; }
        public int Minute { get; set; }
    }

    private sealed class NexligaTeam
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        [JsonPropertyName("short_name")]
        public string ShortName { get; set; } = string.Empty;
        public string? Color { get; set; }
        public List<NexligaPlayer> Players { get; set; } = new();
    }

    private sealed class NexligaPlayer
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        [JsonPropertyName("shirt_number")]
        public int? ShirtNumber { get; set; }
        public NexligaPlayerStats? Stats { get; set; }
    }
}
