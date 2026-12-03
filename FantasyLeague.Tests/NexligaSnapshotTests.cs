using System.Net;
using System.Text;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Tests;

public sealed class NexligaSnapshotTests
{
    [Fact]
    public async Task SavesPageAndCompleteFeed()
    {
        var output = Path.Combine(Path.GetTempPath(), $"nexliga-snapshot-{Guid.NewGuid():N}");
        try
        {
            using var http = new HttpClient(new StubHandler(request =>
            {
                if (request.RequestUri!.Host == "api.context.dev")
                {
                    Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
                    Assert.Equal("test-key", request.Headers.Authorization?.Parameter);
                    return Json("""{"markdown":{"success":true,"data":"# League"},"html":{"success":true,"data":"<h1>League</h1>"},"request_id":"abc"}""");
                }
                return Json("""{"league":{"teams":[],"matches":[],"standings":[]}}""");
            }));

            await new NexligaSnapshot(http).SaveAsync("test-key", output);

            Assert.Equal("# League", await File.ReadAllTextAsync(Path.Combine(output, "league.md")));
            Assert.Contains("standings", await File.ReadAllTextAsync(Path.Combine(output, "league.json")));
            Assert.Contains("abc", await File.ReadAllTextAsync(Path.Combine(output, "snapshot.json")));
        }
        finally { if (Directory.Exists(output)) Directory.Delete(output, true); }
    }

    [Fact]
    public async Task RefusesIncompleteScrapeWithoutWritingSnapshot()
    {
        var output = Path.Combine(Path.GetTempPath(), $"nexliga-snapshot-{Guid.NewGuid():N}");
        using var http = new HttpClient(new StubHandler(_ =>
            Json("""{"markdown":{"success":true,"data":"# League"},"html":{"success":false,"data":null}}""")));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new NexligaSnapshot(http).SaveAsync("test-key", output));
        Assert.False(Directory.Exists(output));
    }

    [Fact]
    public async Task MissingKeyFailsBeforeRequest()
    {
        using var http = new HttpClient(new StubHandler(_ => throw new Exception("Network should not be called")));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new NexligaSnapshot(http).SaveAsync("", Path.GetTempPath()));
    }

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken) => Task.FromResult(respond(request));
    }
}
