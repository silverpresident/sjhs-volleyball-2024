# Project Memory

- MCP endpoint: `/mcp`; public clients use OAuth authorization code with PKCE and Identity login. Discovery: `/.well-known/oauth-protected-resource` and `/.well-known/oauth-authorization-server`; registration: `/oauth/register`.
- OAuth client registrations and hashed, expiring authorization codes are stored in SQL Server via `IOAuthFlowService` (`OAuthClients`, `OAuthAuthorizationCodes`).
- MCP OAuth registration uses RFC 7591 snake_case JSON and returns 201; HTTP redirect URIs are limited to loopback hosts, and loopback port changes are allowed during callback matching. `/mcp` bearer challenges return 401 with protected-resource metadata. Access-token audience is the exact `/mcp` resource URL.
- MCP OAuth details and the local-versus-live verification boundary are documented in `docs/MCP_TOOLS_GUIDE.md`.
- MCP tool registration is in `src/VolleyballRallyManager.Lib/Configuration/ServiceCollectionExtensions.cs`; tool classes are in `src/VolleyballRallyManager.Lib/McpTools/`.
- MCP `create_match` resolves its tournament round through `ITournamentRoundService`, copies that round's tournament and division IDs, and rejects a mismatched round template.
- MCP `get_division_leaderboard` returns ordered `TournamentTeamDivision` standings with rank and match/scoring statistics; round standings are exposed separately by tournament round detail tools.
- MCP writes use authenticated Identity IDs and role checks; chat access is checked per room. Results use the `McpJson` success/error envelope. See `docs/MCP-TOOLS.md` and `docs/MCP_TOOLS_GUIDE.md`.
- Division CRUD uses `IDivisionService`/`DivisionService`; deletion is blocked while referenced by tournament divisions, team divisions, or tournament rounds.
- MVC controllers and MCP tools use Lib service interfaces for database and business operations. Match scheduling and updates use `IMatchService`; round setup and assignments use the tournament, division, round-template, tournament-round, and active-tournament services. See `docs/CONTROLLER-SERVICE-BOUNDARY.md`.
- `global.json` selects Microsoft.Testing.Platform for .NET 10 `dotnet test` runs with the xUnit v3 test project.
- MCP-created Identity users have no password set; credentials and password resets are not exposed by MCP tools.
- `DatabaseInitialization.InitializeDatabaseAsync` applies EF Core migrations before seeding. Migration errors propagate and prevent app startup.
- `TournamentService.CreateTournamentAsync` deactivates any other active tournaments when creating an active tournament; `SetActiveTournamentAsync` similarly makes the selected tournament the only active one.
- Tournament `Description` and `RulesMarkdown` are Markdown. MVC display uses `TournamentMarkdown` with raw HTML disabled; active tournament API includes both fields. Admin rules pages are `/Admin/Tournament/Rules/{id}` and `/Admin/Tournament/EditRules/{id}`; MCP `UpdateTournamentRulesAsync` requires Administrator.
- The public `/Updates` page shows up to 25 recent match updates; its optional `cutoffDate` query parameter defaults to one month ago and filters older updates in `IMatchService.GetRecentMatchUpdatesAsync`.
- Tournament awards are managed at `/Admin/TournamentAwards` through `ITournamentAwardService`; create defaults to the active tournament but allows selection, while edit preserves the current tournament. Award MCP create/update allow tournament assignment and require Administrator. Public published awards and completed-round standings appear at `/Tournament/Results`. See `docs/TOURNAMENT_AWARDS.md`.
- Verification on 2026-12-21: solution build succeeded with zero warnings and zero errors, all 13 tests passed, and EF reported no pending model changes. Migration application state was unavailable because LocalDB/SQL Server was unreachable. `docs/PROJECT_VERIFICATION.md` records current test coverage and gaps. Existing tests cover selected behaviors, not every functionality.
