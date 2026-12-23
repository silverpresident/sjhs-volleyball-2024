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
        var tournamentId = Guid.NewGuid();
        var divisionId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var roundId = Guid.NewGuid();
        var homeTeamId = Guid.NewGuid();
        var awayTeamId = Guid.NewGuid();
        context.AddRange(
            new Tournament { Id = tournamentId, Name = "Test", TournamentDate = DateTime.Today },
            new Division { Id = divisionId, Name = "Male" },
            new RoundTemplate { Id = templateId, Name = "Round 1", Sequence = 1 },
            new Team { Id = homeTeamId, Name = "Home", School = "School H", Color = "Green" },
            new Team { Id = awayTeamId, Name = "Away", School = "School A", Color = "Gold" },
            new TournamentRound { Id = roundId, TournamentId = tournamentId, DivisionId = divisionId, RoundTemplateId = templateId, RoundNumber = 1 });
        var match = new MatchModel
        {
            Id = Guid.NewGuid(), TournamentId = tournamentId, TournamentRoundId = roundId,
            RoundTemplateId = templateId, DivisionId = divisionId, HomeTeamId = homeTeamId, AwayTeamId = awayTeamId,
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

    [Fact]
    public async Task UpdateTournamentDivisionsAsync_ReplacesAssociationsWithoutDuplicatingExistingRows()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new ApplicationDbContext(options);
        var tournament = new Tournament { Id = Guid.NewGuid(), Name = "Active", TournamentDate = DateTime.Today, IsActive = true };
        var currentDivision = new Division { Id = Guid.NewGuid(), Name = "Male" };
        var addedDivision = new Division { Id = Guid.NewGuid(), Name = "Female" };
        context.AddRange(tournament, currentDivision, addedDivision);
        context.TournamentDivisions.Add(new TournamentDivision
        {
            Id = Guid.NewGuid(), TournamentId = tournament.Id, DivisionId = currentDivision.Id,
            Tournament = tournament, Division = currentDivision
        });
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        var service = new ActiveTournamentService(context, Mock.Of<ILogger<ActiveTournamentService>>(), Mock.Of<ITournamentService>());

        await service.UpdateTournamentDivisionsAsync(new List<Guid> { currentDivision.Id, addedDivision.Id, currentDivision.Id });

        var assignedIds = await context.TournamentDivisions.Select(td => td.DivisionId).ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(2, assignedIds.Count);
        Assert.Contains(currentDivision.Id, assignedIds);
        Assert.Contains(addedDivision.Id, assignedIds);
    }

}
