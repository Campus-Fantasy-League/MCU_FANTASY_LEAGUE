using FantasyLeague.Web.Data;
using FantasyLeague.Web.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// A one-shot snapshot does not need the database or start the web server.
if (args.Contains("--snapshot-nexliga"))
{
    var outputArg = Array.IndexOf(args, "--snapshot-output");
    if (outputArg >= 0 && outputArg + 1 >= args.Length)
        throw new ArgumentException("--snapshot-output requires a directory path.");
    var output = outputArg >= 0 ? args[outputArg + 1] : Path.Combine("snapshots", "nexliga");
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
    var apiKey = builder.Configuration["CONTEXT_DEV_API_KEY"];
    if (string.IsNullOrWhiteSpace(apiKey) && File.Exists(".env"))
        apiKey = File.ReadLines(".env")
            .Select(line => line.Trim())
            .Where(line => line.StartsWith("CONTEXT_DEV_API_KEY=", StringComparison.Ordinal))
            .Select(line => line["CONTEXT_DEV_API_KEY=".Length..].Trim().Trim('"'))
            .FirstOrDefault();
    await new NexligaSnapshot(http).SaveAsync(apiKey ?? "", output);
    Console.WriteLine($"Nexliga snapshot saved to {Path.GetFullPath(output)}.");
    return;
}

// Render tells us which port to listen on.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var databaseUrl = builder.Configuration["DATABASE_URL"]
    ?? throw new InvalidOperationException("DATABASE_URL is not set. See README, step 2.");

builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(ConnectionStrings.Normalize(databaseUrl)));

builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 6;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireDigit = false;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/Login";
});

// Render sits behind a proxy that handles HTTPS.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

// Game logic (pure classes, unit-tested in FantasyLeague.Tests)
builder.Services.AddSingleton<PointsCalculator>();
builder.Services.AddSingleton(new SquadRules());
builder.Services.AddSingleton<SquadValidator>();
builder.Services.AddHttpClient<NexligaImporter>(client => client.Timeout = TimeSpan.FromSeconds(30));
builder.Services.AddHostedService<LeagueSyncService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Create tables on startup. TODO: switch to EF migrations once the schema settles.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    // Existing EnsureCreated databases need this table too. Replace with EF migrations when
    // the rest of the schema moves to migrations.
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "SquadGameweekPicks" (
            "SquadId" integer NOT NULL REFERENCES "Squads" ("Id") ON DELETE CASCADE,
            "GameweekId" integer NOT NULL REFERENCES "Gameweeks" ("Id") ON DELETE CASCADE,
            "PlayerId" integer NOT NULL REFERENCES "Players" ("Id") ON DELETE CASCADE,
            "IsCaptain" boolean NOT NULL,
            "IsViceCaptain" boolean NOT NULL,
            "IsStarter" boolean NOT NULL DEFAULT false,
            "BenchOrder" integer,
            CONSTRAINT "PK_SquadGameweekPicks" PRIMARY KEY ("SquadId", "GameweekId", "PlayerId")
        );
        CREATE INDEX IF NOT EXISTS "IX_SquadGameweekPicks_GameweekId" ON "SquadGameweekPicks" ("GameweekId");
        CREATE INDEX IF NOT EXISTS "IX_SquadGameweekPicks_PlayerId" ON "SquadGameweekPicks" ("PlayerId");
        CREATE TABLE IF NOT EXISTS "SquadGameweekTransfers" (
            "SquadId" integer NOT NULL REFERENCES "Squads" ("Id") ON DELETE CASCADE,
            "GameweekId" integer NOT NULL REFERENCES "Gameweeks" ("Id") ON DELETE CASCADE,
            "TransfersUsed" integer NOT NULL DEFAULT 0,
            "HitPoints" integer NOT NULL DEFAULT 0,
            CONSTRAINT "PK_SquadGameweekTransfers" PRIMARY KEY ("SquadId", "GameweekId")
        );
        CREATE INDEX IF NOT EXISTS "IX_SquadGameweekTransfers_GameweekId" ON "SquadGameweekTransfers" ("GameweekId");
        ALTER TABLE "Teams" ADD COLUMN IF NOT EXISTS "ExternalId" text;
        ALTER TABLE "Teams" ADD COLUMN IF NOT EXISTS "ShortName" text NOT NULL DEFAULT '';
        ALTER TABLE "Teams" ADD COLUMN IF NOT EXISTS "Color" text NOT NULL DEFAULT '#28c7be';
        ALTER TABLE "Players" ADD COLUMN IF NOT EXISTS "ExternalId" text;
        ALTER TABLE "Players" ADD COLUMN IF NOT EXISTS "SourcePosition" text NOT NULL DEFAULT '';
        ALTER TABLE "Players" ADD COLUMN IF NOT EXISTS "ShirtNumber" integer;
        ALTER TABLE "Players" ADD COLUMN IF NOT EXISTS "IsActive" boolean NOT NULL DEFAULT true;
        ALTER TABLE "SquadPlayers" ADD COLUMN IF NOT EXISTS "IsStarter" boolean NOT NULL DEFAULT false;
        ALTER TABLE "SquadPlayers" ADD COLUMN IF NOT EXISTS "BenchOrder" integer;
        ALTER TABLE "SquadGameweekPicks" ADD COLUMN IF NOT EXISTS "IsStarter" boolean NOT NULL DEFAULT false;
        ALTER TABLE "SquadGameweekPicks" ADD COLUMN IF NOT EXISTS "BenchOrder" integer;
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Teams_ExternalId" ON "Teams" ("ExternalId");
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Players_ExternalId" ON "Players" ("ExternalId");
        """);
    if (args.Contains("--sync-nexliga"))
    {
        var importer = scope.ServiceProvider.GetRequiredService<NexligaImporter>();
        var fileArg = Array.IndexOf(args, "--nexliga-file");
        NexligaImportResult result;
        if (fileArg >= 0)
        {
            if (fileArg + 1 >= args.Length)
                throw new ArgumentException("--nexliga-file requires a JSON file path.");
            await using var json = File.OpenRead(args[fileArg + 1]);
            result = await importer.SyncFromJsonAsync(json);
        }
        else
            result = await importer.SyncAsync();
        Console.WriteLine($"Nexliga sync complete: {result.Teams} teams, {result.Players} players.");
        await GameweekSnapshotBackfill.RunAsync(db);
        return;
    }
    if (app.Configuration.GetValue<bool>("SeedDemoData"))
        DevSeed.Run(db);
    await GameweekSnapshotBackfill.RunAsync(db);
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Home/Error");

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
