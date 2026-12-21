# MCP integration status

## Architecture

- The MCP server is mapped at `/mcp` and registered through `ServiceCollectionExtensions`.
- Public MCP clients use OAuth authorization code with PKCE. Discovery is at `/.well-known/oauth-protected-resource` and `/.well-known/oauth-authorization-server`; dynamic registration is `POST /oauth/register`.
- OAuth clients and hashed, short-lived authorization codes are persisted through `IOAuthFlowService`.
- MCP calls require an authenticated Identity principal. Mutations apply role checks, use stable user IDs for audit where supported, and chat operations check room access.

## Tool coverage

The original team, match, tournament-round, announcement, bulletin, and chat tool groups have been expanded. MCP also exposes active tournament, tournament administration, division CRUD, round template, and user management operations. Consult [MCP-TOOLS.md](MCP-TOOLS.md) for the current domain inventory and [MCP_TOOLS_GUIDE.md](MCP_TOOLS_GUIDE.md) for shared behavior.

MCP-created users have no password set. Password reset and credential changes remain in the Identity account flow.

## Verification

- `dotnet build VolleyballRallyManager.sln --no-restore` succeeds with 0 errors; the build reports 20 nullable warnings in existing app views/controllers.
- Tests were not run as part of the latest MCP documentation and implementation pass.
