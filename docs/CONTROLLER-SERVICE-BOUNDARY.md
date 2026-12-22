# Controller and MCP service boundary

Controllers and MCP tools call service interfaces for application operations. They do not receive or query `ApplicationDbContext`. Services in `VolleyballRallyManager.Lib/Services` own database queries, updates, and transaction boundaries.

The admin controllers use the following service areas:

- Match scheduling, scoring, match updates, and deletion use `IMatchService`.
  - The public updates page (`/Updates`) shows up to 25 recent updates and accepts an optional `cutoffDate` query parameter. It defaults to one month ago; updates created before the cutoff are excluded by `GetRecentMatchUpdatesAsync`.
- Tournament, division, round-template, and tournament-round data use `ITournamentService`, `IDivisionService`, `IRoundService`, and `ITournamentRoundService`.
- Active tournament team assignment and seeding persistence use `IActiveTournamentService`.
- Public dashboard and schedule actions use active-tournament, bulletin, tournament, and match services.

MCP tools use the same service interfaces as the application controllers. Tool classes obtain authenticated user context through `McpToolBase` and apply role or ownership checks before writes. See [MCP Tool Catalog](MCP-TOOLS.md) for the operation list.

## Tests

Service behavior is tested in `tests/VolleyballRallyManager.Tests`. Current coverage includes division creation, update, deletion guards, match schedule filtering and ordering, match update persistence, match resequencing, MCP authorization and response behavior, and OAuth token issuance.

The repository `global.json` selects Microsoft.Testing.Platform for `dotnet test`, which is required by the xUnit v3 test project on .NET 10.

Run the suite from the repository root with:

```powershell
dotnet test
```
