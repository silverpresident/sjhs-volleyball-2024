using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VolleyballRallyManager.Lib.Migrations
{
    /// <inheritdoc />
    public partial class AddRoundAndDivisionSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Matches_Rounds_RoundId",
                table: "Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_TournamentRounds_Rounds_RoundId",
                table: "TournamentRounds");

            migrationBuilder.DropForeignKey(
                name: "FK_TournamentRoundTeams_Rounds_RoundId",
                table: "TournamentRoundTeams");

            migrationBuilder.DropTable(
                name: "Rounds");

            migrationBuilder.DropIndex(
                name: "IX_Matches_RoundId",
                table: "Matches");

            migrationBuilder.RenameColumn(
                name: "PointsScored",
                table: "TournamentTeamDivisions",
                newName: "SetsFor");

            migrationBuilder.RenameColumn(
                name: "PointsConceded",
                table: "TournamentTeamDivisions",
                newName: "SetsAgainst");

            migrationBuilder.RenameColumn(
                name: "RoundId",
                table: "TournamentRoundTeams",
                newName: "RoundTemplateId");

            migrationBuilder.RenameColumn(
                name: "FinalRank",
                table: "TournamentRoundTeams",
                newName: "RankingPoints");

            migrationBuilder.RenameIndex(
                name: "IX_TournamentRoundTeams_RoundId",
                table: "TournamentRoundTeams",
                newName: "IX_TournamentRoundTeams_RoundTemplateId");

            migrationBuilder.RenameColumn(
                name: "TeamsAdvancing",
                table: "TournamentRounds",
                newName: "QualifyingTeamsCount");

            migrationBuilder.RenameColumn(
                name: "TeamSelectionMethod",
                table: "TournamentRounds",
                newName: "QualifyingTeamSelectionStrategy");

            migrationBuilder.RenameColumn(
                name: "RoundId",
                table: "TournamentRounds",
                newName: "RoundTemplateId");

            migrationBuilder.RenameIndex(
                name: "IX_TournamentRounds_RoundId",
                table: "TournamentRounds",
                newName: "IX_TournamentRounds_RoundTemplateId");

            migrationBuilder.RenameColumn(
                name: "RoundId",
                table: "Matches",
                newName: "TournamentRoundId");

            migrationBuilder.AddColumn<int>(
                name: "Rank",
                table: "TournamentTeamDivisions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RankingPoints",
                table: "TournamentTeamDivisions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Rating",
                table: "TournamentTeamDivisions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ScoreAgainst",
                table: "TournamentTeamDivisions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ScoreFor",
                table: "TournamentTeamDivisions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RegistrationUrl",
                table: "Tournaments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Rank",
                table: "TournamentRoundTeams",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "AdvancingTeamSelectionStrategy",
                table: "TournamentRounds",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "AdvancingTeamsCount",
                table: "TournamentRounds",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CourtCount",
                table: "TournamentRounds",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "GroupingStrategy",
                table: "TournamentRounds",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "GroupsInRound",
                table: "TournamentRounds",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPlayoff",
                table: "TournamentRounds",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MatchIntervalMinutes",
                table: "TournamentRounds",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "NextTournamentRoundId",
                table: "TournamentRounds",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<TimeSpan>(
                name: "StartTime",
                table: "TournamentRounds",
                type: "time",
                nullable: false,
                defaultValue: new TimeSpan(0, 0, 0, 0, 0));

            migrationBuilder.AddColumn<int>(
                name: "TeamsPerGroup",
                table: "TournamentRounds",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RoundTemplateId",
                table: "Matches",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "ColorHex",
                table: "Divisions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Tag",
                table: "Announcements",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ChatRooms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RoomType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RequiredRole = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsSystemRoom = table.Column<bool>(type: "bit", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatRooms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RoundTemplates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    RecommendedQualifyingTeamsCount = table.Column<int>(type: "int", nullable: false),
                    RecommendedMatchGenerationStrategy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RecommendedTeamSelectionStrategy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsPlayoff = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoundTemplates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChatRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SenderId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SenderName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatMessages_ChatRooms_ChatRoomId",
                        column: x => x.ChatRoomId,
                        principalTable: "ChatRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChatRoomMemberships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChatRoomId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    IsRoomAdmin = table.Column<bool>(type: "bit", nullable: false),
                    IsMuted = table.Column<bool>(type: "bit", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastReadAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatRoomMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatRoomMemberships_ChatRooms_ChatRoomId",
                        column: x => x.ChatRoomId,
                        principalTable: "ChatRooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_RoundTemplateId",
                table: "Matches",
                column: "RoundTemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_ChatRoomId_Timestamp",
                table: "ChatMessages",
                columns: new[] { "ChatRoomId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_ChatRoomMemberships_ChatRoomId",
                table: "ChatRoomMemberships",
                column: "ChatRoomId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatRoomMemberships_UserId_ChatRoomId",
                table: "ChatRoomMemberships",
                columns: new[] { "UserId", "ChatRoomId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_RoundTemplates_RoundTemplateId",
                table: "Matches",
                column: "RoundTemplateId",
                principalTable: "RoundTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentRounds_RoundTemplates_RoundTemplateId",
                table: "TournamentRounds",
                column: "RoundTemplateId",
                principalTable: "RoundTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentRoundTeams_RoundTemplates_RoundTemplateId",
                table: "TournamentRoundTeams",
                column: "RoundTemplateId",
                principalTable: "RoundTemplates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Matches_RoundTemplates_RoundTemplateId",
                table: "Matches");

            migrationBuilder.DropForeignKey(
                name: "FK_TournamentRounds_RoundTemplates_RoundTemplateId",
                table: "TournamentRounds");

            migrationBuilder.DropForeignKey(
                name: "FK_TournamentRoundTeams_RoundTemplates_RoundTemplateId",
                table: "TournamentRoundTeams");

            migrationBuilder.DropTable(
                name: "ChatMessages");

            migrationBuilder.DropTable(
                name: "ChatRoomMemberships");

            migrationBuilder.DropTable(
                name: "RoundTemplates");

            migrationBuilder.DropTable(
                name: "ChatRooms");

            migrationBuilder.DropIndex(
                name: "IX_Matches_RoundTemplateId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "Rank",
                table: "TournamentTeamDivisions");

            migrationBuilder.DropColumn(
                name: "RankingPoints",
                table: "TournamentTeamDivisions");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "TournamentTeamDivisions");

            migrationBuilder.DropColumn(
                name: "ScoreAgainst",
                table: "TournamentTeamDivisions");

            migrationBuilder.DropColumn(
                name: "ScoreFor",
                table: "TournamentTeamDivisions");

            migrationBuilder.DropColumn(
                name: "RegistrationUrl",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "Rank",
                table: "TournamentRoundTeams");

            migrationBuilder.DropColumn(
                name: "AdvancingTeamSelectionStrategy",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "AdvancingTeamsCount",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "CourtCount",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "GroupingStrategy",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "GroupsInRound",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "IsPlayoff",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "MatchIntervalMinutes",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "NextTournamentRoundId",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "StartTime",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "TeamsPerGroup",
                table: "TournamentRounds");

            migrationBuilder.DropColumn(
                name: "RoundTemplateId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "ColorHex",
                table: "Divisions");

            migrationBuilder.DropColumn(
                name: "Tag",
                table: "Announcements");

            migrationBuilder.RenameColumn(
                name: "SetsFor",
                table: "TournamentTeamDivisions",
                newName: "PointsScored");

            migrationBuilder.RenameColumn(
                name: "SetsAgainst",
                table: "TournamentTeamDivisions",
                newName: "PointsConceded");

            migrationBuilder.RenameColumn(
                name: "RoundTemplateId",
                table: "TournamentRoundTeams",
                newName: "RoundId");

            migrationBuilder.RenameColumn(
                name: "RankingPoints",
                table: "TournamentRoundTeams",
                newName: "FinalRank");

            migrationBuilder.RenameIndex(
                name: "IX_TournamentRoundTeams_RoundTemplateId",
                table: "TournamentRoundTeams",
                newName: "IX_TournamentRoundTeams_RoundId");

            migrationBuilder.RenameColumn(
                name: "RoundTemplateId",
                table: "TournamentRounds",
                newName: "RoundId");

            migrationBuilder.RenameColumn(
                name: "QualifyingTeamsCount",
                table: "TournamentRounds",
                newName: "TeamsAdvancing");

            migrationBuilder.RenameColumn(
                name: "QualifyingTeamSelectionStrategy",
                table: "TournamentRounds",
                newName: "TeamSelectionMethod");

            migrationBuilder.RenameIndex(
                name: "IX_TournamentRounds_RoundTemplateId",
                table: "TournamentRounds",
                newName: "IX_TournamentRounds_RoundId");

            migrationBuilder.RenameColumn(
                name: "TournamentRoundId",
                table: "Matches",
                newName: "RoundId");

            migrationBuilder.CreateTable(
                name: "Rounds",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QualifyingTeams = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rounds", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Matches_RoundId",
                table: "Matches",
                column: "RoundId");

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_Rounds_RoundId",
                table: "Matches",
                column: "RoundId",
                principalTable: "Rounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentRounds_Rounds_RoundId",
                table: "TournamentRounds",
                column: "RoundId",
                principalTable: "Rounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentRoundTeams_Rounds_RoundId",
                table: "TournamentRoundTeams",
                column: "RoundId",
                principalTable: "Rounds",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
