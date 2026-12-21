/*
    SQL Server script for the two latest EF Core migrations:
      20251203122000_AddGroupConfigurationToTournamentRound
      20260823042251_AddRoundAndDivisionSettings

    Run against a database at migration 20251201053621_AddTournamentRoundsFeature.
    GroupsInRound and TeamsPerGroup are created by the first migration and are
    retained by the second. The second migration's duplicate AddColumn calls
    are omitted so this combined script can execute successfully.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

ALTER TABLE [dbo].[TournamentRounds] ADD [TeamsPerGroup] int NULL;
ALTER TABLE [dbo].[TournamentRounds] ADD [GroupsInRound] int NULL;

ALTER TABLE [dbo].[Matches] DROP CONSTRAINT [FK_Matches_Rounds_RoundId];
ALTER TABLE [dbo].[TournamentRounds] DROP CONSTRAINT [FK_TournamentRounds_Rounds_RoundId];
ALTER TABLE [dbo].[TournamentRoundTeams] DROP CONSTRAINT [FK_TournamentRoundTeams_Rounds_RoundId];

DROP TABLE [dbo].[Rounds];
DROP INDEX [IX_Matches_RoundId] ON [dbo].[Matches];

EXEC sp_rename N'[dbo].[TournamentTeamDivisions].[PointsScored]', N'SetsFor', N'COLUMN';
EXEC sp_rename N'[dbo].[TournamentTeamDivisions].[PointsConceded]', N'SetsAgainst', N'COLUMN';
EXEC sp_rename N'[dbo].[TournamentRoundTeams].[RoundId]', N'RoundTemplateId', N'COLUMN';
EXEC sp_rename N'[dbo].[TournamentRoundTeams].[FinalRank]', N'RankingPoints', N'COLUMN';
EXEC sp_rename N'[dbo].[IX_TournamentRoundTeams_RoundId]', N'IX_TournamentRoundTeams_RoundTemplateId', N'INDEX';
EXEC sp_rename N'[dbo].[TournamentRounds].[TeamsAdvancing]', N'QualifyingTeamsCount', N'COLUMN';
EXEC sp_rename N'[dbo].[TournamentRounds].[TeamSelectionMethod]', N'QualifyingTeamSelectionStrategy', N'COLUMN';
EXEC sp_rename N'[dbo].[TournamentRounds].[RoundId]', N'RoundTemplateId', N'COLUMN';
EXEC sp_rename N'[dbo].[IX_TournamentRounds_RoundId]', N'IX_TournamentRounds_RoundTemplateId', N'INDEX';
EXEC sp_rename N'[dbo].[Matches].[RoundId]', N'TournamentRoundId', N'COLUMN';

ALTER TABLE [dbo].[TournamentTeamDivisions] ADD [Rank] int NOT NULL CONSTRAINT [DF_TournamentTeamDivisions_Rank] DEFAULT (0);
ALTER TABLE [dbo].[TournamentTeamDivisions] ADD [RankingPoints] int NOT NULL CONSTRAINT [DF_TournamentTeamDivisions_RankingPoints] DEFAULT (0);
ALTER TABLE [dbo].[TournamentTeamDivisions] ADD [Rating] int NOT NULL CONSTRAINT [DF_TournamentTeamDivisions_Rating] DEFAULT (0);
ALTER TABLE [dbo].[TournamentTeamDivisions] ADD [ScoreAgainst] int NOT NULL CONSTRAINT [DF_TournamentTeamDivisions_ScoreAgainst] DEFAULT (0);
ALTER TABLE [dbo].[TournamentTeamDivisions] ADD [ScoreFor] int NOT NULL CONSTRAINT [DF_TournamentTeamDivisions_ScoreFor] DEFAULT (0);
ALTER TABLE [dbo].[Tournaments] ADD [RegistrationUrl] nvarchar(max) NULL;
ALTER TABLE [dbo].[TournamentRoundTeams] ADD [Rank] int NOT NULL CONSTRAINT [DF_TournamentRoundTeams_Rank] DEFAULT (0);
ALTER TABLE [dbo].[TournamentRounds] ADD [AdvancingTeamSelectionStrategy] nvarchar(max) NOT NULL CONSTRAINT [DF_TournamentRounds_AdvancingTeamSelectionStrategy] DEFAULT (N'');
ALTER TABLE [dbo].[TournamentRounds] ADD [AdvancingTeamsCount] int NOT NULL CONSTRAINT [DF_TournamentRounds_AdvancingTeamsCount] DEFAULT (0);
ALTER TABLE [dbo].[TournamentRounds] ADD [CourtCount] int NOT NULL CONSTRAINT [DF_TournamentRounds_CourtCount] DEFAULT (0);
ALTER TABLE [dbo].[TournamentRounds] ADD [GroupingStrategy] nvarchar(max) NOT NULL CONSTRAINT [DF_TournamentRounds_GroupingStrategy] DEFAULT (N'');
ALTER TABLE [dbo].[TournamentRounds] ADD [IsPlayoff] bit NOT NULL CONSTRAINT [DF_TournamentRounds_IsPlayoff] DEFAULT (0);
ALTER TABLE [dbo].[TournamentRounds] ADD [MatchIntervalMinutes] int NOT NULL CONSTRAINT [DF_TournamentRounds_MatchIntervalMinutes] DEFAULT (0);
ALTER TABLE [dbo].[TournamentRounds] ADD [NextTournamentRoundId] uniqueidentifier NULL;
ALTER TABLE [dbo].[TournamentRounds] ADD [StartTime] time NOT NULL CONSTRAINT [DF_TournamentRounds_StartTime] DEFAULT ('00:00:00');
ALTER TABLE [dbo].[Matches] ADD [RoundTemplateId] uniqueidentifier NOT NULL CONSTRAINT [DF_Matches_RoundTemplateId] DEFAULT ('00000000-0000-0000-0000-000000000000');
ALTER TABLE [dbo].[Divisions] ADD [ColorHex] nvarchar(max) NOT NULL CONSTRAINT [DF_Divisions_ColorHex] DEFAULT (N'');
ALTER TABLE [dbo].[Announcements] ADD [Tag] nvarchar(256) NULL;

CREATE TABLE [dbo].[ChatRooms] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(max) NULL,
    [RoomType] nvarchar(max) NOT NULL,
    [RequiredRole] nvarchar(max) NULL,
    [IsSystemRoom] bit NOT NULL,
    [OwnerId] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ChatRooms] PRIMARY KEY ([Id])
);
CREATE TABLE [dbo].[RoundTemplates] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(max) NOT NULL,
    [Sequence] int NOT NULL,
    [RecommendedQualifyingTeamsCount] int NOT NULL,
    [RecommendedMatchGenerationStrategy] nvarchar(max) NOT NULL,
    [RecommendedTeamSelectionStrategy] nvarchar(max) NOT NULL,
    [IsPlayoff] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_RoundTemplates] PRIMARY KEY ([Id])
);
CREATE TABLE [dbo].[ChatMessages] (
    [Id] uniqueidentifier NOT NULL,
    [ChatRoomId] uniqueidentifier NOT NULL,
    [SenderId] nvarchar(max) NOT NULL,
    [SenderName] nvarchar(100) NOT NULL,
    [Content] nvarchar(max) NOT NULL,
    [Timestamp] datetime2 NOT NULL,
    [IsRead] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChatMessages_ChatRooms_ChatRoomId] FOREIGN KEY ([ChatRoomId]) REFERENCES [dbo].[ChatRooms] ([Id]) ON DELETE CASCADE
);
CREATE TABLE [dbo].[ChatRoomMemberships] (
    [Id] uniqueidentifier NOT NULL,
    [ChatRoomId] uniqueidentifier NOT NULL,
    [UserId] nvarchar(450) NOT NULL,
    [IsRoomAdmin] bit NOT NULL,
    [IsMuted] bit NOT NULL,
    [JoinedAt] datetime2 NOT NULL,
    [LastReadAt] datetime2 NULL,
    [CreatedAt] datetime2 NOT NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    [UpdatedAt] datetime2 NOT NULL,
    [UpdatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_ChatRoomMemberships] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ChatRoomMemberships_ChatRooms_ChatRoomId] FOREIGN KEY ([ChatRoomId]) REFERENCES [dbo].[ChatRooms] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Matches_RoundTemplateId] ON [dbo].[Matches] ([RoundTemplateId]);
CREATE INDEX [IX_ChatMessages_ChatRoomId_Timestamp] ON [dbo].[ChatMessages] ([ChatRoomId], [Timestamp]);
CREATE INDEX [IX_ChatRoomMemberships_ChatRoomId] ON [dbo].[ChatRoomMemberships] ([ChatRoomId]);
CREATE UNIQUE INDEX [IX_ChatRoomMemberships_UserId_ChatRoomId] ON [dbo].[ChatRoomMemberships] ([UserId], [ChatRoomId]);

ALTER TABLE [dbo].[Matches] ADD CONSTRAINT [FK_Matches_RoundTemplates_RoundTemplateId] FOREIGN KEY ([RoundTemplateId]) REFERENCES [dbo].[RoundTemplates] ([Id]) ON DELETE CASCADE;
ALTER TABLE [dbo].[TournamentRounds] ADD CONSTRAINT [FK_TournamentRounds_RoundTemplates_RoundTemplateId] FOREIGN KEY ([RoundTemplateId]) REFERENCES [dbo].[RoundTemplates] ([Id]) ON DELETE NO ACTION;
ALTER TABLE [dbo].[TournamentRoundTeams] ADD CONSTRAINT [FK_TournamentRoundTeams_RoundTemplates_RoundTemplateId] FOREIGN KEY ([RoundTemplateId]) REFERENCES [dbo].[RoundTemplates] ([Id]) ON DELETE NO ACTION;

COMMIT TRANSACTION;
