using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace VolleyballRallyManager.App.Controllers;

[ApiController]
[Route("oauth")]
public sealed class OAuthController : ControllerBase
{
    private static readonly ConcurrentDictionary<string, AuthorizationCode> Codes = new();
    private static readonly ConcurrentDictionary<string, string[]> Clients = new();
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OAuthController> _logger;

    public OAuthController(UserManager<IdentityUser> userManager, IConfiguration configuration, ILogger<OAuthController> logger)
    {
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    public IActionResult Register([FromBody] ClientRegistration request)
    {
        if (request.RedirectUris is not { Length: > 0 } || request.RedirectUris.Any(uri => !Uri.TryCreate(uri, UriKind.Absolute, out _)))
            return BadRequest(new { error = "invalid_redirect_uri" });

        var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        Clients[id] = request.RedirectUris;
        return Ok(new { client_id = id, redirect_uris = request.RedirectUris, token_endpoint_auth_method = "none", grant_types = new[] { "authorization_code" }, response_types = new[] { "code" } });
    }

    [AllowAnonymous]
    [HttpGet("authorize")]
    public IActionResult Authorize([FromQuery] string response_type, [FromQuery] string client_id, [FromQuery] string redirect_uri,
        [FromQuery] string code_challenge, [FromQuery] string code_challenge_method, [FromQuery] string? state, [FromQuery] string? resource)
    {
        if (response_type != "code" || code_challenge_method != "S256" || !Clients.TryGetValue(client_id, out var redirects) || !redirects.Contains(redirect_uri))
            return BadRequest(new { error = "invalid_request" });

        var callback = Url.ActionLink(nameof(CompleteAuthorization), values: new { client_id, redirect_uri, code_challenge, state, resource });
        if (User.Identity?.IsAuthenticated != true)
            return new ChallengeResult(IdentityConstants.ApplicationScheme, new Microsoft.AspNetCore.Authentication.AuthenticationProperties { RedirectUri = callback });
        return Redirect(callback!);
    }

    [Authorize]
    [HttpGet("complete")]
    public IActionResult CompleteAuthorization(string client_id, string redirect_uri, string code_challenge, string? state, string? resource)
    {
        if (!Clients.TryGetValue(client_id, out var redirects) || !redirects.Contains(redirect_uri)) return BadRequest();
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Codes[code] = new AuthorizationCode(User.FindFirstValue(ClaimTypes.NameIdentifier)!, client_id, redirect_uri, code_challenge, resource, DateTime.Now.AddMinutes(5));
        var separator = redirect_uri.Contains('?') ? "&" : "?";
        return Redirect($"{redirect_uri}{separator}code={Uri.EscapeDataString(code)}&state={Uri.EscapeDataString(state ?? "")}");
    }

    [AllowAnonymous]
    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> Token([FromForm] string grant_type, [FromForm] string? code, [FromForm] string? client_id,
        [FromForm] string? redirect_uri, [FromForm] string? code_verifier, [FromForm] string? resource)
    {
        if (grant_type != "authorization_code" || code is null || client_id is null || redirect_uri is null || code_verifier is null || !Codes.TryRemove(code, out var authCode))
            return BadRequest(new { error = "invalid_grant" });
        if (authCode.ExpiresAt < DateTime.Now || authCode.ClientId != client_id || authCode.RedirectUri != redirect_uri ||
            authCode.Resource != resource || !Clients.ContainsKey(client_id) || !CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Base64UrlEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(code_verifier)))), Encoding.ASCII.GetBytes(authCode.CodeChallenge)))
            return BadRequest(new { error = "invalid_grant" });

        var user = await _userManager.FindByIdAsync(authCode.UserId);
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
    private sealed record AuthorizationCode(string UserId, string ClientId, string RedirectUri, string CodeChallenge, string? Resource, DateTime ExpiresAt);
}
