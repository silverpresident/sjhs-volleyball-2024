# MCP agent playbook

This is the operating reference for agents managing a tournament through `/mcp`. It lists every registered tool by its MCP name (the method name in `snake_case`) and gives the recommended order for common tasks. Tool inputs and output data are JSON; every tool returns the shared `{ "success": true, "data": ... }` or `{ "success": false, "error": "..." }` envelope. IDs are GUID strings unless stated otherwise. For authentication and role gates, see [MCP_TOOLS_GUIDE.md](MCP_TOOLS_GUIDE.md).

## How to work safely

1. Start with `get_active_tournament` or `get_active_tournament_summary` to identify the current tournament. If there is none, use `get_tournaments` and inspect before creating or activating anything.
2. Read before writing: retrieve the current team, division, round, match, announcement, or award first. Use returned IDs; do not guess IDs or enum values.
3. For round setup, confirm tournament divisions and team assignments, inspect round templates, create the round, assign/choose teams, check readiness, then generate matches. Preserve the returned round ID for all later calls.
4. For scores, read the match and its sets, update the set score, apply the appropriate set action, and check match state/results. Recalculate team statistics when needed.
5. Use destructive tools only when the requested scope is explicit. `delete_all_tournament_matches` and `delete_tournament_rounds` remove whole collections. `delete_match`, `delete_team`, `delete_division`, and award/announcement/bulletin deletion remove individual records.
6. Check the `success` field before continuing. An error envelope means the requested operation did not succeed; report the error and do not assume partial success unless its message says otherwise.

## Tool reference

The names below are the actual MCP tool names. Parameters in brackets are optional and show their defaults where useful. Dates are ISO 8601 date/time strings. For enum strings, use the exact values exposed in existing records or the tool's accepted values; matching is generally case-insensitive where parsed as an enum.

### Active tournament

- `get_active_tournament_summary`: current tournament, division team counts, total teams and matches; use as the first overview.
- `get_active_tournament_matches(division_id?, round_id?, group_name?, team_id?)`: list active tournament matches filtered by any supplied GUID/group; `round_id` is a tournament round ID.
- `get_active_tournament_team_count(division_id?)`; `get_active_tournament_match_count(match_state="None", division_id?)`: counts, optionally scoped by division/state.
- `get_next_match_start_time`: earliest upcoming unfinished match time in the active tournament. When none is upcoming, suggests a future time (tournament day at 9:00 when no matches exist, otherwise about 30 minutes from now).
- `get_court_schedule(court_location, from_time?, to_time?)`: active tournament schedule for a court, including its next match in the requested window.
- `get_recent_active_tournament_matches(count=10)`: latest matches; count is clamped to 1–50.
- `get_available_divisions`; `get_available_teams`: candidates not already attached to the active tournament (teams require Administrator).
- `add_team_to_active_tournament(team_id, division_id, group_name="", seed_number=0, rating=0)`: add an existing team assignment. `set_active_tournament_team` has the same inputs and updates the assignment. Seed and rating cannot be negative.
- `remove_team_from_active_tournament(team_id)`: remove the active tournament assignment (Administrator).
- `set_active_tournament_divisions(division_ids)`: replace the active tournament's division association list (Administrator); provide the complete intended list. Duplicate submitted IDs are collapsed; unknown divisions return a validation error.

### Tournaments and divisions

- `get_tournaments`; `get_active_tournament`; `get_tournament_details(tournament_id)`: list, identify active, or inspect a tournament and its divisions/rounds/teams.
- `create_tournament(name, description, tournament_date, registration_url?)`; `update_tournament(tournament_id, name, description, tournament_date, registration_url?)`; `set_active_tournament(tournament_id)`: create/edit/activate (Administrator). Activating changes which tournament active-tournament tools operate on.
- `update_tournament_rules(tournament_id, rules_markdown)`: replace Markdown rules (Administrator).
- `get_tournament_divisions(tournament_id)`; `add_division_to_tournament(tournament_id, division_id)`; `remove_division_from_tournament(tournament_id, division_id)`: inspect/change division association (writes require Administrator).
- `get_tournament_teams(tournament_id)`: lists each division assignment with team, division, group, seed, and rank. `add_team_to_tournament(tournament_id, team_id, division_id, group="", seed_number=0)` and `remove_team_from_tournament(tournament_id, team_id)` change registration (writes require Administrator).
- `get_tournament_matches(tournament_id)`: list matches for a tournament.
- `get_division_leaderboard(division_id, tournament_id?)`: ordered standings for the active tournament by default, or the supplied tournament, including match record, points, sets and scores.
- `get_team_tournament_stats(team_id, tournament_id?)`: one team's non-playoff tournament stats by division, including W-L-D, points, sets, and score difference; defaults to active tournament.
- `get_teams_by_division(division_id, tournament_id?)`; `get_tournament_division_details(tournament_id, division_id)`: tournament-scoped team list or division detail.
- `recalculate_team_statistics(team_id)`: recompute statistics from match results (Administrator or Judge).
- `recalculate_tournament_team_statistics(tournament_id)`: recompute statistics for every distinct team registered in the tournament (Administrator or Judge).
- `refresh_tournament_statistics(tournament_id)`: recompute team statistics, then division ranks (Administrator or Judge).
- `update_division_ranks(tournament_id, division_id?)`: synchronously recalculate division standings and ranks; omit `division_id` to update every tournament division (Administrator or Judge). Use after round finalization or bulk team statistics recalculation. Returns updated team records per division.
- `get_tournament_round_summary(round_id)`; `get_tournament_round_details(round_id)`: inspect one round.
- `reopen_and_refinalize_tournament_round(round_id)`: unfinalizes a round if needed, then finalizes it again and updates division ranks after match results have been corrected (Administrator or Judge).
- Division tools: `get_divisions`; `get_division(division_id)`; `create_division(name, color_hex="#007bff")`; `update_division(division_id, name, color_hex="#007bff")`; `delete_division(division_id)`. Deletion is blocked while referenced by tournament divisions, team divisions, or rounds.

