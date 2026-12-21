# Model Context Protocol tools guide

The Volleyball Rally Manager exposes its MCP server at `/mcp`. The full domain inventory is in [MCP-TOOLS.md](MCP-TOOLS.md); this guide describes the transport, identity, and operational behavior shared by all tool groups.

## Authentication

MCP requests require an authenticated Identity cookie or OAuth bearer token. Public clients use OAuth authorization code with PKCE (S256):

- Protected resource metadata: `/.well-known/oauth-protected-resource`
- Authorization server metadata: `/.well-known/oauth-authorization-server`
- Dynamic client registration: `POST /oauth/register`
- Authorization: `/oauth/authorize`
- Token exchange: `POST /oauth/token`

Client registrations and hashed, short-lived authorization codes are stored in SQL Server (`OAuthClients` and `OAuthAuthorizationCodes`). The former password grant is not supported. Clients must use the browser based authorization flow.

Tool calls require an authenticated HTTP context and a stable Identity user ID. Administrative and operational mutations check the caller's roles. Chat room and message access is checked using the authenticated user's ID and role claims. A request without the expected identity or role is rejected by the tool or MCP endpoint.

## Tool groups

Tool classes live in `src/VolleyballRallyManager.Lib/McpTools/` and are registered in `ServiceCollectionExtensions`.

- **Teams** (`TeamsMcpTools`): team listing, lookup, CRUD, and administrator-only sample generation.
- **Divisions** (`DivisionsMcpTools`): division listing, lookup, CRUD, and protection against deleting divisions still used by tournaments, teams, or rounds. CRUD uses `IDivisionService`.
- **Active tournament** (`ActiveTournamentMcpTools`): active tournament summary and counts, available teams/divisions, filtered and recent matches, next match time, and team/division assignments.
- **Tournaments** (`TournamentsMcpTools`): tournament CRUD and activation; tournament divisions, teams and matches; leaderboard and detailed views; and team statistic recalculation.
- **Round templates** (`RoundTemplatesMcpTools`): list, lookup, create, and update templates.
- **Tournament rounds** (`TournamentRoundsMcpTools`): round creation, team assignment and selection, match generation, readiness and qualification queries, contents, finalization, unfinalization, and tournament round cleanup.
- **Matches** (`MatchesMcpTools`): match CRUD and state queries; scoring, schedule, court and official updates; match events and availability; set score and lifecycle operations; resequencing; and administrator-only tournament match cleanup.
- **Announcements** (`AnnouncementsMcpTools`): queue and history reads; create, update, call, hide/restore, defer, reannounce and delete; tag search and duplicate-title checks.
- **Bulletins** (`BulletinsMcpTools`): list, recent and individual reads; create, update, visibility changes, and delete.
- **Chat** (`ChatMcpTools`): room and message reads, public and personal room lists, direct rooms, room and membership administration, pagination, sending, mute, read state, and unread counts.
- **User management** (`UserManagementMcpTools`): administrator-only user listing/search, create/update, role and claim management, and account enable/disable.

## Response format and input rules

Tools return JSON text in a consistent envelope:

```json
{ "success": true, "data": {} }
```

Errors use:

```json
{ "success": false, "error": "Description" }
```

The `data` shape depends on the operation and is documented in tool descriptions. Tools validate GUIDs and enum values instead of silently substituting defaults. Message and list counts are capped by each tool. Operations that delete a tournament's matches or rounds require the Administrator role.

MCP-created Identity users have no password set. Password reset and credential changes remain in the Identity account flow; MCP does not return or transmit temporary passwords.

## Verification

Compile the solution with `dotnet build VolleyballRallyManager.sln`. MCP authorization behavior, tool discovery, and service calls should also be covered by focused integration tests when modifying this surface.
