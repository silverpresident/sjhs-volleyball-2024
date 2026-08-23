# MCP Server & Tools Implementation Plan

This plan tracks the addition and maintenance of Model Context Protocol (MCP) server endpoints and tools in the ST JAGO Volleyball Rally Manager project.

## Project Goal
Provide an authenticated MCP Server in `VolleyballRallyManager.App` that exposes system functions as MCP tools, performing actions on behalf of the authenticated user using OAuth 2.0 / JWT tokens.

---

## Sprint Breakdown

### Sprint 1: Infrastructure & Documentation Setup
- [x] Create project plan file (`plans/mcp-server-plan.md`) and update `AGENTS.md` instructions.
- [x] Add `ModelContextProtocol.AspNetCore` package reference.
- [x] Configure `HttpContextAccessor` and MCP endpoint authentication middleware.

### Sprint 2: Tool Development & Domain Grouping
Group related tools into separate classes and files under `src/VolleyballRallyManager.Lib/McpTools/`:
- [x] `TeamsMcpTools.cs`: Get/Create/Update/Delete teams tools.
- [x] `MatchesMcpTools.cs`: Get/Update match scores, assign courts, and handle disputes.
- [x] `TournamentRoundsMcpTools.cs`: Get/Create/Generate next round/Finalize tournament rounds.
- [x] `AnnouncementsMcpTools.cs`: Manage announcements queue and call board.
- [x] `BulletinsMcpTools.cs`: Get/Create/Update/Delete bulletins.
- [x] `ChatMcpTools.cs`: Fetch chat rooms/messages and send messages.

### Sprint 3: OAuth 2.0 Integration, Testing & Final Verification
- [x] Register all MCP tools with DI in `ServiceCollectionExtensions.cs`.
- [x] Configure OAuth 2.0 / JWT JwtBearer scheme and token endpoint in `OAuthController.cs`.
- [x] Configure MCP endpoint mapping in `Program.cs` with JwtBearer / Cookie authorization.
- [x] Document all MCP tools in `docs/MCP_TOOLS_GUIDE.md`.
- [x] Create unit tests in `tests/VolleyballRallyManager.Tests/` for MCP tool classes and OAuth controller.
- [x] Perform `dotnet test` and system-wide verification (All 7 unit tests passed).

---

## Status Log
- **Phase 1 Initialization**: Plan created, Sprint 1 started.
- **Phase 2 Development**: System tools created across 6 domain classes.
- **Phase 3 Completion**: OAuth 2.0 controller, JWT authentication, documentation, and unit tests completed. All tests passing.
