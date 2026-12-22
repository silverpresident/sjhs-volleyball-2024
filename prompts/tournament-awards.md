Create an entity to store tournament awards.
Each award has a label, a recipient, a public note. All publicly visible when published
Each award also has:
- a tournamnet
- a division (optional)
- a flag is published - can be seen on the public page and by non admin
- internal note - never displayed outside the admin backend


Create a CRUD UI in the admin area to manage this.
On the index list include a quick toggle button to flip the is published flag.

Create MCP tools to manage these awards

In the public TournamentController create a Results view.
- Put a link after the Updates button on the navbar
- On this view display at the top a card with all the awards for the active tournament
- Then display the top 3 team for the most recent round
- then display the winner for all the other round (most recent round first)
- if the round has groups then the results page should list the top team for each group.