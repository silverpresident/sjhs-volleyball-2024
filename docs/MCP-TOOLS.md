# MCP tool catalog

The MCP endpoint is `/mcp`. Authentication, authorization, response envelopes, and OAuth setup are documented in [MCP_TOOLS_GUIDE.md](MCP_TOOLS_GUIDE.md).

For the complete tool-by-tool reference, parameter defaults, recommended workflows, and side-effect guidance for agents, see the [MCP agent playbook](MCP_AGENT_PLAYBOOK.md). Keep it updated whenever a registered tool changes.

MCP tool implementations call service interfaces for application operations and do not use `ApplicationDbContext` directly. See [Controller and MCP Service Boundary](CONTROLLER-SERVICE-BOUNDARY.md) for the service ownership rule and test command.

## Tool groups

- **Teams** (`TeamsMcpTools`): list, get, create, update, delete, and generate sample teams.
- **Divisions** (`DivisionsMcpTools`): list, get, create, update, delete when unused, and associate with tournaments.
- **Active tournament** (`ActiveTournamentMcpTools`): summary/counts, available teams/divisions, filtered and recent matches, next match time, and team/division assignment updates.
- **Tournaments** (`TournamentsMcpTools`): list, get active/details, create, update, activate, update Markdown rules (Administrator only), inspect divisions/teams/matches, division team listings and leaderboard standings with match and scoring statistics, and recalculate team statistics.
- **Round templates** (`RoundTemplatesMcpTools`): list, get, create, and update.
- **Tournament rounds** (`TournamentRoundsMcpTools`): list/details/contents, create first and next rounds, assign/select/manual-set teams, check readiness, generate matches, inspect qualifying/playoff candidates, finalize/unfinalize, and delete all rounds for a tournament.
- **Tournament awards** (`TournamentAwardsMcpTools`): administrator-only list (including internal notes), create, update, and delete awards. Public award display is limited to published awards for the active tournament on `/Tournament/Results`.
- **Matches** (`MatchesMcpTools`): list/details/by-state, create/delete, score/court/official/schedule updates, disputes, start/finish, match events and availability, set lifecycle and scores, match-called checks, resequencing, and administrator-only tournament-wide deletion. Match creation derives `TournamentId` and `DivisionId` from the persisted tournament round in `MatchService`, checks the round template, assigns the next tournament match number, and returns the saved ownership IDs.
- **Announcements** (`AnnouncementsMcpTools`): queue/all/by-tag, create/update/call, title duplicate check, hide/restore, defer, reannounce, history, and delete.
- **Bulletins** (`BulletinsMcpTools`): list/recent/get/create/update/delete and visibility.
- **Chat** (`ChatMcpTools`): public and personal room lists, room/message details, room create/delete, direct rooms, membership operations, recent/paginated messages, send, mute, read state, and unread count.
- **User management** (`UserManagementMcpTools`): administrator-only list/search, create/update, role and claim operations, and enable/disable accounts.

MCP-created users have no password set. They must use supported external sign-in or the existing account recovery flow. Password reset and credential changes are not exposed as MCP tools.
