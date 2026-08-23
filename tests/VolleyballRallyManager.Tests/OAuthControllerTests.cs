using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using VolleyballRallyManager.App.Controllers;
using Xunit;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace VolleyballRallyManager.Tests;

public class OAuthControllerTests
{
    private readonly Mock<UserManager<IdentityUser>> _userManagerMock;
    private readonly Mock<SignInManager<IdentityUser>> _signInManagerMock;
    private readonly IConfiguration _configuration;
    private readonly Mock<ILogger<OAuthController>> _loggerMock;

    public OAuthControllerTests()
    {
        var userStoreMock = new Mock<IUserStore<IdentityUser>>();
        _userManagerMock = new Mock<UserManager<IdentityUser>>(userStoreMock.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var contextAccessorMock = new Mock<IHttpContextAccessor>();
        var userClaimsPrincipalFactoryMock = new Mock<IUserClaimsPrincipalFactory<IdentityUser>>();
        _signInManagerMock = new Mock<SignInManager<IdentityUser>>(_userManagerMock.Object, contextAccessorMock.Object, userClaimsPrincipalFactoryMock.Object, null!, null!, null!, null!);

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
    public async Task TokenEndpoint_ValidCredentials_ReturnsAccessToken()
    {
        // Arrange
        var testUser = new IdentityUser { Id = "user-123", UserName = "admin@example.com", Email = "admin@example.com" };
        _userManagerMock.Setup(m => m.FindByNameAsync("admin@example.com")).ReturnsAsync(testUser);
        _userManagerMock.Setup(m => m.GetRolesAsync(testUser)).ReturnsAsync(new List<string> { "Administrator" });
        _signInManagerMock.Setup(s => s.CheckPasswordSignInAsync(testUser, "vbr-admin123", false))
            .ReturnsAsync(IdentitySignInResult.Success);

        var controller = new OAuthController(_userManagerMock.Object, _signInManagerMock.Object, _configuration, _loggerMock.Object);

        // Act
        var result = await controller.Token("password", "admin@example.com", "vbr-admin123", null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
        var json = System.Text.Json.JsonSerializer.Serialize(okResult.Value);
        Assert.Contains("access_token", json);
        Assert.Contains("Bearer", json);
    }

    [Fact]
    public async Task TokenEndpoint_InvalidPassword_ReturnsBadRequest()
    {
        // Arrange
        var testUser = new IdentityUser { Id = "user-123", UserName = "admin@example.com", Email = "admin@example.com" };
        _userManagerMock.Setup(m => m.FindByNameAsync("admin@example.com")).ReturnsAsync(testUser);
        _signInManagerMock.Setup(s => s.CheckPasswordSignInAsync(testUser, "wrongpass", false))
            .ReturnsAsync(IdentitySignInResult.Failed);

        var controller = new OAuthController(_userManagerMock.Object, _signInManagerMock.Object, _configuration, _loggerMock.Object);

        // Act
        var result = await controller.Token("password", "admin@example.com", "wrongpass", null, null);

        // Assert
        var badResult = Assert.IsType<BadRequestObjectResult>(result);
        var json = System.Text.Json.JsonSerializer.Serialize(badResult.Value);
        Assert.Contains("invalid_grant", json);
    }
}
