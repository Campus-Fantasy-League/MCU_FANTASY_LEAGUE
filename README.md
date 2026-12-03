# Campus Fantasy League

Fantasy football website for our university league.

**Stack:** ASP.NET Core MVC (C#) + Razor views + Tailwind (CDN) + plain JavaScript,
PostgreSQL on Neon, hosted on Render. Python (`stats-service/`) comes later.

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

### 3. Run
```
dotnet run --project FantasyLeague.Web
```
Open http://localhost:5080. Tables and demo data (5 teams, 50 players) are created automatically on first run.

### 4. Try it
Sign up, open **My Squad**, pick 15 players (watch the counters at the top), choose a captain
and vice-captain, save, then check the **Leaderboard**.
Each save updates your picks for gameweeks whose deadline has not passed. Picks for closed
gameweeks stay fixed, so later squad changes cannot alter past scores.
On an existing database, the first startup uses each saved squad as the baseline for weeks
that predate this change; earlier squad selections cannot be recovered.

### 5. Test
```
dotnet test FantasyLeague.Tests
cd stats-service && pip install -r requirements-dev.txt && pytest
```
On Windows, run `py -m pip install -r requirements-dev.txt` and `py -m pytest` from
`stats-service/` if the `python` command is unavailable.

## Deploy for free (Render)
1. Push this repo to GitHub.
2. On https://render.com: New > Web Service > connect the repo.
3. Runtime: **Docker**. Plan: **Free**. (Render builds the Dockerfile for you.)
4. Add environment variables: `DATABASE_URL` = your Neon string, `SeedDemoData` = `true`.
5. Deploy. Every push to `main` redeploys.

Notes: the free service sleeps after ~15 minutes idle (first visit takes ~50 seconds to wake),
and users get logged out after a redeploy. Cloudflare can be added later in front of Render for a
free custom domain and HTTPS, but it cannot host the app itself.

## Team workflow
Never push to `main`. Create `feature/<name>`, open a pull request, the other person reviews,
CI must be green before merging. Secrets never go in Git.

## Next tasks
- Gameweek deadlines (lock squads) and an admin page to enter match results
- Points engine: match events -> PlayerPoints (rules in `Services/PointsCalculator.cs`)
- EF migrations instead of `EnsureCreated`
- Python stats-service: import real league data, player form and price changes
