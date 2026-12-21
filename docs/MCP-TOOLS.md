# MCP tools

The MCP endpoint is `/mcp` and uses OAuth authorization code with PKCE for MCP clients. Discovery is published at `/.well-known/oauth-protected-resource` and `/.well-known/oauth-authorization-server`; public clients register through `POST /oauth/register`. Authorization uses the existing Identity login and bearer tokens authenticate MCP requests. Tool mutations use role checks and record the caller's stable Identity user ID where the service supports audit fields. Chat operations check room access against the caller's roles.

OAuth clients are persisted in SQL Server's `OAuthClients` table. Hashed, single-use authorization codes expire after five minutes and are persisted in `OAuthAuthorizationCodes`. EF Core migrations are applied at startup before seeding; the application fails startup if migration application fails. See [MCP_TOOLS_GUIDE.md](MCP_TOOLS_GUIDE.md) for endpoint details.

Tool results introduced through `McpJson` use `{ "success": true, "data": ... }` or `{ "success": false, "error": "..." }`. Existing tools are being migrated toward this envelope; callers should currently inspect each tool's documented output because older operations retain their original response shapes.

## Domains

- Teams: list, get, create, update, delete, and generate sample teams.
- Divisions: list, get, create, update, delete (only when unused), and associate to tournaments.
- Active tournament: summary/counts, available teams/divisions, filtered and recent matches, next match time, team assignment updates.
- Round templates: list, get, create, and update.
- Tournaments: list, get active/details, create, update, activate, inspect divisions and teams, add/remove divisions and teams, view division teams/leaderboard and round details, and recalculate team statistics.
- Tournament rounds: list/details/contents, create first and next rounds, assign/select/manual-set teams, check readiness, generate matches, inspect qualifying/playoff candidates, finalize/unfinalize, and delete all rounds for a tournament.
- Matches: list/details/by-state, create/delete, score/court/official/schedule updates, disputes, start/finish, match events and availability, set lifecycle and scores, match-called checks, resequencing, and administrator-only tournament-wide deletion.
- Announcements: queue/all/by-tag, create/update/call, title duplicate check, hide/restore, defer, reannounce, history, and delete.
- Bulletins: list/recent/get/create/update/delete and visibility.
- Chat: public and personal room lists, room/message details, room create/delete, direct rooms, membership operations, recent/paginated messages, send, mute, read state, and unread count.
- User management: administrator-only list/search, create external-sign-in accounts, update email/roles/enabled state, inspect and manage roles and claims.

User creation through MCP does not set a password; users must use supported external sign-in or the existing account recovery flow. Password reset and credential changes remain in the Identity UI and are not exposed as MCP tools.
