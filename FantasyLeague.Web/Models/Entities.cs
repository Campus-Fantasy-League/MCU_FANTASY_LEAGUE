namespace FantasyLeague.Web.Models;

public enum Position { Goalkeeper = 1, Defender = 2, Midfielder = 3, Forward = 4 }

public enum EventType { Appearance = 1, Goal = 2, Assist = 3, CleanSheet = 4, YellowCard = 5, RedCard = 6 }

public class Team
{
    public int Id { get; set; }
    public string? ExternalId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ShortName { get; set; } = string.Empty;
    public string Color { get; set; } = "#28c7be";
    public List<Player> Players { get; set; } = new();
}

public class Player
{
    public int Id { get; set; }
    public string? ExternalId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TeamId { get; set; }
    public Team? Team { get; set; }
    public Position Position { get; set; }
    public string SourcePosition { get; set; } = string.Empty;
    public int? ShirtNumber { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal Price { get; set; }
}

public class Gameweek
{
    public int Id { get; set; }
    public int Number { get; set; }
    public DateTime Deadline { get; set; }
}

public class Match
{
    public int Id { get; set; }
    public int GameweekId { get; set; }
    public int HomeTeamId { get; set; }
    public int AwayTeamId { get; set; }
    public int? HomeGoals { get; set; }
    public int? AwayGoals { get; set; }
}

public class LeagueFixture
{
    public int Id { get; set; }
    public string ExternalId { get; set; } = string.Empty;
    public int Matchweek { get; set; }
    public int HomeTeamId { get; set; }
    public int AwayTeamId { get; set; }
    public DateTime? KickoffAt { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class MatchEvent
{
    public int Id { get; set; }
    public int MatchId { get; set; }
    public int PlayerId { get; set; }
    public EventType EventType { get; set; }
    public int Minute { get; set; }
}

public class Squad
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string TeamName { get; set; } = string.Empty;
    public decimal Budget { get; set; } = 100m;
    public List<SquadPlayer> Players { get; set; } = new();
}

public class SquadPlayer
{
    public int SquadId { get; set; }
    public Squad? Squad { get; set; }
    public int PlayerId { get; set; }
    public Player? Player { get; set; }
    public bool IsCaptain { get; set; }
    public bool IsViceCaptain { get; set; }
    public bool IsStarter { get; set; }
    public int? BenchOrder { get; set; }
}

public class SquadGameweekPick
{
    public int SquadId { get; set; }
    public int GameweekId { get; set; }
    public int PlayerId { get; set; }
    public bool IsCaptain { get; set; }
    public bool IsViceCaptain { get; set; }
    public bool IsStarter { get; set; }
    public int? BenchOrder { get; set; }
}

public class SquadGameweekTransfer
{
    public int SquadId { get; set; }
    public int GameweekId { get; set; }
    public int TransfersUsed { get; set; }
    public int HitPoints { get; set; }
}

public class PlayerPoints
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public int GameweekId { get; set; }
    public int Points { get; set; }
}
