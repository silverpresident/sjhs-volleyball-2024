# MCP Audit Remediation Plan

**Source:** `plans/Volleyball_MCP_Import_Audit_Report.md` (2026-12-22)
**Status:** Proposed work plan; audit observations are treated as findings to verify, not implementation instructions.

## Goal

Correct reproducible MCP tool defects, make response contracts predictable, and safely clean up the audit artifacts. Preserve existing authorization boundaries and keep tool descriptions/playbook documentation aligned with behavior.

## Phase 1: Reproduce and establish focused coverage

Before changing behavior, add focused service/tool tests (or extend existing coverage) for the seven broken/unreliable tools and response inconsistencies. Confirm against the current code and a disposable database, including whether the reported failures are application errors, validation errors, or transport failures. Do not exercise destructive tools against the imported tournament.

## Phase 2: Scheduling and round correctness — highest priority

1. **Round generation grouping** — inspect `TournamentRoundService.GenerateRoundRobinMatches` and how `GroupGenerationStrategy`/group assignments are established. Ensure generation respects populated `GroupName` assignments and does not silently create cross-group fixtures. Define behavior for empty or inconsistent group assignments. Verify 13 teams split into the intended zones produces 36 matches, with no cross-group pairings.
2. **Next-round creation** — inspect `CreateNextRoundAsync` validation and template/previous-round compatibility. Return actionable validation errors through MCP instead of opaque server failures. Verify valid semi-final, final, and placement-round creation, including playoff progression and the round's displayed name.
3. **Next match start time** — change `ActiveTournamentService.GetNextMatchStartTimeAsync` to select the earliest eligible upcoming match (with explicit policy for overdue and completed matches), rather than ordering descending and using the latest match. Fix the no-match fallback where `AddHours(9)` is currently discarded. Verify with past, future, finished, and empty schedules.
4. **Active tournament divisions** — trace `UpdateTournamentDivisionsAsync` and persistence/constraints; validate IDs and tournament context and make replacement atomic. Return clear errors for invalid or conflicting IDs. Verify exact association replacement and no partial updates.

## Phase 3: Match lifecycle and safe deletion

1. **Delete finished/disputed match** — inspect dependent set/update rows, FK delete behavior, and service exception handling. Decide and document whether deletion should cascade or be rejected with a clear domain message; avoid bypassing audit/history rules. Verify unstarted, finished, and disputed cases.
2. **Start match/current set contract** — make `start_match` create or activate set 1 as part of the lifecycle transition, or change its response/description to make the required follow-up explicit. Prefer one consistent atomic operation. Verify immediate `get_current_set` after start.
3. **No active set response** — return a successful empty/null result for a valid match with no active set; keep malformed IDs and missing matches as errors. Update playbook guidance.
4. **Match details projection** — include `RefereeName`, `ScorerName`, and `IsDisputed` in `get_match_details`, matching the update/read tool contract.
5. **Round team response count** — report the actual resulting round-team count (or an explicitly named `addedCount`) rather than echoing submitted ID count. Cover duplicates and already-assigned IDs.

## Phase 4: Statistics and bulletin contract

1. **Leaderboard** — reproduce the generic error with the reported tournament IDs and inspect both MCP serialization and EF query/materialization. Return a JSON-safe projection with rank, team identity, and standings fields; verify empty and populated divisions and tournament scoping.
2. **Division-rank response** — project team name and ID explicitly in `update_division_ranks`; ensure rank order and statistics remain unchanged.
3. **Bulletin `Routine` priority** — inspect `BulletinPriority` enum values and persistence conversion. Make accepted values match the tool description, including create and update paths; test case-insensitive inputs and invalid values.

## Phase 5: Observability, cleanup, and docs

- Review the one-off 502 and stale read-after-write observations with logs/transport traces. Treat them as infrastructure or consistency findings unless reproducible in app code; do not add retries that could duplicate writes without idempotency.
- Add structured logging/error translation at MCP boundaries where expected service exceptions currently become generic tool failures. Preserve useful diagnostics in server logs without exposing internals to clients.
- Provide an authorized admin cleanup path or documented manual procedure for the disputed audit match, orphaned audit round template, and disabled audit user. First inspect references and related records; do not remove these records automatically as part of unrelated fixes.
- Update `docs/MCP_AGENT_PLAYBOOK.md`, `docs/MCP-TOOLS.md`, relevant API/tool descriptions, and project memory after behavior changes.

## Acceptance criteria

- Each reproducible defect above has a focused regression test at the service or MCP boundary.
- Round generation respects groups and produces expected fixture counts; next-round creation handles supported progression paths with useful errors.
- Match lifecycle reads are coherent immediately after start, and match detail/round-team/rank responses contain accurate documented values.
- Division leaderboard and active-division replacement work for populated, empty, invalid, and scoped cases.
- Bulletin priority values match the documented accepted set.
- Any deletion semantics are explicit, tested, and safe for dependent data.
- Playbook and tool documentation match actual signatures, defaults, response shapes, and side effects.

## Suggested delivery order

Phase 1 first, then Phases 2–4 as separate reviewable changes, followed by Phase 5 documentation and artifact handling. The scheduling defects can create incorrect tournament fixtures, so they should be fixed before importing or generating further rounds. Production or live-tournament cleanup should be handled separately after reviewing the exact records and references.

## Implementation status — 2026-12-22

Implemented in the current working branch:

- Round-robin generation applies configured group assignment when group names are blank, preserves existing assignments, validates schedule inputs, and has a 13-team/two-group regression test (36 fixtures, no cross-group matches).
- Next-round creation validates tournament/division/template existence and previous-round ownership; domain validation errors are returned as MCP error envelopes.
- Next-match time selects the earliest future unfinished match, fixes the ignored 9:00 fallback, and suggests a future slot when schedules are empty or stale.
- Active-tournament division replacement validates IDs, collapses duplicates, and adds/removes only the differences.
- Match start creates set 1; current-set reads return null when a valid match has no current set; match details include referee, scorer, and dispute state.
- Match deletion explicitly removes its match update and set rows; round-team append avoids duplicate assignments and reports resulting and added counts.
- Division-rank reads load team navigation data; leaderboard output uses a flat JSON-safe projection.
- Bulletin priority enum now accepts the documented values while preserving legacy values.
- Playbook guidance and regression tests were updated. Test run passed: 27 passed, 0 failed.
- Phase 1 non-bulletin regression coverage was extended on 2026-12-22 for finished/disputed deletion with dependent rows, invalid active-division replacement, compatible/incompatible next-round creation, match-detail officials/dispute fields, empty current-set responses, round-team counts, and leaderboard/division-rank identity fields. Test run passed: 35 passed, 0 failed.

Still pending:

- Reproduce the reported finished/disputed match deletion against the target SQL Server and verify the explicit child cleanup there.
- Run the new deletion regression against a disposable SQL Server database; LocalDB tooling and a SQL Server service were unavailable in the implementation environment.
- Investigate stale read-after-write and HTTP 502 observations using deployed transport/server traces; no application retry was added because writes are not idempotency-protected.
- Audit artifact cleanup remains a separate data operation. The target database must be reachable and the exact match, template, and disabled user references reviewed before deleting records. No audit data has been removed by this implementation pass.
