# Scoring rules

Source of truth in code: `FantasyLeague.Web/Services/PointsCalculator.cs`.
Change both together and update the unit tests.

| Event | Points |
|---|---|
| Plays in a match | 1 |
| Goal (forward) | 4 |
| Goal (midfielder) | 5 |
| Goal (defender / goalkeeper) | 6 |
| Assist | 3 |
| Clean sheet (goalkeeper / defender) | 4 |
| Yellow card | -1 |
| Red card | -3 |
| Captain | points x 2 |

## Squad rules (defaults in `SquadRules`)
Budget 100m, 15 players (2 GK, 5 DEF, 5 MID, 3 FWD), max 3 per team.
Adjust to the real number of teams in the league.
