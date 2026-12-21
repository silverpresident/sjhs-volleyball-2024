/*
    Reconcile the EF migration ledger for a database whose current schema was
    deployed through the repository SQL scripts instead of EF migrations.

    This script records the already-present schema. It does not run migrations
    or alter application tables. Review the required-column checks before using
    it against another environment.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.__EFMigrationsHistory
    (
        MigrationId nvarchar(150) NOT NULL,
        ProductVersion nvarchar(32) NOT NULL,
        CONSTRAINT PK___EFMigrationsHistory PRIMARY KEY (MigrationId)
    );
END;

IF EXISTS
(
    SELECT 1
    FROM dbo.__EFMigrationsHistory
    WHERE MigrationId NOT IN
    (
        N'20241212043827_InitialCreate',
        N'20251201053621_AddTournamentRoundsFeature',
        N'20251203122000_AddGroupConfigurationToTournamentRound',
        N'20260823042251_AddRoundAndDivisionSettings',
        N'20261221080604_AddOAuthFlowStorage',
        N'20261221230000_AddOAuthFlowStorage'
    )
)
    THROW 51001, 'The database has an unknown migration history entry. Inspect it before baselining.', 1;

DECLARE @RequiredColumns TABLE
(
    TableName sysname NOT NULL,
    ColumnName sysname NOT NULL
);

INSERT INTO @RequiredColumns (TableName, ColumnName)
VALUES
    (N'Matches', N'CurrentSetNumber'),
    (N'Matches', N'TournamentRoundId'),
    (N'Matches', N'RoundTemplateId'),
    (N'TournamentRounds', N'TeamsPerGroup'),
    (N'TournamentRounds', N'GroupsInRound'),
    (N'TournamentRounds', N'QualifyingTeamsCount'),
    (N'TournamentRounds', N'QualifyingTeamSelectionStrategy'),
    (N'TournamentRounds', N'RoundTemplateId'),
    (N'TournamentRounds', N'CourtCount'),
    (N'TournamentRounds', N'MatchIntervalMinutes'),
    (N'TournamentRounds', N'StartTime'),
    (N'TournamentTeamDivisions', N'SetsFor'),
    (N'TournamentTeamDivisions', N'SetsAgainst'),
    (N'TournamentTeamDivisions', N'Rank'),
    (N'TournamentTeamDivisions', N'RankingPoints'),
    (N'TournamentTeamDivisions', N'Rating'),
    (N'TournamentTeamDivisions', N'ScoreAgainst'),
    (N'TournamentTeamDivisions', N'ScoreFor'),
    (N'TournamentRoundTeams', N'RoundTemplateId'),
    (N'TournamentRoundTeams', N'RankingPoints'),
    (N'Tournaments', N'RegistrationUrl'),
    (N'Divisions', N'ColorHex');

IF EXISTS
(
    SELECT 1
    FROM @RequiredColumns required
    WHERE COL_LENGTH(N'dbo.' + QUOTENAME(required.TableName), required.ColumnName) IS NULL
)
    THROW 51002, 'Required post-migration columns are missing. Do not baseline this database.', 1;

IF OBJECT_ID(N'dbo.Rounds', N'U') IS NOT NULL
    THROW 51003, 'The legacy Rounds table still exists. Do not baseline this database.', 1;

DECLARE @HasOAuthClients bit = IIF(OBJECT_ID(N'dbo.OAuthClients', N'U') IS NULL, 0, 1);
DECLARE @HasOAuthCodes bit = IIF(OBJECT_ID(N'dbo.OAuthAuthorizationCodes', N'U') IS NULL, 0, 1);

IF @HasOAuthClients <> @HasOAuthCodes
    THROW 51004, 'OAuth storage is only partially present. Inspect and repair it before baselining.', 1;

IF @HasOAuthClients = 0
   AND EXISTS
   (
       SELECT 1
       FROM dbo.__EFMigrationsHistory
       WHERE MigrationId IN
       (
           N'20261221080604_AddOAuthFlowStorage',
           N'20261221230000_AddOAuthFlowStorage'
       )
   )
    THROW 51006, 'OAuth history is recorded but its tables are missing. Repair the schema before baselining.', 1;

IF NOT EXISTS
(
    SELECT 1
    FROM dbo.__EFMigrationsHistory
    WHERE MigrationId = N'20241212043827_InitialCreate'
)
    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES (N'20241212043827_InitialCreate', N'8.0.0');

INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
SELECT expected.MigrationId, expected.ProductVersion
FROM (VALUES
    (N'20251201053621_AddTournamentRoundsFeature', N'10.0.0'),
    (N'20251203122000_AddGroupConfigurationToTournamentRound', N'10.0.0'),
    (N'20260823042251_AddRoundAndDivisionSettings', N'10.0.0')
) AS expected(MigrationId, ProductVersion)
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.__EFMigrationsHistory existing
    WHERE existing.MigrationId = expected.MigrationId
);

IF @HasOAuthClients = 1
BEGIN
    IF COL_LENGTH(N'dbo.OAuthClients', N'ClientId') IS NULL
       OR COL_LENGTH(N'dbo.OAuthClients', N'RedirectUrisJson') IS NULL
       OR COL_LENGTH(N'dbo.OAuthAuthorizationCodes', N'CodeHash') IS NULL
       OR COL_LENGTH(N'dbo.OAuthAuthorizationCodes', N'CodeChallenge') IS NULL
        THROW 51005, 'OAuth tables do not match the OAuth migration. Do not baseline them.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.__EFMigrationsHistory
        WHERE MigrationId = N'20261221080604_AddOAuthFlowStorage'
    )
        INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
        VALUES (N'20261221080604_AddOAuthFlowStorage', N'10.0.16');
END;

DELETE FROM dbo.__EFMigrationsHistory
WHERE MigrationId = N'20261221230000_AddOAuthFlowStorage';

COMMIT TRANSACTION;

SELECT MigrationId, ProductVersion
FROM dbo.__EFMigrationsHistory
ORDER BY MigrationId;
