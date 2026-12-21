# Model Context Protocol (MCP) Integration - Sprint Plan & Execution Log

This document outlines the sprint plan, system tools directory, and execution status for MCP tool integration in the ST JAGO Volleyball Rally Manager project.

---

## Architecture Overview

1. **MCP Server Integration**:
   - Built on `ModelContextProtocol.AspNetCore` v2.2.0.
   - Endpoint: `/mcp` mapped in `Program.cs`.
2. **OAuth 2.1 & Token Authentication**:
   - Protected resource and authorization server metadata are published under `/.well-known/`.
   - Public MCP clients use dynamic registration and authorization code with PKCE through `/oauth/register`, `/oauth/authorize`, and `/oauth/token`.
   - `OAuthClients` and hashed, five-minute `OAuthAuthorizationCodes` are persisted through `IOAuthFlowService` in SQL Server.
   - MCP requests accept Identity cookies or validated OAuth JWT bearer tokens.
   - EF Core migrations run before database seeding at startup; migration failure stops startup.
3. **User Context Execution**:
   - MCP tools access `IHttpContextAccessor` to retrieve the authenticated user's `ClaimsPrincipal` (`User.Identity.Name`, `ClaimTypes.NameIdentifier`, `ClaimTypes.Role`).
   - Audit fields (`CreatedBy`, `UpdatedBy`) and authorization checks execute strictly on behalf of the calling user.
4. **Tool Organization**:
   - Stored in `src/VolleyballRallyManager.Lib/McpTools/`.
   - Grouped logically by domain into dedicated files.

---

## Sprint Breakdown

### Sprint 1: Infrastructure, Authentication & Endpoint Configuration
- **Status**: [x] Completed
- **Deliverables**:
  - Implement `/oauth/token` and `/oauth/authorize` in `OAuthController.cs`.
  - Configure JWT Bearer authentication in `AuthenticationExtensions.cs`.
  - Map `/mcp` endpoint with dual authentication policy in `Program.cs`.

### Sprint 2: Core Domain MCP Tools Development
- **Status**: [x] Completed
- **Deliverables**:
  - **Teams Tools** (`TeamsMcpTools.cs`): `get_teams`, `get_team_by_id`, `create_team`, `update_team`, `delete_team`.
  - **Matches Tools** (`MatchesMcpTools.cs`): `get_matches`, `get_match_details`, `update_match_score`, `assign_court`, `dispute_match`.
  - **Tournament Rounds Tools** (`TournamentRoundsMcpTools.cs`): `get_tournament_rounds`, `get_tournament_round_details`, `finalize_tournament_round`.

### Sprint 3: Communication & Queue MCP Tools Development
- **Status**: [x] Completed
- **Deliverables**:
  - **Announcements Tools** (`AnnouncementsMcpTools.cs`): `get_announcements`, `create_announcement`, `call_announcement`.
  - **Bulletins Tools** (`BulletinsMcpTools.cs`): `get_bulletins`, `create_bulletin`, `update_bulletin`, `delete_bulletin`.
  - **Chat Tools** (`ChatMcpTools.cs`): `get_chat_rooms`, `get_recent_chat_messages`, `send_chat_message`.

### Sprint 4: Documentation, Verification & Guidelines Integration
- **Status**: [x] Completed
- **Deliverables**:
  - Comprehensive MCP tool documentation in `docs/MCP_TOOLS_GUIDE.md`.
  - Directive added to `AGENTS.md` specifying mandatory MCP tools for all core system functions.
  - Automated unit tests in `VolleyballRallyManager.Tests/McpToolsTests.cs` verifying MCP tools operation and user context propagation.

---

## Verification Summary
- **Compilation**: `dotnet build` passes with 0 errors.
- **Unit Tests**: `dotnet test` passes 9/9 tests cleanly, including all MCP tool tests.
