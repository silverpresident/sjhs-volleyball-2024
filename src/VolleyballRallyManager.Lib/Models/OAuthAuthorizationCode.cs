namespace VolleyballRallyManager.Lib.Models;

/// <summary>Short lived, single-use PKCE authorization code.</summary>
public sealed class OAuthAuthorizationCode : BaseEntity
{
    public string CodeHash { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string RedirectUri { get; set; } = string.Empty;
    public string CodeChallenge { get; set; } = string.Empty;
    public string? Resource { get; set; }
    public DateTime ExpiresAt { get; set; }
}
