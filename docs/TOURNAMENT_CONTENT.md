# Tournament descriptions and rules

Tournament descriptions and rules are stored as Markdown on the `Tournament` entity (`Description` and `RulesMarkdown`). Markdown is converted to HTML for display with raw HTML disabled. The tournament create and edit forms accept Markdown source for the description.

## Tournament rules in the admin app

From **Admin > Tournament**, use **Rules** in the tournament list or **View Rules** on tournament details. The rules page renders the saved Markdown. Select **Edit Rules** to edit it in a dedicated text editor; saving requires an authenticated admin user and an anti-forgery token.

Routes use the `Admin/Tournament` controller:

- `Rules/{id}` displays the rules.
- `EditRules/{id}` displays the editor; its POST saves the Markdown.

## MCP

`TournamentsMcpTools.UpdateTournamentRulesAsync(tournamentId, rulesMarkdown)` updates a tournament's rules. It requires the Administrator role and records the authenticated user as the updater. The tool uses the tournament service and returns the standard `McpJson` response envelope.

## API data

`GET /api/TournamentApi/active` returns the active `Tournament` entity, including `Description` and `RulesMarkdown`, along with its other tournament data. Clients can render either Markdown field using their Markdown renderer.

## Database

The `RulesMarkdown` column is added by the `AddTournamentRules` EF Core migration. Startup migration initialization applies it with the other pending migrations.
