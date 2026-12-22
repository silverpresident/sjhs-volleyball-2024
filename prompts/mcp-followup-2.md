## 2. Fetch tools with problems

| Tool | What happened | Diagnosis |
|---|---|---|
| **`get_division_leaderboard`** | ❌ "An error occurred invoking…" every time (MALE & FEMALE) | Broken — this is the natural standings read. Needs investigation. |
| **`get_tournament_details`** | ❌ invocation error | Broken |
| **`get_tournament_division_details`** | ❌ invocation error | Broken |
| **`get_active_tournament_matches` — `roundId` filter** | ⚠️ passing a round id returns `[]` | Code bug: `ActiveTournamentService.GetMatchesAsync` filters `m.RoundTemplateId == roundId` instead of `m.TournamentRoundId == roundId`. (`teamId` and `divisionId` filters work.) |
| **`get_teams_by_division`** | ⚠️ MALE division returned **28 teams** (Team E–K, 2025 teams, Cobra Strikers…) instead of 13 | `TournamentService.GetTeamsByDivisionAsync` filters `TournamentTeamDivisions` by DivisionId only — not scoped to the active tournament → all tournaments' teams. |
| **`get_available_divisions`** | ⚠️ returns both MALE & FEMALE even though both are already in the tournament | `GetAvailableDivisionsAsync` literally returns all divisions (no filter). |
| **`get_matches_by_state`** | ⚠️ returns **all tournaments' matches** (2025 + 2026, 150+ rows) — no tournament scope/filter | By design but noisy; would benefit from a tournamentId / active-only option. |
| **`get_next_match_start_time`** | ⚠️ returned `2026-12-22T14:30:00-05:00` (called at 14:05) | By design: after last scheduled match is past it returns "now+30 rounded to 15". Not a "next scheduled match" lookup — a bit misleading. |
| `check_match_availability` | `{teamsAvailable:false, courtAvailable:false}` for a past slot | Works, but couldn't exercise a clean-true case |


## 4. Fixes / improvements recommended

### Bugs to fix (priority order)
1. **The three broken reads** (`get_division_leaderboard`, `get_tournament_details`, `get_tournament_division_details`) — likely the same root cause (probably serialization of an entity graph; check logs).
2. **`get_active_tournament_matches` `roundId` filter** — change `m.RoundTemplateId` → `m.TournamentRoundId`.
3. **`get_teams_by_division`** — scope to active tournament (or accept `tournamentId`); currently 28 instead of 13.
4. **`get_available_divisions`** — filter out divisions already in the tournament.
5. **Division-stats trigger** — add MCP tool(s) `update_division_ranks` / bulk team-stat recalc (see the separate
   prompt `MCP_Division_Stats_Tools_Prompt.md`), and/or make `finalize_tournament_round` also call
   `UpdateDivisionRanksAsync`.
6. **`RanksService.UpdateDivisionRanksAsync` sort bug** — two `OrderByDescending` in a row (`RankingPoints`, then
   `TotalPoints`) so `RankingPoints` ordering is silently dropped.
7. **Inconsistent stat definition** — `recalculate_team_statistics` counts every finished match incl. 3rd-place,
   whereas `UpdateDivisionRanksAsync` excludes playoff rounds from W/L (adds RankingPoints instead). Pick one convention.
8. **`get_matches_by_state` / `get_matches`** — no tournament filter (noisy/huge); add optional
   `tournamentId` / active-tournament scope.

### Missing reads/fields that would help manage the tournament
- **Division standings read** (once leaderboard fixed) incl. `Rank`, W‑L‑D, points, sets, score diff
  (right now `TournamentTeamDivision` stats can't be read back through MCP at all).
- **`get_tournament_teams`** returns only id/name/school — add division, group, seed, rank.
- **`get_round_contents` teams** only have `{teamId, seedNumber, groupName, rank}` — add W/L/points/sets per round team.
- **`get_active_tournament_matches`** does not return `GroupName` / `DivisionId`.
- **Timezone**: all `scheduledTime` values come back naive (`2026-11-21T10:00:00`); `get_next_match_start_time`
  returns an offset-bearing time. Document/standardise.
- **Champion / runner-up** isn't a stored tournament field (only finals results + awards).

### Extra functionality worth having (day-of-tournament management)
- `get_court_schedule(court, fromUtc, toUtc)` / "what's next on Court X" (for court manager & announcer).
- `get_team_tournament_stats(teamId)` (W‑L‑D, points, sets, score diff) — read-back for the teams page.
- `refresh_tournament_statistics(tournamentId)` one-shot: team recalc + division ranks.
- Bulk award publish/unpublish.
- A "reopen & re-finalise round" helper (unfinalize → fix → finalize) — `unfinalize_tournament_round` untested.
- A division summary/standings view per division (analogous to `get_tournament_round_summary`).
