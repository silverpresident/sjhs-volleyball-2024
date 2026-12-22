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

    [Fact]
    public async Task CompleteAuthorization_ShowsConsentAfterValidatingClientRedirect()
    {
        _oauthFlowServiceMock.Setup(service => service.IsRedirectUriRegisteredAsync("client-123", "https://client.example/callback", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _oauthFlowServiceMock.Setup(service => service.GetClientNameAsync("client-123", It.IsAny<CancellationToken>()))
            .ReturnsAsync("MCP Test Client");
        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);

        var result = await controller.CompleteAuthorization("client-123", "https://client.example/callback", new string('a', 43), "state-123", null, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Consent", view.ViewName);
        Assert.Equal("MCP Test Client", Assert.IsType<OAuthController.AuthorizationConsentViewModel>(view.Model).ClientName);
    }

    [Fact]
    public async Task ApproveAuthorization_DeclineRedirectsWithAccessDeniedWithoutCreatingCode()
    {
        _oauthFlowServiceMock.Setup(service => service.IsRedirectUriRegisteredAsync("client-123", "https://client.example/callback", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);
        var request = new OAuthController.AuthorizationConsentViewModel("client-123", null, "https://client.example/callback", new string('a', 43), "state-123", null);

        var result = await controller.ApproveAuthorization(request, CancellationToken.None);

        var redirect = Assert.IsType<RedirectResult>(result);
        Assert.Contains("error=access_denied", redirect.Url);
        Assert.Contains("state=state-123", redirect.Url);
        _oauthFlowServiceMock.Verify(service => service.CreateAuthorizationCodeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("http://127.0.0.1:51234/oauth_callback")]
    [InlineData("http://localhost:51234/oauth_callback")]
    [InlineData("https://client.example/callback")]
    public async Task RegisterEndpoint_AcceptsValidRedirectUrisAndIgnoresUnsupportedGrants(string redirectUri)
    {
        _oauthFlowServiceMock
            .Setup(service => service.RegisterClientAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("generated-client");

        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);
        var request = new OAuthController.ClientRegistration("goose", new[] { redirectUri },
            new[] { "authorization_code", "refresh_token" }, new[] { "code" }, "none");

        var result = await controller.Register(request, CancellationToken.None);

        var created = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Contains("generated-client", System.Text.Json.JsonSerializer.Serialize(created.Value));
        _oauthFlowServiceMock.Verify(service => service.RegisterClientAsync(
            It.Is<IReadOnlyCollection<string>>(uris => uris.Single() == redirectUri), "goose", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterEndpoint_RejectsClientNameLongerThanStorageLimit()
    {
        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);
        var request = new OAuthController.ClientRegistration(new string('x', 257), new[] { "https://client.example/callback" }, null, null, "none");

        var result = await controller.Register(request, CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-uri")]
    [InlineData("http://127.0.0.1/oauth_callback")]
    public async Task RegisterEndpoint_RejectsInvalidRedirectUris(string redirectUri)
    {
        var controller = new OAuthController(_userManagerMock.Object, _oauthFlowServiceMock.Object, _configuration, _loggerMock.Object);
        var request = new OAuthController.ClientRegistration("goose", string.IsNullOrEmpty(redirectUri) ? Array.Empty<string>() : new[] { redirectUri }, null, null, "none");

        var result = await controller.Register(request, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Contains("invalid_redirect_uri", System.Text.Json.JsonSerializer.Serialize(badRequest.Value));
        _oauthFlowServiceMock.Verify(service => service.RegisterClientAsync(It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
