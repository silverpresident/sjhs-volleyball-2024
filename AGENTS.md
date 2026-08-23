# AGENTS.md - Instructions for AI Agents & Developers

This repository uses Model Context Protocol (MCP) tools for AI agents to interact with all system functions.

## MCP Server & System Tools Directive
- **Requirement**: All core system functions (Teams, Matches, Tournament Rounds, Bulletins, Announcements, Chat, User Management) **MUST** have corresponding MCP tools.
- **Location**: MCP tool classes are stored in `src/VolleyballRallyManager.Lib/McpTools/`.
- **Grouping**: Keep related tools grouped into separate classes and files (e.g. `TeamsMcpTools.cs`, `MatchesMcpTools.cs`, `TournamentRoundsMcpTools.cs`, `AnnouncementsMcpTools.cs`, `BulletinsMcpTools.cs`, `ChatMcpTools.cs`).
- **User Context & Security**: All tool calls **MUST** execute actions on behalf of the authenticated user. Ensure `IHttpContextAccessor` / user claims are checked so user permissions and ownership are respected.
- **Updates**: When introducing or modifying business logic or endpoints, corresponding MCP tools **MUST** be updated or added accordingly.
