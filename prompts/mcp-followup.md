You are an experienced .NET developer working in the Volleyball Rally Manager 

## Background — why this task exists

The Volleyball system has two layers of team statistics:

- TournamentRoundTeam — per-round team standing (Rank, Points, MatchesPlayed, Wins/Draws/Losses,
  SetsFor/SetsAgainst, ScoreFor/ScoreAgainst, RankingPoints), written by
  TournamentRoundService.FinalizeRoundAsync(roundId) -> IRanksService.UpdateTeamRanksAsync(roundId).
- TournamentTeamDivision — per-team division-level row (MatchesPlayed, Wins, Draws, Losses, TotalPoints,
  SetsFor, SetsAgainst, ScoreFor, ScoreAgainst, RankingPoints, Rank). This is what the Teams page shows
  (src/VolleyballRallyManager.App/Views/Teams/Index.cshtml -> Controllers/TeamsController.cs Index ->
  _activeTournamentService.GetTournamentTeamsAsync(...)), columns "W-L-D" and "Division Rank".

The admin UI updates the division-level rows after finalizing a round:
src/VolleyballRallyManager.App/Areas/Admin/Controllers/TournamentRoundsController.cs — FinalizeRound
(~line 967) and RankTeams (~line 1021) call
await _tournamentChannel.UpdateDivisionRanksAsync(round.TournamentId, round.DivisionId);
-> TournamentChannel (src/VolleyballRallyManager.Lib/Workers/TournamentChannel.cs, method ~line 34)
queues a TournamentEventType.UpdateDivisionRanks event -> TournamentAutomationWorker
(src/VolleyballRallyManager.Lib/Workers/TournamentAutomationWorker.cs, HandleUpdateDivisionRanks ~line 184)
calls IRanksService.UpdateDivisionRanksAsync(tournamentId, divisionId) (src/VolleyballRallyManager.Lib/Services/RanksService.cs, ~line 190).
That method aggregates the round-team stats into TournamentTeamDivision (with a special case: rounds where
TournamentRound.IsPlayoff == true only contribute RankingPoints (+1 for a win, +1 for playing) and are skipped
for the other stats) and assigns the division Rank.

The MCP path does not do this: the MCP tool finalize_tournament_round
(TournamentRoundsMcpTools -> TournamentRoundService.FinalizeRoundAsync) only writes TournamentRoundTeam.
As a result, after the recent MCP-only import of tournament "St. Jago Rally 2026 Test" (tournament id
f1b1cbfa-1b15-4858-8288-013aed754f9a, MALE division 38ec9d9f-b048-4017-ae44-d0519bfcf658, FEMALE division
75fd43f8-d9a3-4168-b7c7-f68a749336a1, 84 finished matches, 29 teams), the Teams page showed W-L-D 0-0-0
and no division ranks. There is currently only a per-team MCP tool recalculate_team_statistics(teamId)
(TournamentsMcpTools.RecalculateTeamStatisticsAsync -> ITournamentService.RecalculateTeamStatisticsAsync(teamId),
which resets TournamentTeamDivision for that team and recounts from its finished matches — it sets
MatchesPlayed/Wins/Losses/Draws/ScoreFor/ScoreAgainst/TotalPoints but not Rank/RankingPoints/SetsFor/SetsAgainst,
and it counts every finished match including playoff matches).

## Task

Add or update MCP tool(s) so that an MCP-only workflow can trigger the same division-level statistics/rank calculation the
admin UI triggers (and a bulk version of the per-team recalculation).

### 1) update_division_ranks — required

Suggested implementation: add a method to src/VolleyballRallyManager.Lib/McpTools/TournamentsMcpTools.cs
(next to RecalculateTeamStatisticsAsync, ~line 191), or a new class e.g.
src/VolleyballRallyManager.Lib/McpTools/RankingsMcpTools.cs (then register it in
src/VolleyballRallyManager.Lib/Configuration/ServiceCollectionExtensions.cs where the other tools are registered
via .WithTools<...>(), ~lines 66–77).

Signature (MCP tool parameters are strings):
public async Task<string> UpdateDivisionRanksAsync(string tournamentId, string? divisionId = null)

Behaviour:
- Authorisation: RequireRole("Administrator", "Judge") (same pattern as RecalculateTeamStatisticsAsync).
- Validate GUIDs with Guid.TryParse -> McpJson.Error("…") on invalid input.
- Inject IRanksService into the tool class constructor (registered as
  services.AddScoped<IRanksService, RanksService>(), ServiceCollectionExtensions.cs ~line 55).
- If divisionId supplied: call await _ranksService.UpdateDivisionRanksAsync(tournamentId, divisionId).
- If divisionId is omitted: get the tournament's divisions — e.g.
  ITournamentService.GetTournamentDivisionsAsync(tournamentId) (returns IEnumerable<Division>) — and call
  UpdateDivisionRanksAsync for each division.