### Round templates and tournament rounds

- `get_round_templates`; `get_round_template(round_template_id)`: inspect templates before round creation.
- `create_round_template(name, sequence, recommended_qualifying_teams_count=0, match_generation_strategy="RoundRobin", team_selection_strategy="TopByPoints", is_playoff=false)` and `update_round_template(round_template_id, ...)`: manage reusable round settings.
- `get_tournament_rounds(tournament_id, division_id?)`; `get_tournament_round_details(round_id)`; `get_round_contents(round_id)`: inspect round structure, teams and matches.
- `create_first_tournament_round(tournament_id, division_id, round_template_id, advancing_teams_count, team_selection_strategy, match_generation_strategy, grouping_strategy, grouping_size=0)`: create the division's opening round.
- `create_next_tournament_round(tournament_id, division_id, round_template_id, previous_round_id, qualifying_teams_count, qualifying_selection_strategy, advancing_teams_count, advancing_selection_strategy, match_generation_strategy, grouping_strategy, grouping_size=0, is_playoff=false)`: create a later round based on a prior round. Ensure prior results are complete first.
- `assign_first_round_teams(round_id)` and `select_round_teams(round_id)`: apply configured selection/assignment. `add_teams_to_round(round_id, team_ids)` appends only new assignments and returns resulting `teamCount` plus `addedCount`; `set_round_teams(round_id, team_ids)` replaces the entire assignment.
- `get_qualifying_team_ids(round_id)`; `get_playoff_candidates(previous_round_id, count)`: inspect likely qualifiers/candidates before creating a subsequent round.
- `get_round_readiness(round_id)`: check whether teams/matches exist and matches are complete.
- `generate_round_matches(round_id, start_time, starting_court_number=1, number_of_courts=1, match_time_interval=30)`: create the round's match schedule using its configured generation strategy. For round-robin rounds with group settings and blank team group assignments, configured groups are assigned before generation. Existing group assignments are preserved. Verify round contents/readiness first; time interval is minutes.
- `finalize_tournament_round(round_id)` locks completed round results and updates the division ranks; `unfinalize_tournament_round(round_id)` reopens it. Confirm intent before either state change.
- `delete_tournament_rounds(tournament_id)`: deletes every round for that tournament (Administrator; destructive).

### Matches and scoring

- `get_matches(tournament_id?)`; `get_match_details(match_id)`; `get_matches_by_state(state, tournament_id?)`: inspect matches, optionally scoped to a tournament. Omit `tournament_id` to search across tournaments.
- `create_match(tournament_round_id, round_template_id, home_team_id, away_team_id, scheduled_time, court_location="Unassigned", group_name="")`: create within an existing round. Tournament/division ownership comes from the persisted round; the service validates the template and assigns the next tournament match number. Use the returned saved IDs.
- `check_match_availability(home_team_id, away_team_id, scheduled_time, court_location)`: check proposed team/court scheduling conflicts before creating or moving a match.
- `update_match_details(match_id, scheduled_time?, court_location?, referee_name?, scorer_name?)`; `update_match_time(match_id, scheduled_time)`; `assign_court(match_id, court_location)`; `assign_match_official(match_id, role, name)`: schedule and staffing changes.
- `start_match(match_id)` starts the match and creates set 1 when needed; `finish_match(match_id)` finishes it. `is_match_called_to_court(match_id)` checks call status.
- `get_match_sets(match_id)`; `get_current_set(match_id)` (returns null when no set is active); `get_match_set(match_id, set_number)` (read only); `get_or_create_match_set(match_id, set_number)` (may create a set).
- `update_set_score(match_id, set_number, home_score, away_score)`: record one set score. `apply_set_action(match_id, action, current_set_number)` supports `finish`, `next`, `revert`, and `endMatch`; inspect current state before using it.
- `update_match_score(match_id, home_team_score, away_team_score)`: update match-level score where supported.
- `dispute_match(match_id, ...)`: flag a match dispute; supply the required reason/details shown by the tool schema.
- `get_match_updates(match_id)`; `add_match_update(match_id, content, update_type="Other")`; `get_recent_match_updates(count=25)`: match timeline and notes.
- `resequence_matches_by_time(tournament_id, division_id?, round_id?)`: renumber by scheduled time, optionally scoped. `resequence_matches(tournament_id, ordered_match_ids)`: use an explicit complete desired order.
- `delete_match(match_id)` deletes one match and its set/update history. `delete_all_tournament_matches(tournament_id)` removes all matches for a tournament (Administrator; irreversible).

