using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>Authenticated MCP operations for tournament awards.</summary>
public sealed class TournamentAwardsMcpTools(ITournamentAwardService awards, IHttpContextAccessor accessor, ILogger<TournamentAwardsMcpTools> logger) : McpToolBase(accessor)
{
    [McpServerTool, Description("Lists tournament awards, including internal notes. Requires Administrator.")]
    public async Task<string> GetTournamentAwardsAsync()
    {
        RequireRole("Administrator");
        return McpJson.Success((await awards.GetAllAsync()).Select(a => new { a.Id, a.Label, a.Recipient, a.PublicNote, a.TournamentId, Tournament = a.Tournament.Name, a.DivisionId, Division = a.Division?.Name, a.IsPublished, a.InternalNote }));
    }

    [McpServerTool, Description("Creates an award for a tournament. Requires Administrator.")]
    public async Task<string> CreateTournamentAwardAsync(string label, string recipient, string publicNote, string tournamentId, string? divisionId = null, bool isPublished = false, string internalNote = "")
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var tid) || (divisionId != null && !Guid.TryParse(divisionId, out _))) return McpJson.Error("Tournament and optional division IDs must be GUIDs.");
        if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(recipient)) return McpJson.Error("Label and recipient are required.");
        var award = await awards.CreateAsync(new TournamentAward { Label = label.Trim(), Recipient = recipient.Trim(), PublicNote = publicNote, TournamentId = tid, DivisionId = string.IsNullOrWhiteSpace(divisionId) ? null : Guid.Parse(divisionId), IsPublished = isPublished, InternalNote = internalNote }, CurrentUserName);
        logger.LogInformation("MCP user {UserId} created tournament award {AwardId}", CurrentUserId, award.Id);
        return McpJson.Success(new { award.Id, award.Label, award.Recipient, award.IsPublished });
    }

    [McpServerTool, Description("Updates all fields of an award, including its tournament assignment. Requires Administrator.")]
    public async Task<string> UpdateTournamentAwardAsync(string awardId, string label, string recipient, string publicNote, string tournamentId, string? divisionId = null, bool isPublished = false, string internalNote = "")
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(awardId, out var id) || !Guid.TryParse(tournamentId, out var tid) || (!string.IsNullOrWhiteSpace(divisionId) && !Guid.TryParse(divisionId, out _))) return McpJson.Error("Award, tournament, and optional division IDs must be GUIDs.");
        var updated = await awards.UpdateAsync(new TournamentAward { Id = id, Label = label, Recipient = recipient, PublicNote = publicNote, TournamentId = tid, DivisionId = string.IsNullOrWhiteSpace(divisionId) ? null : Guid.Parse(divisionId), IsPublished = isPublished, InternalNote = internalNote }, CurrentUserName);
        return updated == null ? McpJson.Error("Award not found.") : McpJson.Success(new { updated.Id, updated.Label, updated.Recipient, updated.IsPublished });
    }

    [McpServerTool, Description("Deletes a tournament award. Requires Administrator.")]
    public async Task<string> DeleteTournamentAwardAsync(string awardId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(awardId, out var id)) return McpJson.Error("awardId must be a GUID.");
        return await awards.DeleteAsync(id) ? McpJson.Success(new { awardId = id, deleted = true }) : McpJson.Error("Award not found.");
    }

    [McpServerTool, Description("Publishes or unpublishes every award in a tournament. Requires Administrator.")]
    public async Task<string> SetTournamentAwardsPublishedAsync(string tournamentId, bool isPublished)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(tournamentId, out var id)) return McpJson.Error("tournamentId must be a GUID.");
        var changedCount = await awards.SetTournamentPublishedAsync(id, isPublished, CurrentUserName);
        logger.LogInformation("MCP user {UserId} set published={IsPublished} for {ChangedCount} awards in tournament {TournamentId}", CurrentUserId, isPublished, changedCount, id);
        return McpJson.Success(new { tournamentId = id, isPublished, changedCount });
    }
}
