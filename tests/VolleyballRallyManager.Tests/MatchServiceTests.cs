using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Services;
using VolleyballRallyManager.Lib.Workers;
using Xunit;
using MatchModel = VolleyballRallyManager.Lib.Models.Match;

namespace VolleyballRallyManager.Tests;

public class MatchServiceTests
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task ResequenceByTimeAsync_OrdersMatchesChronologicallyAndRenumbers()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var tournamentId = Guid.NewGuid();
        var roundId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var homeId = Guid.NewGuid();
        var awayId = Guid.NewGuid();

        var match1 = new MatchModel
        {
            Id = Guid.NewGuid(),
            TournamentId = tournamentId,
            TournamentRoundId = roundId,
            RoundTemplateId = templateId,
            HomeTeamId = homeId,
            AwayTeamId = awayId,
            GroupName = "A",
            MatchNumber = 10,
            ScheduledTime = DateTime.Now.AddHours(2),
            CourtLocation = "Court 1",
            CreatedBy = "test",
            UpdatedBy = "test"
        };
        var match2 = new MatchModel
        {
            Id = Guid.NewGuid(),
            TournamentId = tournamentId,
            TournamentRoundId = roundId,
            RoundTemplateId = templateId,
            HomeTeamId = homeId,
            AwayTeamId = awayId,
            GroupName = "A",
            MatchNumber = 5,
            ScheduledTime = DateTime.Now.AddHours(1),
            CourtLocation = "Court 1",
            CreatedBy = "test",
            UpdatedBy = "test"
        };

        context.Matches.AddRange(match1, match2);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var loggerChannelMock = new Mock<ILogger<TournamentChannel>>();
        var channel = new TournamentChannel(loggerChannelMock.Object);
        var loggerMock = new Mock<ILogger<MatchService>>();
        var service = new MatchService(context, channel, loggerMock.Object);

        // Act
        await service.ResequenceByTimeAsync(tournamentId);

        // Assert
        var resequencedMatches = await context.Matches.OrderBy(m => m.MatchNumber).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(match2.Id, resequencedMatches[0].Id);
        Assert.Equal(1, resequencedMatches[0].MatchNumber);
        Assert.Equal(match1.Id, resequencedMatches[1].Id);
        Assert.Equal(2, resequencedMatches[1].MatchNumber);
    }

    [Fact]
    public async Task ResequenceMatchesAsync_UpdatesMatchNumbersByCustomOrder()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var tournamentId = Guid.NewGuid();
        var roundId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var homeId = Guid.NewGuid();
        var awayId = Guid.NewGuid();

        var matchA = new MatchModel
        {
            Id = Guid.NewGuid(),
            TournamentId = tournamentId,
            TournamentRoundId = roundId,
            RoundTemplateId = templateId,
            HomeTeamId = homeId,
            AwayTeamId = awayId,
            GroupName = "A",
            CourtLocation = "Court 1",
            ScheduledTime = DateTime.Now,
            MatchNumber = 1,
            CreatedBy = "test",
            UpdatedBy = "test"
        };
        var matchB = new MatchModel
        {
            Id = Guid.NewGuid(),
            TournamentId = tournamentId,
            TournamentRoundId = roundId,
            RoundTemplateId = templateId,
            HomeTeamId = homeId,
            AwayTeamId = awayId,
            GroupName = "A",
            CourtLocation = "Court 1",
            ScheduledTime = DateTime.Now,
            MatchNumber = 2,
            CreatedBy = "test",
            UpdatedBy = "test"
        };

        context.Matches.AddRange(matchA, matchB);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var loggerChannelMock = new Mock<ILogger<TournamentChannel>>();
        var channel = new TournamentChannel(loggerChannelMock.Object);
        var loggerMock = new Mock<ILogger<MatchService>>();
        var service = new MatchService(context, channel, loggerMock.Object);

        // Act - reorder B then A
        await service.ResequenceMatchesAsync(tournamentId, new List<Guid> { matchB.Id, matchA.Id });

        // Assert
        var updatedMatchA = await context.Matches.FindAsync([matchA.Id], TestContext.Current.CancellationToken);
        var updatedMatchB = await context.Matches.FindAsync([matchB.Id], TestContext.Current.CancellationToken);

        Assert.NotNull(updatedMatchA);
        Assert.NotNull(updatedMatchB);
        Assert.Equal(1, updatedMatchB.MatchNumber);
        Assert.Equal(2, updatedMatchA.MatchNumber);
    }

    [Fact]
    public async Task GetTournamentScheduleAsync_FiltersDivisionAndOrdersByCourtThenTime()
    {
        using var context = GetInMemoryDbContext();
        var tournamentId = Guid.NewGuid();
        var divisionId = Guid.NewGuid();
        var otherDivisionId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var homeId = Guid.NewGuid();
        var awayId = Guid.NewGuid();
        var tournament = new VolleyballRallyManager.Lib.Models.Tournament
        {
            Id = tournamentId,
            Name = "Test Tournament",
            TournamentDate = DateTime.Now
        };
        var homeTeam = new VolleyballRallyManager.Lib.Models.Team { Id = homeId, Name = "Home", School = "St Jago", Color = "Green" };
        var awayTeam = new VolleyballRallyManager.Lib.Models.Team { Id = awayId, Name = "Away", School = "St Jago", Color = "Gold" };
        var division = new VolleyballRallyManager.Lib.Models.Division { Id = divisionId, Name = "Senior" };
        var otherDivision = new VolleyballRallyManager.Lib.Models.Division { Id = otherDivisionId, Name = "Junior" };
        var matches = new[]
        {
            new MatchModel { TournamentId = tournamentId, Tournament = tournament, DivisionId = divisionId, Division = division, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = templateId, HomeTeamId = homeId, HomeTeam = homeTeam, AwayTeamId = awayId, AwayTeam = awayTeam, GroupName = "A", CourtLocation = "Court 2", ScheduledTime = DateTime.Now.AddHours(1), CreatedBy = "test", UpdatedBy = "test" },
            new MatchModel { TournamentId = tournamentId, Tournament = tournament, DivisionId = divisionId, Division = division, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = templateId, HomeTeamId = homeId, HomeTeam = homeTeam, AwayTeamId = awayId, AwayTeam = awayTeam, GroupName = "A", CourtLocation = "Court 1", ScheduledTime = DateTime.Now.AddHours(2), CreatedBy = "test", UpdatedBy = "test" },
            new MatchModel { TournamentId = tournamentId, Tournament = tournament, DivisionId = divisionId, Division = division, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = templateId, HomeTeamId = homeId, HomeTeam = homeTeam, AwayTeamId = awayId, AwayTeam = awayTeam, GroupName = "A", CourtLocation = "Court 1", ScheduledTime = DateTime.Now.AddHours(1), CreatedBy = "test", UpdatedBy = "test" },
            new MatchModel { TournamentId = tournamentId, Tournament = tournament, DivisionId = otherDivisionId, Division = otherDivision, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = templateId, HomeTeamId = homeId, HomeTeam = homeTeam, AwayTeamId = awayId, AwayTeam = awayTeam, GroupName = "A", CourtLocation = "Court 0", ScheduledTime = DateTime.Now, CreatedBy = "test", UpdatedBy = "test" }
        };
        context.Tournaments.Add(tournament);
        context.Teams.AddRange(homeTeam, awayTeam);
        context.Divisions.AddRange(division, otherDivision);
        context.RoundTemplates.Add(new VolleyballRallyManager.Lib.Models.RoundTemplate
        {
            Id = templateId,
            Name = "Round 1",
            Sequence = 1
        });
        context.Matches.AddRange(matches);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Assert.Equal(4, await context.Matches.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(3, await context.Matches.CountAsync(m => m.TournamentId == tournamentId && m.DivisionId == divisionId, TestContext.Current.CancellationToken));
        var service = CreateMatchService(context);

        var result = await service.GetTournamentScheduleAsync(tournamentId, divisionId);

        Assert.Equal(new[] { matches[2].Id, matches[1].Id, matches[0].Id }, result.Select(m => m.Id).ToArray());
    }

    private static MatchService CreateMatchService(ApplicationDbContext context)
    {
        var channel = new TournamentChannel(new Mock<ILogger<TournamentChannel>>().Object);
        return new MatchService(context, channel, new Mock<ILogger<MatchService>>().Object);
    }
}
