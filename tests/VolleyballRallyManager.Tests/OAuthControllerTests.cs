using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using VolleyballRallyManager.App.Controllers;
using VolleyballRallyManager.Lib.Services;
using Xunit;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace VolleyballRallyManager.Tests;

public class OAuthControllerTests
{
    private readonly Mock<UserManager<IdentityUser>> _userManagerMock;
    private readonly Mock<IOAuthFlowService> _oauthFlowServiceMock;
    private readonly IConfiguration _configuration;
    private readonly Mock<ILogger<OAuthController>> _loggerMock;

    public OAuthControllerTests()
    {
        var userStoreMock = new Mock<IUserStore<IdentityUser>>();
        _userManagerMock = new Mock<UserManager<IdentityUser>>(userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        _oauthFlowServiceMock = new Mock<IOAuthFlowService>();

        var inMemorySettings = new Dictionary<string, string?>
        {
            {"Jwt:SecretKey", "SuperSecretKeyForStJagoVolleyballRallyManager2025_MCP_OAuth2TokenKey!"},
            {"Jwt:Issuer", "VolleyballRallyManager"},
            {"Jwt:Audience", "VolleyballRallyManagerClients"}
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(inMemorySettings)
            .Build();

        _loggerMock = new Mock<ILogger<OAuthController>>();
    }

    [Fact]
    public async Task TokenEndpoint_ValidAuthorizationCode_ReturnsAccessToken()
    {
        // Arrange
        var testUser = new IdentityUser { Id = "user-123", UserName = "admin@example.com", Email = "admin@example.com" };
        _userManagerMock.Setup(m => m.FindByIdAsync(testUser.Id)).ReturnsAsync(testUser);
        _userManagerMock.Setup(m => m.GetRolesAsync(testUser)).ReturnsAsync(new List<string> { "Administrator" });
        _oauthFlowServiceMock
            .Setup(s => s.ConsumeAuthorizationCodeAsync("valid-code", "client-123", "https://client.example/callback", "a-valid-code-verifier-that-is-long-enough-extra", null))
            .ReturnsAsync(new OAuthAuthorizationGrant(testUser.Id));

        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("app.example");
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await controller.Token("authorization_code", "valid-code", "client-123", "https://client.example/callback", "a-valid-code-verifier-that-is-long-enough-extra", null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
        var json = System.Text.Json.JsonSerializer.Serialize(okResult.Value);
        Assert.Contains("access_token", json);
        Assert.Contains("Bearer", json);
    }

    [Fact]
    public async Task TokenEndpoint_InvalidAuthorizationCode_ReturnsBadRequest()
    {
        // Arrange
        var testUser = new IdentityUser { Id = "user-123", UserName = "admin@example.com", Email = "admin@example.com" };
        _oauthFlowServiceMock
            .Setup(s => s.ConsumeAuthorizationCodeAsync("invalid-code", "client-123", "https://client.example/callback", "a-valid-code-verifier-that-is-long-enough-extra", null))
            .ReturnsAsync((OAuthAuthorizationGrant?)null);

        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);

        // Act
        var result = await controller.Token("authorization_code", "invalid-code", "client-123", "https://client.example/callback", "a-valid-code-verifier-that-is-long-enough-extra", null);

        // Assert
        var badResult = Assert.IsType<BadRequestObjectResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(badResult.Value);
        Assert.Contains("invalid_grant", json);
    }
}
