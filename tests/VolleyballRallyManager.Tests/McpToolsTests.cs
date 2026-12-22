using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using VolleyballRallyManager.Lib.McpTools;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;
using Xunit;
using MatchModel = VolleyballRallyManager.Lib.Models.Match;

namespace VolleyballRallyManager.Tests;

public class McpToolsTests
{
    private readonly Mock<IHttpContextAccessor> _httpContextAccessorMock;

    public McpToolsTests()
    {
        _httpContextAccessorMock = new Mock<IHttpContextAccessor>();
        var claimsPrincipal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.Name, "testuser@stjago.edu"),
            new Claim(ClaimTypes.NameIdentifier, "test-user-id"),
            new Claim(ClaimTypes.Role, "Administrator")
        }, "TestAuth"));

        var httpContext = new DefaultHttpContext
        {
            User = claimsPrincipal
        };

        _httpContextAccessorMock.Setup(h => h.HttpContext).Returns(httpContext);
    }

    [Fact]
    public async Task TeamsMcpTools_GetTeams_ReturnsJsonList()
    {
        // Arrange
        var teamServiceMock = new Mock<ITeamService>();
        teamServiceMock.Setup(s => s.GetTeamsAsync()).ReturnsAsync(new List<Team>
        {
            new Team { Id = Guid.NewGuid(), Name = "Lions", School = "St Jago High", Color = "Gold" }
        });

        var loggerMock = new Mock<ILogger<TeamsMcpTools>>();
        var tools = new TeamsMcpTools(teamServiceMock.Object, _httpContextAccessorMock.Object, loggerMock.Object);

        // Act
        var json = await tools.GetTeamsAsync();

        // Assert
        Assert.NotNull(json);
        Assert.Contains("Lions", json);
    }

    [Fact]
    public async Task TeamsMcpTools_CreateTeam_ReturnsSuccessJson()
    {
        // Arrange
        var teamServiceMock = new Mock<ITeamService>();
        teamServiceMock.Setup(s => s.CreateTeamAsync(It.IsAny<Team>()))
            .ReturnsAsync((Team t) => t);

        var loggerMock = new Mock<ILogger<TeamsMcpTools>>();
        var tools = new TeamsMcpTools(teamServiceMock.Object, _httpContextAccessorMock.Object, loggerMock.Object);

        // Act
        var json = await tools.CreateTeamAsync("Eagles", "St Jago", "Green");

        // Assert
        Assert.NotNull(json);
        Assert.Contains("success\":true", json);
    }

    [Fact]
    public async Task MatchesMcpTools_GetMatches_ReturnsJsonList()
    {
        // Arrange
        var matchServiceMock = new Mock<IMatchService>();
        var tournamentRoundServiceMock = new Mock<ITournamentRoundService>();
        matchServiceMock.Setup(s => s.GetMatchesAsync()).ReturnsAsync(new List<MatchModel>
        {
            new MatchModel
            {
                Id = Guid.NewGuid(),
                MatchNumber = 1,
                HomeTeamId = Guid.NewGuid(),
                AwayTeamId = Guid.NewGuid(),
                TournamentRoundId = Guid.NewGuid(),
                RoundTemplateId = Guid.NewGuid(),
                ScheduledTime = DateTime.Now,
                CourtLocation = "Court 1",
                GroupName = "Group A"
            }
        });

        var loggerMock = new Mock<ILogger<MatchesMcpTools>>();
        var tools = new MatchesMcpTools(matchServiceMock.Object, tournamentRoundServiceMock.Object, _httpContextAccessorMock.Object, loggerMock.Object);

        // Act
        var json = await tools.GetMatchesAsync();

        // Assert
        Assert.NotNull(json);
        Assert.Contains("matchNumber\":1", json);
    }

    [Fact]
    public async Task BulletinsMcpTools_GetBulletins_ReturnsJsonList()
    {
        // Arrange
        var bulletinServiceMock = new Mock<IBulletinService>();
        bulletinServiceMock.Setup(s => s.GetAllBulletinsAsync(false)).ReturnsAsync(new List<Bulletin>
        {
            new Bulletin { Id = Guid.NewGuid(), Content = "Welcome to Tournament" }
        });

        var loggerMock = new Mock<ILogger<BulletinsMcpTools>>();
        var tools = new BulletinsMcpTools(bulletinServiceMock.Object, _httpContextAccessorMock.Object, loggerMock.Object);

        // Act
        var json = await tools.GetBulletinsAsync();

        // Assert
        Assert.NotNull(json);
        Assert.Contains("Welcome to Tournament", json);
    }

    [Fact]
    public async Task ChatMcpTools_GetChatRooms_ReturnsJsonList()
    {
        // Arrange
        var chatServiceMock = new Mock<IChatService>();
        chatServiceMock.Setup(s => s.GetPublicRoomsAsync()).ReturnsAsync(new List<ChatRoom>
        {
            new ChatRoom { Id = Guid.NewGuid(), Name = "General Discussion" }
        });

        var loggerMock = new Mock<ILogger<ChatMcpTools>>();
        var tools = new ChatMcpTools(chatServiceMock.Object, _httpContextAccessorMock.Object, loggerMock.Object);

        // Act
        var json = await tools.GetChatRoomsAsync();

        // Assert
        Assert.NotNull(json);
        Assert.Contains("General Discussion", json);
    }

    [Fact]
    public async Task TournamentsMcpTools_UpdateTournamentRules_SavesMarkdownRules()
    {
        var tournamentId = Guid.NewGuid();
        var tournament = new Tournament { Id = tournamentId, Name = "Rally Cup" };
        var tournamentServiceMock = new Mock<ITournamentService>();
        tournamentServiceMock.Setup(s => s.GetTournamentByIdAsync(tournamentId)).ReturnsAsync(tournament);
        tournamentServiceMock.Setup(s => s.UpdateTournamentAsync(tournament)).Returns(Task.CompletedTask);
        var divisionServiceMock = new Mock<IDivisionService>();
        var ranksServiceMock = new Mock<IRanksService>();
        var loggerMock = new Mock<ILogger<TournamentsMcpTools>>();
        var tools = new TournamentsMcpTools(tournamentServiceMock.Object, divisionServiceMock.Object, ranksServiceMock.Object, _httpContextAccessorMock.Object, loggerMock.Object);

        var markdown = "# Rally Cup Rules\n\n- Play fair";
        var result = await tools.UpdateTournamentRulesAsync(tournamentId.ToString(), markdown);

        Assert.Contains("\"success\":true", result);
        Assert.Equal(markdown, tournament.RulesMarkdown);
        tournamentServiceMock.Verify(s => s.UpdateTournamentAsync(tournament), Times.Once);
    }
}
