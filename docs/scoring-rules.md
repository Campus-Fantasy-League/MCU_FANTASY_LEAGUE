# Scoring rules

The imported match feed is scored by `FantasyLeague.Web/Services/NexligaMatchScoring.cs`.
`PointsCalculator.cs` contains the base event values.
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
| Captain | points x 2 if they appear; otherwise the starting vice-captain doubles |

## Squad rules (defaults in `SquadRules`)
Budget 100m, 15 players (2 GK, 5 DEF, 5 MID, 3 FWD), max 3 per team.
Adjust to the real number of teams in the league.

Pick 11 starters: exactly 1 goalkeeper, at least 3 defenders, 2 midfielders and
1 forward. The four substitutes are one goalkeeper and three ordered outfield
players. Only starters score; an appearing substitute replaces a starter who
does not appear, provided the resulting formation stays legal. Captain and
vice-captain must start. Position slots are enforced using each player's stored
fantasy position, including CF as a forward. Squad changes lock 90 minutes
before the first scheduled fixture of the gameweek.
Automatic substitutions and vice-captain fallback are applied after every
fixture in the gameweek is marked played; earlier leaderboard totals are provisional.

The app checks the public league feed on startup and every 30 minutes while the
Render service is running. A sleeping free instance cannot poll until it wakes.
The importer refreshes teams, players, fixtures and points from completed matches.
Published edits to a played match are reflected at the next successful sync.

Nexliga played-match lineups, substitutions, goals, penalties, assists, cards,
and final scores generate fantasy points when the roster is synced. Goalkeeper
and defender clean sheets require an estimated 60 minutes on the pitch from
the published substitution events. Own goals cost two points. Nexliga does not
expose the full FPL event feed (verified minutes, saves, bonus points, player
ratings or fouls), so those categories are not included. Every confirmed
appearance receives one point because verified 60-minute totals are unavailable.
A `PlayerPoints` row indicates an
appearance, including a zero-point appearance.

Player cards show the last four gameweeks with published point rows. A dash
means no confirmed appearance; zero means an appearance that scored zero.
The next three scheduled club fixtures are shown from the same feed, with a
date only when the organiser publishes one. The squad page can undo unsaved
lineup edits; saving a transfer commits its point cost.

The initial 15-player squad can be changed freely before its first deadline.
After that, one free transfer is granted per gameweek; unused transfers roll
over up to five. Each transfer beyond the allowance costs four points in that
gameweek. A transfer is a new player added to the saved squad. Once committed,
its cost remains even if the manager changes the squad again before the deadline.
