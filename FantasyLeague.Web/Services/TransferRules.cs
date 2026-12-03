namespace FantasyLeague.Web.Services;

public static class TransferRules
{
    // The first saved squad is free to edit until its first deadline. After
    // that, one free transfer is granted per gameweek, with up to five banked.
    public static int Available(IReadOnlyList<int> completedGameweekIds,
        IReadOnlyDictionary<int, int> transfersUsed)
    {
        var free = 1;
        foreach (var weekId in completedGameweekIds.Skip(1))
            free = Math.Clamp(free - transfersUsed.GetValueOrDefault(weekId) + 1, 1, 5);
        return free;
    }

    public static int HitPoints(int transfersUsed, int freeTransfers) =>
        Math.Max(0, transfersUsed - freeTransfers) * 4;
}
