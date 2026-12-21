# Database migration baseline

## Migration ownership

`ApplicationDbContext` and its migration history live in `VolleyballRallyManager.Lib`. Both the web app and EF tooling must use the Lib assembly for migrations. The design-time factory loads the example settings first and then lets `appsettings.json` override them, so the example LocalDB connection cannot silently replace the configured database.

Create future migrations in the Lib project and use the App project as the startup project:

```powershell
dotnet ef migrations add MigrationName --project src/VolleyballRallyManager.Lib --startup-project src/VolleyballRallyManager.App
dotnet ef migrations list --project src/VolleyballRallyManager.Lib --startup-project src/VolleyballRallyManager.App
dotnet ef database update --project src/VolleyballRallyManager.Lib --startup-project src/VolleyballRallyManager.App
```

## Existing SQL-managed databases

Some databases were created or upgraded by the SQL files in `database/` instead of by EF. Their application tables can already be at the current schema while `__EFMigrationsHistory` is missing migration IDs. Running EF against that state can replay old migrations against tables that have already been renamed or changed.

Run `database/baseline-existing-migrations.sql` once against a database that already has the current schema. It checks columns that identify the completed migrations, rejects an old `Rounds` table or partial OAuth storage, and records the matching migration IDs in one transaction. It does not alter application tables or data. If OAuth tables are absent, the OAuth migration remains pending and EF creates those tables normally.

For a fresh database, run `database/setup-identity.sql` and `database/setup.sql`, then run the baseline script. Start the app or run `dotnet ef database update` afterward. The app will apply any migration that is genuinely still pending.

Do not run the baseline script when it reports missing columns or an unknown history entry. That database needs a schema-specific upgrade first. Do not add migration IDs by hand to bypass the checks.

## Production rollout

Use the same baseline script for production only after checking the production database’s schema and taking the normal database backup. Run it against the production database selected through the approved deployment connection, then deploy the app build. Confirm the ledger with:

```sql
SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;
```

After the baseline, EF should list no historical migrations as pending. If the OAuth tables were absent, `20261221080604_AddOAuthFlowStorage` should be applied by the deployment or app startup. A production database that fails the baseline checks must be audited separately before deployment.

## Known legacy differences

The demo database has all columns required by the current EF model. It also retains five old `AspNetUsers` columns. Its foreign-key names and delete actions, and several index names, differ from the EF snapshot because its schema was partly applied through hand-written SQL. The baseline records that the migrations’ feature schema is present. It does not rename those constraints or indexes or change delete behavior. Preserve those legacy rules unless a separate reviewed schema migration explicitly changes them.
