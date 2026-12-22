using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Models;

namespace VolleyballRallyManager.Lib.Services;

/// <inheritdoc />
public sealed class OAuthFlowService : IOAuthFlowService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<OAuthFlowService> _logger;

    public OAuthFlowService(ApplicationDbContext db, ILogger<OAuthFlowService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string> RegisterClientAsync(IReadOnlyCollection<string> redirectUris, string? clientName = null, CancellationToken cancellationToken = default)
    {
        var clientId = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        _db.OAuthClients.Add(new OAuthClient
        {
            ClientId = clientId,
            ClientName = string.IsNullOrWhiteSpace(clientName) ? null : clientName.Trim(),
            RedirectUrisJson = JsonSerializer.Serialize(redirectUris)
        });
        await _db.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Registered OAuth public client {ClientId}", clientId);
        return clientId;
    }

    /// <inheritdoc />
    public Task<string?> GetClientNameAsync(string clientId, CancellationToken cancellationToken = default) =>
        _db.OAuthClients.AsNoTracking()
            .Where(client => client.ClientId == clientId)
            .Select(client => client.ClientName)
            .SingleOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<bool> IsRedirectUriRegisteredAsync(string clientId, string redirectUri, CancellationToken cancellationToken = default)
    {
        var registeredUris = await _db.OAuthClients.AsNoTracking()
            .Where(client => client.ClientId == clientId)
            .Select(client => client.RedirectUrisJson)
            .SingleOrDefaultAsync(cancellationToken);
        return registeredUris is not null &&
            (JsonSerializer.Deserialize<string[]>(registeredUris)?.Any(uri => RedirectUriMatches(uri, redirectUri)) ?? false);
    }

    /// <inheritdoc />
    public async Task<string> CreateAuthorizationCodeAsync(string userId, string clientId, string redirectUri, string codeChallenge, string? resource, CancellationToken cancellationToken = default)
    {
        await _db.OAuthAuthorizationCodes.Where(item => item.ExpiresAt <= DateTime.Now).ExecuteDeleteAsync(cancellationToken);
        var code = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        _db.OAuthAuthorizationCodes.Add(new OAuthAuthorizationCode
        {
            CodeHash = Hash(code), ClientId = clientId, UserId = userId, RedirectUri = redirectUri,
            CodeChallenge = codeChallenge, Resource = resource, ExpiresAt = DateTime.Now.AddMinutes(5)
        });
        await _db.SaveChangesAsync(cancellationToken);
        return code;
    }

    /// <inheritdoc />
    public async Task<OAuthAuthorizationGrant?> ConsumeAuthorizationCodeAsync(string code, string clientId, string redirectUri, string codeVerifier, string? resource, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var codeHash = Hash(code);
        var stored = await _db.OAuthAuthorizationCodes.SingleOrDefaultAsync(item => item.CodeHash == codeHash, cancellationToken);
        if (stored is null || stored.ExpiresAt < DateTime.Now || stored.ClientId != clientId || stored.RedirectUri != redirectUri || stored.Resource != resource)
            return null;

        var expected = Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(codeVerifier)));
        var expectedBytes = Encoding.ASCII.GetBytes(expected);
        var challengeBytes = Encoding.ASCII.GetBytes(stored.CodeChallenge);
        if (expectedBytes.Length != challengeBytes.Length || !CryptographicOperations.FixedTimeEquals(expectedBytes, challengeBytes)) return null;

        var grant = new OAuthAuthorizationGrant(stored.UserId);
        _db.OAuthAuthorizationCodes.Remove(stored);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return grant;
    }

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static bool RedirectUriMatches(string registered, string requested)
    {
        if (string.Equals(registered, requested, StringComparison.Ordinal)) return true;
        if (!Uri.TryCreate(registered, UriKind.Absolute, out var expected) || !Uri.TryCreate(requested, UriKind.Absolute, out var actual)) return false;
        var isLoopback = expected.Scheme == Uri.UriSchemeHttp &&
            (expected.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) || expected.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase));
        return isLoopback && actual.Scheme == expected.Scheme &&
            actual.Host.Equals(expected.Host, StringComparison.OrdinalIgnoreCase) &&
            actual.Port > 0 && expected.Port > 0 && actual.AbsolutePath == expected.AbsolutePath &&
            actual.Query == expected.Query && actual.Fragment == expected.Fragment;
    }

    private static string Base64UrlEncode(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
