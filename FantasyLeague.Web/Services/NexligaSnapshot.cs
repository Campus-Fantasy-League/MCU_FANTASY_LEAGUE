using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace FantasyLeague.Web.Services;

public sealed class NexligaSnapshot
{
    public const string LeagueUrl = "https://nexliga.onrender.com/leagues/mcu-allstar-league";
    private const string FeedUrl = NexligaImporter.SourceUrl;
    private const string ScrapeUrl = "https://api.context.dev/v1/web/scrape";

    private readonly HttpClient _http;

    public NexligaSnapshot(HttpClient http) => _http = http;

    public async Task SaveAsync(string apiKey, string outputDirectory, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("CONTEXT_DEV_API_KEY is missing. Set it with dotnet user-secrets or an environment variable.");

        using var request = new HttpRequestMessage(HttpMethod.Post, ScrapeUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(new
        {
            url = LeagueUrl,
            formats = new { markdown = true, html = true },
            timeoutOpts = new { milliseconds = 30000, behavior = "fail" }
        }), Encoding.UTF8, "application/json");

        using var scrapeResponse = await _http.SendAsync(request, cancellationToken);
        if (!scrapeResponse.IsSuccessStatusCode)
            throw new InvalidOperationException($"Context.dev scrape failed (HTTP {(int)scrapeResponse.StatusCode}).");

        await using var scrapeStream = await scrapeResponse.Content.ReadAsStreamAsync(cancellationToken);
        using var scrape = await JsonDocument.ParseAsync(scrapeStream, cancellationToken: cancellationToken);
        var root = scrape.RootElement;
        var markdown = ReadOutput(root, "markdown");
        var html = ReadOutput(root, "html");

        using var feedResponse = await _http.GetAsync(FeedUrl, cancellationToken);
        if (!feedResponse.IsSuccessStatusCode)
            throw new InvalidOperationException($"Nexliga feed failed (HTTP {(int)feedResponse.StatusCode}).");
        var feed = await feedResponse.Content.ReadAsStringAsync(cancellationToken);
        using var feedJson = JsonDocument.Parse(feed);
        if (!feedJson.RootElement.TryGetProperty("league", out var league) ||
            !league.TryGetProperty("teams", out _) || !league.TryGetProperty("matches", out _))
            throw new InvalidOperationException("Nexliga feed has an unexpected shape.");

        Directory.CreateDirectory(outputDirectory);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "league.md"), markdown, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "league.html"), html, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "league.json"), feed, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(outputDirectory, "snapshot.json"),
            JsonSerializer.Serialize(new { source = LeagueUrl, capturedAtUtc = DateTimeOffset.UtcNow,
                contextRequestId = root.TryGetProperty("request_id", out var id) ? id.GetString() : null },
                new JsonSerializerOptions { WriteIndented = true }), cancellationToken);
    }

    private static string ReadOutput(JsonElement response, string name)
    {
        if (!response.TryGetProperty(name, out var output) ||
            !output.TryGetProperty("success", out var success) || success.ValueKind != JsonValueKind.True ||
            !output.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(data.GetString()))
            throw new InvalidOperationException($"Context.dev returned no usable {name} output.");
        return data.GetString()!;
    }
}
