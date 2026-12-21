# Model Context Protocol (MCP) Tools Guide

This guide describes all Model Context Protocol (MCP) server endpoints and system tools provided by ST JAGO Volleyball Rally Manager.

MCP Server Endpoint: `/mcp`
Authentication: OAuth 2.1 authorization code with PKCE (JWT Bearer token via `Authorization: Bearer <token>`). MCP clients can discover the authorization server and register automatically through the OAuth metadata endpoints.

---

## Authentication & Token Acquisition

### OAuth discovery

- Protected resource metadata: `/.well-known/oauth-protected-resource`
- Authorization server metadata: `/.well-known/oauth-authorization-server`
- Dynamic client registration: `POST /oauth/register`
- Authorization: `/oauth/authorize` (uses the existing Identity login)
- Token exchange: `POST /oauth/token` (authorization code + PKCE S256)

MCP clients should use their built-in OAuth flow. The former password grant is removed; MCP clients must not collect or send the user's site password directly.

Client registrations and hashed, short-lived authorization codes are stored in SQL Server (`OAuthClients` and `OAuthAuthorizationCodes`). The app applies pending EF Core migrations during startup before database seeding; startup fails if a migration cannot be applied.

---

## System Tools Directory

Tool classes are organized by domain under `src/VolleyballRallyManager.Lib/McpTools/`.

---

### 1. Teams Tools (`TeamsMcpTools`)

#### `get_teams`
- **Description**: Retrieves all teams registered in the tournament system.
- **Parameters**: None
- **User Context**: Logs calling user.

#### `get_team_by_id`
- **Description**: Retrieves details for a specific team by ID.
- **Parameters**:
  - `teamId` (string, required): Team GUID.

#### `create_team`
- **Description**: Creates a new team.
- **Parameters**:
  - `name` (string, required): Team name.
  - `school` (string, required): School or organization name.
  - `color` (string, optional, default "Green/Gold"): Team color.
  - `logoUrl` (string, optional): Logo URL.
- **User Context**: Sets `CreatedBy` to the authenticated user.

#### `update_team`
- **Description**: Updates team details.
- **Parameters**:
  - `teamId` (string, required): Team GUID.
  - `name` (string, required): Updated name.
  - `school` (string, required): Updated school name.
  - `color` (string, required): Updated color.
- **User Context**: Sets `UpdatedBy` to the authenticated user.

#### `delete_team`
- **Description**: Deletes a team.
- **Parameters**:
  - `teamId` (string, required): Team GUID to delete.

---

### 2. Matches Tools (`MatchesMcpTools`)

#### `get_matches`
- **Description**: Retrieves all matches.
- **Parameters**: None

#### `get_match_details`
- **Description**: Gets details for a specific match.
- **Parameters**:
  - `matchId` (string, required): Match GUID.

#### `update_match_score`
- **Description**: Updates home and away team scores.
- **Parameters**:
  - `matchId` (string, required): Match GUID.
  - `homeScore` (int, required): Home team score.
  - `awayScore` (int, required): Away team score.
- **User Context**: Logs score update on behalf of the user.

#### `assign_court`
- **Description**: Assigns court location.
- **Parameters**:
  - `matchId` (string, required): Match GUID.
  - `courtLocation` (string, required): Court location/number.

#### `dispute_match`
- **Description**: Raises a dispute flag for a match.
- **Parameters**:
  - `matchId` (string, required): Match GUID.

---

### 3. Tournament Rounds Tools (`TournamentRoundsMcpTools`)

#### `get_tournament_rounds`
- **Description**: Retrieves tournament rounds for a tournament and optional division.
- **Parameters**:
  - `tournamentId` (string, required): Tournament GUID.
  - `divisionId` (string, optional): Division GUID.

#### `get_tournament_round_details`
- **Description**: Gets details for a tournament round.
- **Parameters**:
  - `roundId` (string, required): Tournament Round GUID.

#### `finalize_tournament_round`
- **Description**: Finalizes and locks a tournament round.
- **Parameters**:
  - `roundId` (string, required): Tournament Round GUID.
- **User Context**: Performed on behalf of the authenticated user.

---

### 4. Announcements Tools (`AnnouncementsMcpTools`)

#### `get_announcements`
- **Description**: Retrieves queued announcements in priority sequence.
- **Parameters**: None

#### `create_announcement`
- **Description**: Creates a new announcement.
- **Parameters**:
  - `title` (string, required): Announcement title.
  - `content` (string, required): Content (Markdown supported).
  - `priority` (string, default "Info"): Routine, Info, Urgent.
  - `tag` (string, optional): Tag or category.
  - `repeatCount` (int, default 1): Number of repeat calls.
- **User Context**: Sets `CreatedBy` to the authenticated user.

#### `call_announcement`
- **Description**: Triggers an announcement call on the board.
- **Parameters**:
  - `announcementId` (string, required): Announcement GUID.

---

### 5. Bulletins Tools (`BulletinsMcpTools`)

#### `get_bulletins`
- **Description**: Retrieves active bulletins.
- **Parameters**: None

#### `create_bulletin`
- **Description**: Creates a new public bulletin.
- **Parameters**:
  - `content` (string, required): Markdown content.
  - `priority` (string, default "Info"): Routine, Info, High, Urgent.
- **User Context**: Sets `CreatedBy` to the authenticated user.

#### `update_bulletin`
- **Description**: Updates an existing bulletin.
- **Parameters**:
  - `bulletinId` (string, required): Bulletin GUID.
  - `content` (string, required): Updated Markdown content.
  - `priority` (string, default "Info"): Priority level.
  - `isVisible` (bool, default true): Visibility status.

#### `delete_bulletin`
- **Description**: Deletes a bulletin.
- **Parameters**:
  - `bulletinId` (string, required): Bulletin GUID.

---

### 6. Chat Tools (`ChatMcpTools`)

#### `get_chat_rooms`
- **Description**: Retrieves public chat rooms.
- **Parameters**: None

#### `get_recent_chat_messages`
- **Description**: Retrieves recent messages from a chat room.
- **Parameters**:
  - `roomId` (string, required): Chat Room GUID.
  - `count` (int, default 50): Number of messages.

#### `send_chat_message`
- **Description**: Sends a message to a chat room.
- **Parameters**:
  - `roomId` (string, required): Chat Room GUID.
  - `content` (string, required): Message text.
- **User Context**: Sent with the authenticated user's ID and name.
