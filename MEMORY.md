# Project Memory

- MCP endpoint: `/mcp`; public clients use OAuth authorization code with PKCE and Identity login.
- OAuth discovery: `/.well-known/oauth-protected-resource` and `/.well-known/oauth-authorization-server`; client registration uses `/oauth/register`.
- OAuth client registrations and hashed, expiring authorization codes are stored in SQL Server via `IOAuthFlowService` (`OAuthClients`, `OAuthAuthorizationCodes`).
- `DatabaseInitialization.InitializeDatabaseAsync` applies EF Core migrations before seeding. Migration errors propagate and prevent app startup.
- MCP OAuth and tool details are documented in `docs/MCP_TOOLS_GUIDE.md` and `docs/MCP-TOOLS.md`.
