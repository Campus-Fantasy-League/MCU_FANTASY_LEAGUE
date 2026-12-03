using FantasyLeague.Web.Data;
using FantasyLeague.Web.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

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
            CONSTRAINT "PK_SquadGameweekPicks" PRIMARY KEY ("SquadId", "GameweekId", "PlayerId")
        );
        CREATE INDEX IF NOT EXISTS "IX_SquadGameweekPicks_GameweekId" ON "SquadGameweekPicks" ("GameweekId");
        CREATE INDEX IF NOT EXISTS "IX_SquadGameweekPicks_PlayerId" ON "SquadGameweekPicks" ("PlayerId");
        """);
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
