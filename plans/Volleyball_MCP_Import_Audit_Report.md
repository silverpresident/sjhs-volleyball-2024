# Volleyball MCP Import & Audit Report

**Generated:** 2026-12-22  
**Tournament:** New DEmo 2.6  
**Tournament ID:** `6d672686-58b6-4837-9ea6-8f8013ec9f56`  
**Tournament Date:** 2026-11-21  
**Status:** Active

---

## 1. Import Summary

| Item | Result |
|---|---|
| Divisions | MALE (13 teams), FEMALE (16 teams) |
| Teams assigned | 29 / 29 with original zones and seeds |
| Source fixtures imported | 84 |
| Completed matches | 82 |
| Pending matches | 2 finals (left pending because source records had no score/winner) |
| Match numbers | Resequenced by scheduled time |
| Awards | 21 (10 male, 11 female) |
| Bulletin | Prize list / awards bulletin created |
| Announcement | Rule 4 captains-called-5-minutes notice created |
| Rules | Full tournament rules Markdown saved |
| Statistics | Recalculated and division ranks refreshed |

### Round structure caveat

The MCP's round-creation bug prevented creating proper Final / placement rounds. As a workaround:

- The Female Final was added to the Female Semi Finals round.
- The Male third-place and Final matches were added to the Male "Round 3" round.

All 84 source fixtures exist, with scores correct where recorded.

---

## 2. Volleyball MCP Audit

Coverage: roughly **145 of ~147 registered tools** were exercised. Intentionally skipped only:

- `delete_all_tournament_matches` — destructive; would wipe the entire imported tournament.
- `resequence_matches` — requires the full explicit match ordering; lower confidence / risky.

### 2.1 Broken or Seriously Unreliable Tools

| Tool | Finding |
|---|---|
| `get_division_leaderboard` | **Always errors** (generic server error) for the new tournament, old tournament, and default active tournament. `get_team_tournament_stats` works, so the issue is specific to this endpoint. |
| `set_active_tournament_divisions` | **Errors** when called with the valid two division IDs. No change made. |
| `create_next_tournament_round` | **Unreliable.** Returned generic server errors in multiple valid scenarios: creating Male Semi Finals with the "Semi Finals" template; creating a Final from the Semi Finals round; creating third-place/final rounds after a playoff round. Creating Male Semi Finals only succeeded by substituting the "Round 3" template, which left the round misnamed. It returned no useful error detail. |
| `generate_round_matches` | **Grouping ignored.** Generating the Male preliminary round produced a full 78-match round robin across all 13 teams instead of two zone groups (expected 36 matches). Tested with groupingStrategy 1 and 2; both ignored grouping. |
| `delete_match` | Works for an unstarted match, but **fails on finished/disputed matches** with a generic error. This left one audit test match behind. |
| `apply_set_action("finish")` | Marks the set finished and calculates match set score, but does **not** set the match `isFinished` flag. A separate `finish_match` call is still required. |
| `get_next_match_start_time` | Returned `2026-12-22T17:45:00` while the tournament was on `2026-11-21` and all scheduled match times had passed — appears to return a current-clock-derived placeholder rather than the tournament's next match. |

### 2.2 Usability Defects / Inconsistencies

| Tool | Finding |
|---|---|
| `create_bulletin` | Priority `"Routine"` is rejected even though the description lists `Routine`, `Info`, `High`, `Urgent`. `Info` worked. |
| `start_match` | Returned `currentSetNumber: 1`, but `get_current_set` immediately reported `"No active set"` until `get_or_create_match_set` was called manually. |
| `get_current_set` | Returns an error envelope instead of a null/empty result when no set is active. |
| `get_match_details` | Omits `refereeName`, `scorerName`, and `isDisputed` even after those values are set — inconsistent with `get_matches_by_state`, `update_match_details`, and `apply_set_action(endMatch)` results. |
| `update_division_ranks` | Returns `teamName: null` for all teams in the response, though ranks and stats are correct. |
| `add_teams_to_round` | Returned `teamCount: 1` for one appended team; round contents correctly showed the team appended, but the response shape is ambiguous. |
| Read-after-write caching | After `set_announcement_visibility(..., isHidden=true)`, an immediate `get_all_announcements(includeHidden=true)` still showed `isHidden=false`; a subsequent read showed `true`. Similar brief stale reads observed elsewhere. |
| Server transport | One `update_set_score` call returned an HTTP 502 transport error; an immediate retry succeeded. |

### 2.3 Working Well

These worked as expected across import and audit testing:

- **Tournament:** `create_tournament`, `update_tournament`, `update_tournament_rules`, `set_active_tournament`, `get_tournaments`, `get_tournament_details`, `get_active_tournament_summary`
- **Divisions:** `get_divisions`, `get_division`, `create_division`, `update_division`, `delete_division`, `add_division_to_tournament`, `remove_division_from_tournament`, `get_available_divisions`
- **Teams:** `get_teams`, `get_team_by_id`, `create_team`, `update_team`, `delete_team`, `add_team_to_tournament`, `remove_team_from_tournament`, `add_team_to_active_tournament`, `set_active_tournament_team`, `remove_team_from_active_tournament`, `get_tournament_teams`, `get_available_teams`, `get_teams_by_division`, `generate_sample_teams`
- **Match creation and management:** `create_match` (correctly persists tournament/division/match number), `update_match_details`, `update_match_time`, `assign_court`, `assign_match_official`, `finish_match`, `update_set_score`, `update_match_score`, `dispute_match`, `add_match_update`, `get_match_updates`, `get_recent_match_updates`, `get_match_sets`, `get_match_set`, `get_or_create_match_set`, `resequence_matches_by_time`, `check_match_availability`, `get_court_schedule`
- **Set actions:** `apply_set_action` supports `finish`, `next`, `revert`, and `endMatch`; all behaved acceptably
- **Rounds:** `get_round_templates`, `get_round_template`, `create_round_template`, `update_round_template`, `create_first_tournament_round`, `assign_first_round_teams`, `select_round_teams`, `set_round_teams`, `add_teams_to_round`, `get_round_contents`, `get_round_readiness`, `finalize_tournament_round`, `unfinalize_tournament_round`, `reopen_and_refinalize_tournament_round`, `get_tournament_round_summary`, `get_tournament_round_details`, `get_qualifying_team_ids`, `get_playoff_candidates`, `delete_tournament_rounds`
- **Statistics:** `get_team_tournament_stats`, `recalculate_team_statistics`, `recalculate_tournament_team_statistics`, `refresh_tournament_statistics`, `update_division_ranks`
- **Awards:** all award create/update/delete/publish/unpublish tools worked
- **Announcements:** all announcement tools worked, including call/defer/reannounce/history/visibility/delete
- **Bulletins:** all bulletin tools worked except the `Routine` priority rejection
- **Chat:** all chat room/member/message/DM tools worked
- **Users, roles, claims:** all worked

---

## 3. Residual Test Artifacts

Because some tools lack cleanup or failed to delete, these remain:

1. **Audit match #85** in Male Round 3 — group `AUDIT`, disputed test match. `delete_match` rejects finished matches. It did not appear to affect team stats (likely excluded because disputed).
2. **Round template** `AUDIT Probe Template Updated` — no delete-round-template tool exists.
3. **Disabled user** `audit-temp-2026@example.com` — no delete-user tool exists; account is disabled.

Everything else temporary (team, division, chat rooms, bulletin, announcement, award, sample team) was cleaned up.
