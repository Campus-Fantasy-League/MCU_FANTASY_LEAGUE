# Allstar Fantasy

An independent fantasy football game for the McU Allstar League. Team and player data comes
from the public Nexliga league feed; no McPherson University branding is used.

**Stack:** ASP.NET Core MVC (C#), Razor views, custom CSS, plain JavaScript,
PostgreSQL on Neon, hosted on Render. Python (`stats-service/`) is a separate service.

```
FantasyLeague.Web/     the whole website (Controllers, Views, Models, Data, Services, wwwroot)
FantasyLeague.Tests/   unit tests
stats-service/         Python service (phase 2, runs on its own)
docs/                  scoring rules, architecture
```

## Run it on your laptop

You need: Git, the .NET SDK (`dotnet --version`; if not 10.x edit `Directory.Build.props`).
No Docker. No Node.

### 1. Create a free database (Neon)
1. Sign up at https://neon.tech and create a project (any name).
2. Copy the **connection string** (looks like `postgresql://user:pass@host/dbname?sslmode=require`).

### 2. Give the app the connection string (kept out of Git)
```
dotnet user-secrets set "DATABASE_URL" "PASTE_YOUR_NEON_STRING_HERE" --project FantasyLeague.Web
```

### 3. Import the real roster
```powershell
dotnet run --project FantasyLeague.Web -- --sync-nexliga
```
The importer reads the public McU Allstar League feed from Nexliga and creates or updates
teams and players. It maps wingers to fantasy midfielders, keeps existing player prices fixed,
and marks missing source players unavailable without deleting historical squads. New players
receive an initial 4.5–9.0 credit price based on position and smoothed match statistics.
The running web app refreshes the roster and fantasy points every 30 minutes. The command
also supports a one-time refresh. Sync creates gameweek deadlines 90 minutes before the first
published kickoff; later weeks stay unset until their fixtures are scheduled. Nexliga
does not publish all FPL scoring categories; see `docs/scoring-rules.md`.

To save a full source snapshot of the league page and feed, set `CONTEXT_DEV_API_KEY` in the
ignored root `.env` file (or a process environment variable), then run:

```powershell
dotnet run --project FantasyLeague.Web -p:UseAppHost=false -- --snapshot-nexliga
```

This writes `snapshots/nexliga/league.md` and `league.html` from Context.dev, plus
`league.json` from Nexliga's public feed (teams, standings, matches and top scorers) and
`snapshot.json` with the capture time and Context.dev request ID. The snapshot folder is
ignored by Git. The command makes one Context.dev scrape request, which uses at least one
credit, and does not need a database. Use `--snapshot-output PATH` to choose another folder.
If your local .NET process cannot connect to Nexliga, download its public JSON feed and
import that file instead:
```powershell
curl.exe -L https://nexliga.onrender.com/api/leagues/mcu-allstar-league -o "$env:TEMP\nexliga-league.json"
dotnet run --project FantasyLeague.Web -- --sync-nexliga --nexliga-file "$env:TEMP\nexliga-league.json"
```

### 4. Run
```
dotnet run --project FantasyLeague.Web
```
Open http://localhost:5080. Tables are created automatically on first run. To use the old
fictional demo roster instead, set `SeedDemoData=true` before starting an empty database.

### 5. Try it
Sign up, open **My Squad**, pick 15 players (2 goalkeepers, 5 defenders, 5 midfielders,
3 forwards), set a legal starting XI and bench order, choose a starting captain and
vice-captain, save before the gameweek deadline, then check the **Leaderboard**.
Each save updates your picks for gameweeks whose deadline has not passed. Picks for closed
gameweeks stay fixed, so later squad changes cannot alter past scores.
After your first deadline, one free transfer is available per gameweek. Unused free
transfers roll up to five; each extra transfer costs four leaderboard points.
On an existing database, the first startup uses each saved squad as the baseline for weeks
that predate this change; earlier squad selections cannot be recovered.

### 6. Test
```
dotnet test FantasyLeague.Tests
cd stats-service && pip install -r requirements-dev.txt && pytest
```
On Windows, run `py -m pip install -r requirements-dev.txt` and `py -m pytest` from
`stats-service/` if the `python` command is unavailable.
For a disposable test database, `py scripts/live_squad_smoke.py` exercises
registration, a valid squad save, and rejection of a forward in the reserve GK slot.

## Deploy for free (Render)
1. Push this repo to GitHub.
2. On https://render.com: New > Web Service > connect the repo.
3. Runtime: **Docker**. Plan: **Free**. (Render builds the Dockerfile for you.)
4. Add environment variables: `DATABASE_URL` = your Neon string, `SeedDemoData` = `false`.
5. The app imports the league feed on startup and refreshes it every 30 minutes.
6. Deploy. Every push to `main` redeploys.

Notes: the free service sleeps after ~15 minutes idle (first visit takes ~50 seconds to wake),
and users get logged out after a redeploy. Cloudflare can be added later in front of Render for a
free custom domain and HTTPS, but it cannot host the app itself.

## Team workflow
Use a branch and pull request for changes that need review. Keep secrets out of Git.

## Next tasks
- EF migrations instead of `EnsureCreated`
- More complete scoring if the league publishes minutes, saves and bonus data
- Automated browser coverage for squad selection and transfers
