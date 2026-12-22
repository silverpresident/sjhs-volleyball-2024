# Model Context Protocol tools guide

The Volleyball Rally Manager exposes its MCP server at `/mcp`. The full domain inventory is in [MCP-TOOLS.md](MCP-TOOLS.md); this guide describes the transport, identity, and operational behavior shared by all tool groups.

Agents managing tournament data should use the [MCP agent playbook](MCP_AGENT_PLAYBOOK.md), which lists every tool with its inputs, defaults, role notes, effects, and recommended workflows.

The same playbook is exposed to authenticated MCP clients as a static Markdown resource at `volleyball://docs/mcp-agent-playbook` (resource name: **Tournament MCP agent playbook**). Clients can discover it with `resources/list` and retrieve it with `resources/read`. The Markdown is embedded into the library assembly at build time, so deployed servers do not need the repository docs folder at runtime.

## Authentication

### JWT configuration

The OAuth token endpoint requires `Jwt:SecretKey` to sign access tokens. `Jwt:Issuer` must be set to `VolleyballRallyManager`, which is the issuer expected by bearer-token validation. `Jwt:Audience` should be `VolleyballRallyManagerClients`; MCP access tokens use the full deployed `/mcp` URL as their audience.

The appsettings example includes all three settings. Replace its secret placeholder with a unique random value of at least 32 characters for local use. For Azure App Service, configure `Jwt__SecretKey`, `Jwt__Issuer`, and `Jwt__Audience` as application settings, keep the secret out of source control, and use the same key across app instances. A missing `Jwt:SecretKey` causes `/oauth/token` to fail when signing the token. A missing or mismatched issuer can allow token issuance but cause the subsequent `/mcp` request to be rejected.

MCP requests require an authenticated Identity cookie or OAuth bearer token. Public clients use OAuth authorization code with PKCE (S256):

- Protected resource metadata: `/.well-known/oauth-protected-resource`
- Authorization server metadata: `/.well-known/oauth-authorization-server`
- Dynamic client registration: `POST /oauth/register`
- Authorization: `/oauth/authorize`
- Token exchange: `POST /oauth/token`

Client registrations and hashed, short-lived authorization codes are stored in SQL Server (`OAuthClients` and `OAuthAuthorizationCodes`). The former password grant is not supported. Clients must use the browser based authorization flow.

Unauthenticated requests to `/mcp` receive a 401 bearer challenge with `resource_metadata` pointing to the protected-resource document and the `mcp` scope. Cookie authentication must not turn this endpoint's challenge into a login redirect. Browser navigation to `/oauth/authorize` uses the Identity login flow. Protected-resource metadata is available at both `/.well-known/oauth-protected-resource` and the path-suffixed `/.well-known/oauth-protected-resource/mcp`.

After sign-in, `/oauth/complete` displays an explicit consent screen identifying the requesting client ID and the MCP access being requested. The user must select **Authorize** before an authorization code is created. **Decline** returns `access_denied` and the original state to the validated callback. The consent form uses an antiforgery token.

`POST /oauth/register` accepts RFC 7591 snake_case fields, including `client_name`, `redirect_uris`, `grant_types`, `response_types`, and `token_endpoint_auth_method`. A supplied `client_name` is stored and shown on the consent screen. Names are limited to 256 characters. If omitted, the screen identifies the client by its `client_id`. Public clients use `token_endpoint_auth_method: "none"`. Successful registration returns 201 with a generated `client_id`. HTTPS redirect URIs are accepted. HTTP is accepted for `localhost` and `127.0.0.1` loopback callbacks with an explicit port. For loopback callbacks, authorization matching allows the callback port to vary while retaining the registered scheme, host, path, query, and fragment.

Authorization codes are single-use, expire after five minutes, and require a PKCE S256 verifier at the token endpoint. A token is issued for the `/mcp` resource URL and the bearer handler checks its audience against that URL. A supplied `resource` must match the current MCP resource URL.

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

Compile the solution with `dotnet build VolleyballRallyManager.sln`. For changes to MCP authorization, verify unauthenticated and invalid-token `/mcp` requests return 401 with the bearer challenge, then exercise registration, browser authorization, token exchange, and an MCP initialize request. A successful local build does not confirm the Azure-hosted OAuth flow or goose client behavior.
