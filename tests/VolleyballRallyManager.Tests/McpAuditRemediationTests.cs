using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;
using VolleyballRallyManager.Lib.Workers;
using Xunit;
using MatchModel = VolleyballRallyManager.Lib.Models.Match;

namespace VolleyballRallyManager.Tests;

public class McpAuditRemediationTests
{
    [Fact]
    public async Task GenerateMatchesForRoundAsync_AppliesConfiguredGroupsBeforeRoundRobin()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var tournament = new Tournament { Id = Guid.NewGuid(), Name = "Test", TournamentDate = DateTime.Today };
        var division = new Division { Id = Guid.NewGuid(), Name = "Male" };
        var template = new RoundTemplate { Id = Guid.NewGuid(), Name = "Preliminary", Sequence = 1 };
        var round = new TournamentRound
        {
            Id = Guid.NewGuid(), TournamentId = tournament.Id, DivisionId = division.Id,
            RoundTemplateId = template.Id, RoundNumber = 1,
            MatchGenerationStrategy = MatchGenerationStrategy.RoundRobin,
            GroupingStrategy = GroupGenerationStrategy.GroupsInRound, GroupsInRound = 2
        };
        context.AddRange(tournament, division, template, round);
        var teams = Enumerable.Range(1, 13).Select(i => new Team
        {
            Id = Guid.NewGuid(), Name = $"Team {i}", School = $"School {i}", Color = "Green"
        }).ToList();
        context.Teams.AddRange(teams);
        context.TournamentRoundTeams.AddRange(teams.Select((team, index) => new TournamentRoundTeam
        {
            Id = Guid.NewGuid(), TournamentId = tournament.Id, DivisionId = division.Id,
            RoundTemplateId = template.Id, TournamentRoundId = round.Id,
            TeamId = team.Id, SeedNumber = index + 1, GroupName = string.Empty
        }));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var ranks = new Mock<IRanksService>();
        var service = new TournamentRoundService(context, ranks.Object, Mock.Of<ILogger<TournamentRoundService>>());

        var matches = await service.GenerateMatchesForRoundAsync(round.Id, DateTime.Today.AddHours(9), 1, 4, 30, "test");

        Assert.Equal(36, matches.Count);
        var groupsByTeam = await context.TournamentRoundTeams.ToDictionaryAsync(t => t.TeamId, t => t.GroupName, TestContext.Current.CancellationToken);
        Assert.Equal(2, groupsByTeam.Values.Distinct().Count());
        Assert.All(matches, match => Assert.Equal(groupsByTeam[match.HomeTeamId], groupsByTeam[match.AwayTeamId]));
    }

    [Fact]
    public async Task GetNextMatchStartTimeAsync_ReturnsEarliestUpcomingUnfinishedMatch()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var tournament = new Tournament { Id = Guid.NewGuid(), Name = "Test", TournamentDate = DateTime.Today, IsActive = true };
        context.Tournaments.Add(tournament);
        var expected = DateTime.Now.AddHours(2);
        context.Matches.AddRange(
            new MatchModel { Id = Guid.NewGuid(), TournamentId = tournament.Id, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = Guid.NewGuid(), HomeTeamId = Guid.NewGuid(), AwayTeamId = Guid.NewGuid(), GroupName = string.Empty, CourtLocation = "Court 1", ScheduledTime = expected.AddHours(1), IsFinished = false },
            new MatchModel { Id = Guid.NewGuid(), TournamentId = tournament.Id, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = Guid.NewGuid(), HomeTeamId = Guid.NewGuid(), AwayTeamId = Guid.NewGuid(), GroupName = string.Empty, CourtLocation = "Court 1", ScheduledTime = expected, IsFinished = false },
            new MatchModel { Id = Guid.NewGuid(), TournamentId = tournament.Id, TournamentRoundId = Guid.NewGuid(), RoundTemplateId = Guid.NewGuid(), HomeTeamId = Guid.NewGuid(), AwayTeamId = Guid.NewGuid(), GroupName = string.Empty, CourtLocation = "Court 1", ScheduledTime = DateTime.Now.AddMinutes(-30), IsFinished = false });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var service = new ActiveTournamentService(context, Mock.Of<ILogger<ActiveTournamentService>>(), Mock.Of<ITournamentService>());

        Assert.Equal(expected, await service.GetNextMatchStartTimeAsync());
    }

    [Fact]
    public async Task StartMatchAsync_CreatesSetOneForImmediateCurrentSetRead()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var match = new MatchModel
        {
            Id = Guid.NewGuid(), TournamentId = Guid.NewGuid(), TournamentRoundId = Guid.NewGuid(),
            RoundTemplateId = Guid.NewGuid(), HomeTeamId = Guid.NewGuid(), AwayTeamId = Guid.NewGuid(),
            GroupName = string.Empty, CourtLocation = "Court 1", ScheduledTime = DateTime.Now
        };
        context.Matches.Add(match);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var channel = new TournamentChannel(Mock.Of<ILogger<TournamentChannel>>());
        var service = new MatchService(context, channel, Mock.Of<ILogger<MatchService>>());

        await service.StartMatchAsync(match.Id, "test-user");
        var currentSet = await service.GetCurrentSetAsync(match.Id);

        Assert.NotNull(currentSet);
        Assert.Equal(1, currentSet.SetNumber);
    }
}
