using FantasyLeague.Web.Data;

namespace FantasyLeague.Web.Services;

public sealed class LeagueSyncService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LeagueSyncService> _logger;

    public LeagueSyncService(IServiceScopeFactory scopeFactory, ILogger<LeagueSyncService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(30));
        do
        {
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var importer = scope.ServiceProvider.GetRequiredService<NexligaImporter>();
                var result = await importer.SyncAsync(stoppingToken);
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await GameweekSnapshotBackfill.RunAsync(db);
                _logger.LogInformation("League sync completed: {Teams} teams and {Players} players", result.Teams, result.Players);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception error)
            {
                _logger.LogError(error, "League sync failed; retrying in 30 minutes");
            }
            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken)) break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        } while (!stoppingToken.IsCancellationRequested);
    }
}
