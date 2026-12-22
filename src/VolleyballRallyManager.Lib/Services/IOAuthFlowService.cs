namespace VolleyballRallyManager.Lib.Services;

/// <summary>Persists OAuth clients and manages single-use PKCE authorization codes.</summary>
public interface IOAuthFlowService
{
    Task<string> RegisterClientAsync(IReadOnlyCollection<string> redirectUris, string? clientName = null, CancellationToken cancellationToken = default);
    Task<string?> GetClientNameAsync(string clientId, CancellationToken cancellationToken = default);
    Task<bool> IsRedirectUriRegisteredAsync(string clientId, string redirectUri, CancellationToken cancellationToken = default);
    Task<string> CreateAuthorizationCodeAsync(string userId, string clientId, string redirectUri, string codeChallenge, string? resource, CancellationToken cancellationToken = default);
    Task<OAuthAuthorizationGrant?> ConsumeAuthorizationCodeAsync(string code, string clientId, string redirectUri, string codeVerifier, string? resource, CancellationToken cancellationToken = default);
}

/// <summary>Validated authorization grant returned after a successful PKCE exchange.</summary>
public sealed record OAuthAuthorizationGrant(string UserId);
