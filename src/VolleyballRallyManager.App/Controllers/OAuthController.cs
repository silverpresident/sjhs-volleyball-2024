using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Controllers;

[ApiController]
[Route("oauth")]
public sealed class OAuthController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IOAuthFlowService _oauthFlowService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OAuthController> _logger;

    public OAuthController(UserManager<IdentityUser> userManager, IOAuthFlowService oauthFlowService, IConfiguration configuration, ILogger<OAuthController> logger)
    {
        _userManager = userManager;
        _oauthFlowService = oauthFlowService;
        _configuration = configuration;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] ClientRegistration request, CancellationToken cancellationToken)
    {
        if (request?.RedirectUris is not { Length: > 0 } || request.RedirectUris.Any(uri => !IsValidRedirectUri(uri)) ||
            request.TokenEndpointAuthMethod is not (null or "none"))
            return BadRequest(new { error = "invalid_redirect_uri" });

        try
        {
            if (request.ClientName?.Length > 256)
                return BadRequest(new { error = "invalid_client_metadata" });

            var id = await _oauthFlowService.RegisterClientAsync(request.RedirectUris, request.ClientName, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new
            {
                client_id = id,
                client_name = request.ClientName,
                redirect_uris = request.RedirectUris,
                grant_types = new[] { "authorization_code" },
                response_types = new[] { "code" },
                token_endpoint_auth_method = "none"
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to register OAuth client");
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "server_error" });
        }
    }

    [AllowAnonymous]
    [HttpGet("authorize")]
    public async Task<IActionResult> Authorize([FromQuery] string response_type, [FromQuery] string client_id, [FromQuery] string redirect_uri,
        [FromQuery] string code_challenge, [FromQuery] string code_challenge_method, [FromQuery] string? state, [FromQuery] string? resource, CancellationToken cancellationToken)
    {
        if (response_type != "code" || code_challenge_method != "S256" || code_challenge.Length != 43 ||
            !await _oauthFlowService.IsRedirectUriRegisteredAsync(client_id, redirect_uri, cancellationToken))
            return BadRequest(new { error = "invalid_request" });

        var callback = Url.ActionLink(nameof(CompleteAuthorization), values: new { client_id, redirect_uri, code_challenge, state, resource });
        if (User.Identity?.IsAuthenticated != true)
            return new ChallengeResult(IdentityConstants.ApplicationScheme, new Microsoft.AspNetCore.Authentication.AuthenticationProperties { RedirectUri = callback });
        return Redirect(callback!);
    }

    [Authorize]
    [HttpGet("complete")]
    public async Task<IActionResult> CompleteAuthorization(string client_id, string redirect_uri, string code_challenge, string? state, string? resource, CancellationToken cancellationToken)
    {
        if (!await _oauthFlowService.IsRedirectUriRegisteredAsync(client_id, redirect_uri, cancellationToken)) return BadRequest();
        var clientName = await _oauthFlowService.GetClientNameAsync(client_id, cancellationToken);
        return View("Consent", new AuthorizationConsentViewModel(client_id, clientName, redirect_uri, code_challenge, state, resource));
    }

    [Authorize]
    [HttpPost("complete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveAuthorization([FromForm] AuthorizationConsentViewModel request, CancellationToken cancellationToken)
    {
        if (!await _oauthFlowService.IsRedirectUriRegisteredAsync(request.ClientId, request.RedirectUri, cancellationToken)) return BadRequest();
        if (!request.Approved)
        {
            var denied = QueryHelpers.AddQueryString(request.RedirectUri, new Dictionary<string, string?>
            {
                ["error"] = "access_denied", ["state"] = request.State
            });
            return Redirect(denied);
        }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        var code = await _oauthFlowService.CreateAuthorizationCodeAsync(userId, request.ClientId, request.RedirectUri, request.CodeChallenge, request.Resource, cancellationToken);
        var callback = QueryHelpers.AddQueryString(request.RedirectUri, new Dictionary<string, string?> { ["code"] = code, ["state"] = request.State });
        return Redirect(callback);
    }

    [AllowAnonymous]
    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> Token([FromForm] string grant_type, [FromForm] string? code, [FromForm] string? client_id,
        [FromForm] string? redirect_uri, [FromForm] string? code_verifier, [FromForm] string? resource)
    {
        if (grant_type != "authorization_code" || code is null || client_id is null || redirect_uri is null ||
            code_verifier is null || code_verifier.Length is < 43 or > 128)
            return BadRequest(new { error = "invalid_grant" });
        var grant = await _oauthFlowService.ConsumeAuthorizationCodeAsync(code, client_id, redirect_uri, code_verifier, resource);
        if (grant is null)
            return BadRequest(new { error = "invalid_grant" });

        var user = await _userManager.FindByIdAsync(grant.UserId);
        if (user is null) return BadRequest(new { error = "invalid_grant" });
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id) };
        claims.AddRange((await _userManager.GetRolesAsync(user)).Select(role => new Claim(ClaimTypes.Role, role)));
        var secret = _configuration["Jwt:SecretKey"] ?? throw new InvalidOperationException("Jwt:SecretKey must be configured.");
        var resourceAudience = resource ?? $"{Request.Scheme}://{Request.Host}/mcp";
        if (!string.Equals(resourceAudience, $"{Request.Scheme}://{Request.Host}/mcp", StringComparison.Ordinal))
            return BadRequest(new { error = "invalid_target" });
        var token = new JwtSecurityToken(_configuration["Jwt:Issuer"], resourceAudience, claims,
            expires: DateTime.Now.AddHours(1), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256));
        _logger.LogInformation("Issued MCP access token for user {UserId}", user.Id);
        return Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token), token_type = "Bearer", expires_in = 3600, scope = "mcp" });
    }

    private static bool IsValidRedirectUri(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)) return false;
        if (uri.Scheme == Uri.UriSchemeHttps) return true;
        return uri.Scheme == Uri.UriSchemeHttp &&
            (uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) &&
            !uri.IsDefaultPort;
    }

    public sealed record ClientRegistration(
        [property: JsonPropertyName("client_name")] string? ClientName,
        [property: JsonPropertyName("redirect_uris")] string[]? RedirectUris,
        [property: JsonPropertyName("grant_types")] string[]? GrantTypes,
        [property: JsonPropertyName("response_types")] string[]? ResponseTypes,
        [property: JsonPropertyName("token_endpoint_auth_method")] string? TokenEndpointAuthMethod);

    public sealed record AuthorizationConsentViewModel(
        string ClientId,
        string? ClientName,
        string RedirectUri,
        string CodeChallenge,
        string? State,
        string? Resource,
        bool Approved = false);
}
