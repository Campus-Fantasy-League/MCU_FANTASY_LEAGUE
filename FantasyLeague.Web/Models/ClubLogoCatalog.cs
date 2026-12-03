namespace FantasyLeague.Web.Models;

public static class ClubLogoCatalog
{
    private static readonly HashSet<string> Available = new(StringComparer.OrdinalIgnoreCase)
    {
        "AVFC", "FCB", "BVB", "CHE", "MIA", "MUN", "NEW", "RMA"
    };

    public static string? PathFor(Team? team) =>
        team is { ShortName: { } shortName } && Available.Contains(shortName)
            ? $"/images/clubs/{shortName.ToLowerInvariant()}.png"
            : null;
}