- Do the update synchronously inside the call so the DB is already updated when the tool returns.
  Optionally also mirror the UI flow by calling
  TournamentChannel.UpdateDivisionRanksAsync(tournamentId, divisionId, source: "mcp")
  (TournamentChannel is a DI-registered singleton in VolleyballRallyManager.Lib.Workers) so the event
  path/SignalR notification fires — but do not rely on the worker as the only path.
- Return McpJson.Success(new { tournamentId, divisions = [ { divisionId, divisionName, teamCount,
  teams = [ { teamId, teamName, rank, matchesPlayed, wins, draws, losses, totalPoints, rankingPoints,
  scoreFor, scoreAgainst, setsFor, setsAgainst, setsDifference } ], ... } ] })
  (the service returns List<TournamentTeamDivision> — project the needed fields; don't dump navigation objects).
- Wrap in try/catch, return McpJson.Error(ex.Message), log with ILogger.

### 2) recalculate_tournament_team_statistics — required (bulk of the existing per-team tool)

public async Task<string> RecalculateTournamentTeamStatisticsAsync(string tournamentId)
- Same auth/validation conventions (RequireRole("Administrator","Judge"), GUID validation).
- Get the distinct team ids belonging to the tournament (e.g. via
  ITournamentService.GetTournamentTeamAssignmentsAsync(tournamentId, Guid.Empty) if it supports Guid.Empty,
  or via a small service query over TournamentTeamDivisions where TournamentId == tournamentId).
- For each team call ITournamentService.RecalculateTeamStatisticsAsync(teamId).
- Return McpJson.Success(new { tournamentId, teamCount, recalculated = true }).

### 3) refresh_tournament_statistics — optional convenience

If it stays clean, add a combined tool: per-team recalc for all teams of the tournament, then
UpdateDivisionRanksAsync for all divisions. Return per-step counts.

Do not change the existing per-team recalculate_team_statistics signature/behaviour.

## Conventions to follow (existing MCP tool style)

- Classes derive from McpToolBase (src/VolleyballRallyManager.Lib/McpTools/McpToolBase.cs), methods are
  decorated with [McpServerTool, Description("…")] and return Task<string> via McpJson.Success(...) /
  McpJson.Error("…") (McpJson.cs).
- All id parameters are strings parsed with Guid.TryParse (that is how the existing tools are called).
- MCP tool names are derived from the method name (async suffix removed, snake_case) — e.g. existing
  RecalculateTeamStatisticsAsync -> recalculate_team_statistics; make sure the new names
  (update_division_ranks, recalculate_tournament_team_statistics, …) do not collide.
- Set helpful Description attributes (mention the Administrator/Judge role requirement).
- No database migration is needed (uses existing entities/tables).
- Keep nullable annotations; do not change existing tool signatures.

## Also investigate (secondary; fix only if low-risk and well understood)

- MCP tools get_division_leaderboard and get_tournament_details currently return
  "An error occurred invoking …" (observed 2026-12-22). They are the natural read-back for the new tools
  (TournamentsMcpTools.GetDivisionLeaderboardAsync -> ITournamentService.GetDivisionLeaderboardAsync;
  GetTournamentDetailsAsync). Find the root cause and fix if feasible.
- ActiveTournamentService.GetMatchesAsync (src/VolleyballRallyManager.Lib/Services/ActiveTournamentService.cs, ~line 331)
  filters the roundId argument against m.RoundTemplateId instead of m.TournamentRoundId — likely a bug;
  check callers/tests before changing.
- RanksService.UpdateDivisionRanksAsync's final sorting chains two OrderByDescending calls in a row
  (RankingPoints, then TotalPoints), so the first ordering is discarded. Flag it in your summary; do not
  silently change standings logic unless it is clearly a bug.

## Acceptance criteria / verification

1. dotnet build from the repo root passes; run the test project tests/VolleyballRallyManager.Tests
   (see McpToolsTests.cs for the existing MCP-tool test patterns) and add/extend tests covering:
   invalid GUID -> error response; divisionId given; divisionId omitted (all divisions);
   successful response JSON shape; the bulk recalc tool.
2. After deploying/restarting the server, calling MCP update_division_ranks with the test tournament
   (f1b1cbfa-1b15-4858-8288-013aed754f9a) and divisionId 38ec9d9f-b048-4017-ae44-d0519bfcf658 (or with no
   divisionId for both) makes TournamentTeamDivision rows non-zero — the public Teams page shows W-L-D values and
   a Division Rank (which are currently 0), and all 29 tournament teams have MatchesPlayed > 0.
3. Confirm idempotency: calling the tool twice produces the same values (it resets and recomputes).
4. Report back: files changed, new tool name(s) + parameter signature(s), example request/response JSON,
   test results, and any follow-up items.

## Deliverable

- Code changes (MCP tool class(es), DI wiring if a new class, tests).
- A short summary listing the new tool names and how to call them, e.g.
  update_division_ranks {"tournamentId": "…", "divisionId": "…"} (divisionId optional).