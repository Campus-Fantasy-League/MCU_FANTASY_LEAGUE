using System.ComponentModel.DataAnnotations;
using FantasyLeague.Web.Services;

namespace FantasyLeague.Web.Models;

public class PlayersViewModel
{
    public List<Player> Players { get; set; } = new();
    public List<Team> Teams { get; set; } = new();
    public Position? Position { get; set; }
    public int? TeamId { get; set; }
    public IReadOnlyDictionary<int, PlayerScoutInfo> Scout { get; set; } = new Dictionary<int, PlayerScoutInfo>();
}

public record RecentWeekPoints(int Gameweek, int? Points);
public record UpcomingOpponent(int Gameweek, string Team, bool IsHome, DateTime? KickoffAt);
public record PlayerScoutInfo(IReadOnlyList<RecentWeekPoints> RecentPoints,
    IReadOnlyList<UpcomingOpponent> UpcomingFixtures);

public class SquadForm
{
    public string TeamName { get; set; } = string.Empty;
    public List<int> PlayerIds { get; set; } = new();
    public List<int> StartingIds { get; set; } = new();
    public List<int> BenchIds { get; set; } = new();
    public int CaptainId { get; set; }
    public int ViceCaptainId { get; set; }
}

public class SquadViewModel
{
    public string TeamName { get; set; } = string.Empty;
    public List<Player> Players { get; set; } = new();
    public IReadOnlyDictionary<int, PlayerScoutInfo> Scout { get; set; } = new Dictionary<int, PlayerScoutInfo>();
    public HashSet<int> SelectedIds { get; set; } = new();
    public HashSet<int> OriginalIds { get; set; } = new();
    public HashSet<int> StartingIds { get; set; } = new();
    public List<int> BenchIds { get; set; } = new();
    public int CaptainId { get; set; }
    public int ViceCaptainId { get; set; }
    public SquadRules Rules { get; set; } = new();
    public DateTime? NextDeadline { get; set; }
    public List<string> Errors { get; set; } = new();
    public int? FreeTransfers { get; set; }
    public int TransfersUsed { get; set; }
    public int HitPoints { get; set; }
}

public record LeaderboardRow(string TeamName, int Points);

public record HomeViewModel(int TeamCount, int PlayerCount, bool HasLiveRoster,
    int? NextGameweekNumber, DateTime? NextDeadline);

public class RegisterViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public class LoginViewModel
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}
