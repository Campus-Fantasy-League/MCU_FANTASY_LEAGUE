using FantasyLeague.Web.Models;

namespace FantasyLeague.Web.Data;

/// <summary>Fake teams, players and gameweek-1 points so every page has something to show.</summary>
public static class DevSeed
{
    public static readonly HashSet<string> DemoTeamNames = new(StringComparer.Ordinal)
    {
        "Engineering FC", "Law United", "Medicine Stars", "Business Rovers", "Science City"
    };

    public static void Run(AppDbContext db)
    {
        if (db.Teams.Any()) return;

        var teams = DemoTeamNames
            .Select(n => new Team { Name = n, ShortName = string.Concat(n.Split(' ').Select(w => w[0])) }).ToList();
        db.Teams.AddRange(teams);
        db.SaveChanges();

        var layout = new[]
        {
            (Position.Goalkeeper, 2, 4.5m),
            (Position.Defender, 3, 5.0m),
            (Position.Midfielder, 3, 6.0m),
            (Position.Forward, 2, 7.0m)
        };

        foreach (var team in teams)
            foreach (var (position, count, price) in layout)
                for (var i = 1; i <= count; i++)
                    db.Players.Add(new Player
                    {
                        Name = $"{team.Name} {position} {i}",
                        TeamId = team.Id,
                        Position = position,
                        Price = price
                    });
        db.SaveChanges();

        var gameweek = new Gameweek { Number = 1, Deadline = DateTime.UtcNow.AddDays(7) };
        db.Gameweeks.Add(gameweek);
        db.SaveChanges();

        var random = new Random(42);
        foreach (var player in db.Players.ToList())
            db.PlayerPoints.Add(new PlayerPoints
            {
                PlayerId = player.Id,
                GameweekId = gameweek.Id,
                Points = random.Next(0, 13)
            });
        db.SaveChanges();
    }
}
