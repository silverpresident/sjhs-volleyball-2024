using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;

namespace VolleyballRallyManager.App.Controllers;

[ApiController]
[Route("oauth")]
public class OAuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<OAuthController> _logger;

    public OAuthController(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        IConfiguration configuration,
        ILogger<OAuthController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("token")]
    [Consumes("application/x-www-form-urlencoded", "application/json")]
    public async Task<IActionResult> Token(
        [FromForm] string? grant_type,
        [FromForm] string? username,
        [FromForm] string? password,
        [FromForm] string? client_id,
        [FromBody] TokenRequestModel? jsonRequest)
    {
        var reqGrantType = grant_type ?? jsonRequest?.grant_type ?? "password";
        var reqUsername = username ?? jsonRequest?.username;
        var reqPassword = password ?? jsonRequest?.password;

        if (reqGrantType != "password")
        {
            return BadRequest(new { error = "unsupported_grant_type", error_description = "Only 'password' grant type is supported." });
        }

        if (string.IsNullOrEmpty(reqUsername) || string.IsNullOrEmpty(reqPassword))
        {
            return BadRequest(new { error = "invalid_request", error_description = "Username and password are required." });
        }

        var user = await _userManager.FindByNameAsync(reqUsername) ?? await _userManager.FindByEmailAsync(reqUsername);
        if (user == null)
        {
            _logger.LogWarning("OAuth token request failed: user {Username} not found", reqUsername);
            return BadRequest(new { error = "invalid_grant", error_description = "Invalid credentials." });
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, reqPassword, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            _logger.LogWarning("OAuth token request failed: invalid password for user {Username}", reqUsername);
            return BadRequest(new { error = "invalid_grant", error_description = "Invalid credentials." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName ?? user.Email ?? user.Id),
            new Claim(ClaimTypes.Email, user.Email ?? "")
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var jwtSecret = _configuration["Jwt:SecretKey"] ?? "SuperSecretKeyForStJagoVolleyballRallyManager2025_MCP_OAuth2TokenKey!";
        var jwtIssuer = _configuration["Jwt:Issuer"] ?? "VolleyballRallyManager";
        var jwtAudience = _configuration["Jwt:Audience"] ?? "VolleyballRallyManagerClients";
        var expirationHours = 12;

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            expires: DateTime.Now.AddHours(expirationHours),
            signingCredentials: creds
        );

        var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

        _logger.LogInformation("Successfully issued OAuth JWT token for user {Username}", user.UserName);

        return Ok(new
        {
            access_token = tokenString,
            token_type = "Bearer",
            expires_in = (int)TimeSpan.FromHours(expirationHours).TotalSeconds,
            scope = "mcp"
        });
    }

    [HttpGet("authorize")]
    public IActionResult Authorize([FromQuery] string redirect_uri, [FromQuery] string? state)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var targetUri = $"{redirect_uri}?code=session_authorized&state={state}";
            return Redirect(targetUri);
        }

        return Redirect($"/Account/Login?returnUrl={Url.Action("Authorize", "OAuth", new { redirect_uri, state })}");
    }

    public class TokenRequestModel
    {
        public string? grant_type { get; set; }
        public string? username { get; set; }
        public string? password { get; set; }
    }
}
