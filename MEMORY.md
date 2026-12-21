# Project Memory

- MCP endpoint: `/mcp`; public clients use OAuth authorization code with PKCE and Identity login. Discovery: `/.well-known/oauth-protected-resource` and `/.well-known/oauth-authorization-server`; registration: `/oauth/register`.
- OAuth client registrations and hashed, expiring authorization codes are stored in SQL Server via `IOAuthFlowService` (`OAuthClients`, `OAuthAuthorizationCodes`).
- MCP tool registration is in `src/VolleyballRallyManager.Lib/Configuration/ServiceCollectionExtensions.cs`; tool classes are in `src/VolleyballRallyManager.Lib/McpTools/`.
- MCP writes use authenticated Identity IDs and role checks; chat access is checked per room. Results use the `McpJson` success/error envelope. See `docs/MCP-TOOLS.md` and `docs/MCP_TOOLS_GUIDE.md`.
- Division CRUD uses `IDivisionService`/`DivisionService`; deletion is blocked while referenced by tournament divisions, team divisions, or tournament rounds.
- MCP-created Identity users have no password set; credentials and password resets are not exposed by MCP tools.
- `DatabaseInitialization.InitializeDatabaseAsync` applies EF Core migrations before seeding. Migration errors propagate and prevent app startup.
