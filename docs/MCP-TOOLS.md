# MCP tools

The MCP endpoint is `/mcp` and requires an authenticated cookie or bearer token. Tool mutations use role checks and record the caller's stable Identity user ID where the service supports audit fields. Chat operations check room access against the caller's roles.

Tool results introduced through `McpJson` use `{ "success": true, "data": ... }` or `{ "success": false, "error": "..." }`. Existing tools are being migrated toward this envelope; callers should currently inspect each tool's documented output because older operations retain their original response shapes.

## Domains

- Teams: list, get, create, update, delete.
- Tournaments: list, get active, create, update, activate, inspect divisions and teams, add/remove divisions and teams.
- Tournament rounds: list/details/contents, create first and next rounds, select teams, generate matches, finalize and unfinalize.
- Matches: list/details, score and court updates, disputes, start/finish, officials, schedule, sets and set scores.
- Announcements: queue, create, call, hide/restore, defer, reannounce, history, delete.
- Bulletins: list/get/create/update/delete and visibility.
- Chat: public and personal room lists, recent messages, send, read state and unread count.
- User management: administrator-only list/search, inspect roles, add/remove roles, enable/disable accounts.

User administration is intentionally limited to existing Identity operations. Password reset and credential changes remain in the Identity UI and are not exposed as MCP tools.
