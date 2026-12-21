# Project verification and test coverage

**Checked:** December 21, 2026

## Verification results

- `dotnet build VolleyballRallyManager.sln` succeeds with zero warnings and zero errors after nullable handling and test cancellation-token warnings were corrected.
- `dotnet test VolleyballRallyManager.sln` passes all 13 tests.
- EF Core reports no pending model changes compared with `ApplicationDbContextModelSnapshot.cs`. The latest migration is `20261221080604_AddOAuthFlowStorage`, so no additional migration was generated during this check.
- Migration discovery succeeds. Applied migration status could not be read because no SQL Server LocalDB runtime is available in the environment. Database deployment state remains unverified.

## Existing automated test coverage

The test project currently has 13 tests across these areas:

- Division creation, update, deletion, and a referenced-division deletion guard
- Match chronological/custom resequencing and schedule filtering/ordering
- Match update persistence of editable fields
- Representative MCP reads and team creation
- OAuth token exchange for valid and invalid authorization codes

These tests provide useful coverage for selected service and integration behaviors. They do not establish that every functionality is tested, and the project does not currently meet a verified 70% business-logic coverage target.

## Main coverage gaps

There are no dedicated tests yet for most services, including tournament and tournament-round progression, round ranking, team generation, active tournament selection, groups, bulletins, announcements, chat authorization/member management, and the OAuth flow service. Most MVC controllers, public API endpoints, SignalR behavior, and Blazor public display behavior also lack integration/component tests. The MCP suite covers representative tool groups rather than all registered operations and authorization paths.

Prioritize tests around tournament-round generation/ranking, authorization boundaries, match score notifications, and controller/API validation. Add tests alongside each new or modified functionality and run the full commands above.

## Reproducing EF checks

```bash
dotnet ef migrations list --project src/VolleyballRallyManager.Lib --startup-project src/VolleyballRallyManager.App
dotnet ef migrations has-pending-model-changes --project src/VolleyballRallyManager.Lib --startup-project src/VolleyballRallyManager.App
```

The migration list can display migration names without a reachable database, but it cannot confirm which migrations have been applied. Run against a configured SQL Server instance to verify deployment state.