### Announcements and bulletins

- `get_announcements`: queued items. `get_all_announcements(include_hidden=false)`, `get_announcements_by_tag(tag)`, `get_announcement_history(announcement_id)`, `announcement_title_exists(title)`: broader reads and duplicate check.
- `create_announcement(...)`; `update_announcement(announcement_id, title, content, priority="Info", tag?, repeat_count=1)`: manage announcer queue entries. `call_announcement(announcement_id, ...)` marks/calls one; `defer_announcement(announcement_id)` moves it back; `reannounce(announcement_id)` queues it again. `set_announcement_visibility(announcement_id, is_hidden)` hides/restores; `delete_announcement(announcement_id)` removes it.
- `get_bulletins`; `get_recent_bulletins(count=10)`; `get_bulletin(bulletin_id)`: public notice reads.
- `create_bulletin(content, priority="Info")`; `update_bulletin(bulletin_id, content, priority="Info", is_visible=true)`; `set_bulletin_visibility(bulletin_id, is_visible)`; `delete_bulletin(bulletin_id)`: manage Markdown notices. 
- Priorities: `Routine`, `Info`, `Urgent`.
- Priorities: Info, Primary, Secondary, Warning, Danger

### Awards, chat and users

- `get_tournament_awards`: administrator-only awards list; includes private internal notes.
- `set_tournament_awards_published(tournament_id, is_published)`: publish or unpublish all awards for one tournament (Administrator).
- `create_tournament_award(label, recipient, public_note, tournament_id, division_id?, is_published=false, internal_note="")`; `update_tournament_award(award_id, ...)`; `delete_tournament_award(award_id)`: all require Administrator. Public results show published awards for the active tournament; keep internal notes private.
- Chat tools: `get_chat_rooms`, `get_my_chat_rooms`, `get_chat_room(room_id)`, `get_chat_message(message_id)`, `get_recent_chat_messages(room_id, count=50)`, `get_older_chat_messages(room_id, before_timestamp, count=50)`, `get_chat_room_members(room_id)`, `get_my_chat_membership(room_id)`, `is_chat_room_member(room_id, user_id)`, `get_unread_chat_count(room_id)`, `mark_chat_room_read(room_id)`, `send_chat_message(room_id, content)`, `create_chat_room(name, description?, room_type="Public", required_role?)`, `get_or_create_direct_chat_room(other_user_id)`, `toggle_chat_room_mute(room_id)`, `add_chat_room_member(room_id, user_id, is_room_admin=false)`, `remove_chat_room_member(room_id, user_id)`, `delete_chat_room(room_id)`. Room/message access is checked for the caller; membership administration and room deletion require Administrator. Message count is capped at 50.
- User tools (Administrator only): `list_users(search?)` (up to 200); `get_user_roles(user_id)`; `create_user(email, roles?)`; `update_user(user_id, email, email_confirmed, enabled, roles)`; `add_user_role(user_id, role)`; `remove_user_role(user_id, role)`; `set_user_enabled(user_id, enabled)`; `get_user_claims(user_id)`; `add_user_claim(user_id, type, value)`; `remove_user_claim(user_id, type, value)`. Role names must already exist. New users have no password; use supported external sign-in/account recovery.

## Keep this reference aligned

MCP date/time inputs and outputs use the server system's local timezone. Naive date/time inputs are treated as local wall time, and serialized `DateTime` values include the system-local UTC offset. `Match.ScheduledTime` is stored as local wall time.

Tournament-level team statistics and division standings exclude every playoff round. Use `refresh_tournament_statistics` after correcting match results when you need team totals and ranks rebuilt together. `get_match_details` includes official names and dispute state. `update_division_ranks` includes team names in its returned rows. 

When adding or changing an `[McpServerTool]`, update this reference in the same change: include exact MCP name, required/optional inputs and defaults, important side effects, role requirements, and a short workflow note where order matters. Keep the runtime `[Description]` and parameter `[Description]` attributes useful on their own because clients discover those without opening this file.
