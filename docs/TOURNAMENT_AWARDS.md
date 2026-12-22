# Tournament Awards and Results

Administrators manage awards at `/Admin/TournamentAwards`. Each award belongs to a tournament, can optionally target a division, and includes a label, recipient, public note, publication flag, and internal note. The create form defaults the tournament to the active tournament and lets administrators choose a different one. The edit form keeps the existing tournament assignment fixed; MCP create and update operations can set or change it. Only published awards for the active tournament appear on the public `/Tournament/Results` page. Internal notes are returned only by administrator CRUD and administrator MCP operations.

The Results page displays awards first, then the top three teams from the most recent finished ungrouped round, or the top team from each group when that round is grouped, followed by winners from earlier finished rounds in descending round order. Round standings use persisted ranks, with points and score difference as fallback ordering.

Award MCP operations are registered with the MCP server. Read and write operations require the authenticated Administrator role; audit fields use the authenticated user's name or identifier.

The `AddTournamentAwards` EF Core migration creates the `TournamentAwards` table. Apply it through the normal database initialization or `dotnet ef database update` workflow.
