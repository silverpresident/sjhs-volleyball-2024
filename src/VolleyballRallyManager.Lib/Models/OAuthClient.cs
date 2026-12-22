namespace VolleyballRallyManager.Lib.Models;

/// <summary>Registered public OAuth client allowed to use MCP authorization code flow.</summary>
public sealed class OAuthClient : BaseEntity
{
    public string ClientId { get; set; } = string.Empty;
    public string? ClientName { get; set; }
    public string RedirectUrisJson { get; set; } = "[]";
}
