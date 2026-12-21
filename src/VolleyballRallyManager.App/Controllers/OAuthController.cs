using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.App.Controllers;

[ApiController]
[Route("oauth")]
public sealed class OAuthController : ControllerBase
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
        if (request.RedirectUris is not { Length: > 0 } || request.RedirectUris.Any(uri => !Uri.TryCreate(uri, UriKind.Absolute, out _)))
            return BadRequest(new { error = "invalid_redirect_uri" });

        var id = await _oauthFlowService.RegisterClientAsync(request.RedirectUris, cancellationToken);
        return Ok(new { client_id = id, redirect_uris = request.RedirectUris, token_endpoint_auth_method = "none", grant_types = new[] { "authorization_code" }, response_types = new[] { "code" } });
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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Unauthorized();
        var code = await _oauthFlowService.CreateAuthorizationCodeAsync(userId, client_id, redirect_uri, code_challenge, resource, cancellationToken);
        var separator = redirect_uri.Contains('?') ? "&" : "?";
        return Redirect($"{redirect_uri}{separator}code={Uri.EscapeDataString(code)}&state={Uri.EscapeDataString(state ?? "")}");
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
        var token = new JwtSecurityToken(_configuration["Jwt:Issuer"], _configuration["Jwt:Audience"], claims,
            expires: DateTime.Now.AddHours(1), signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)), SecurityAlgorithms.HmacSha256));
        _logger.LogInformation("Issued MCP access token for user {UserId}", user.Id);
        return Ok(new { access_token = new JwtSecurityTokenHandler().WriteToken(token), token_type = "Bearer", expires_in = 3600, scope = "mcp" });
    }

    public sealed record ClientRegistration(string[] RedirectUris);
}
