using FantasyLeague.Web.Models;

namespace FantasyLeague.Web.Services;

/// <summary>The scoring rules live here and nowhere else. Keep docs/scoring-rules.md in sync.</summary>
public static class ScoringRules
{
    public static int PointsFor(Position position, EventType type) => type switch
    {
        EventType.Appearance => 1,
        EventType.Goal => position switch
        {
            Position.Forward => 4,
            Position.Midfielder => 5,
            _ => 6
        },
        EventType.Assist => 3,
        EventType.CleanSheet => position is Position.Goalkeeper or Position.Defender ? 4 : 0,
        EventType.YellowCard => -1,
        EventType.RedCard => -3,
        _ => 0
    };
}

public class PointsCalculator
{
    public int Calculate(Position position, IEnumerable<EventType> events) =>
        events.Sum(e => ScoringRules.PointsFor(position, e));

    public int ApplyCaptain(int basePoints, bool isCaptain) => isCaptain ? basePoints * 2 : basePoints;
}
