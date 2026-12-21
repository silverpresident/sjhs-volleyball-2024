using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>MCP tools for round template definitions.</summary>
public sealed class RoundTemplatesMcpTools : McpToolBase
{
    private readonly IRoundService _service;
    private readonly ILogger<RoundTemplatesMcpTools> _logger;

    public RoundTemplatesMcpTools(IRoundService service, IHttpContextAccessor accessor, ILogger<RoundTemplatesMcpTools> logger) : base(accessor)
    { _service = service; _logger = logger; }

    [McpServerTool, Description("Lists all round templates.")]
    public async Task<string> GetRoundTemplatesAsync()
    {
        RequireAuthenticated();
        return McpJson.Success((await _service.GetAllRoundsAsync()).Select(ToSummary));
    }

    [McpServerTool, Description("Gets a round template by GUID.")]
    public async Task<string> GetRoundTemplateAsync(string roundTemplateId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roundTemplateId, out var id)) return McpJson.Error("roundTemplateId must be a GUID.");
        var round = await _service.GetRoundByIdAsync(id);
        return round == null ? McpJson.Error("Round template not found.") : McpJson.Success(ToSummary(round));
    }

    [McpServerTool, Description("Creates a round template.")]
    public async Task<string> CreateRoundTemplateAsync(string name, int sequence, int recommendedQualifyingTeamsCount = 0, string matchGenerationStrategy = "RoundRobin", string teamSelectionStrategy = "TopByPoints", bool isPlayoff = false)
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(name) || sequence < 0 || recommendedQualifyingTeamsCount < 0) return McpJson.Error("name is required and counts cannot be negative.");
        if (!Enum.TryParse<MatchGenerationStrategy>(matchGenerationStrategy, true, out var matchStrategy) || !Enum.TryParse<TeamSelectionStrategy>(teamSelectionStrategy, true, out var teamStrategy)) return McpJson.Error("A round strategy is invalid.");
        var round = new RoundTemplate { Name = name.Trim(), Sequence = sequence, RecommendedQualifyingTeamsCount = recommendedQualifyingTeamsCount, RecommendedMatchGenerationStrategy = matchStrategy, RecommendedTeamSelectionStrategy = teamStrategy, IsPlayoff = isPlayoff, CreatedBy = CurrentUserId };
        await _service.CreateRoundAsync(round);
        _logger.LogInformation("MCP user {UserId} created round template {RoundId}", CurrentUserId, round.Id);
        return McpJson.Success(ToSummary(round));
    }

    [McpServerTool, Description("Updates a round template.")]
    public async Task<string> UpdateRoundTemplateAsync(string roundTemplateId, string name, int sequence, int recommendedQualifyingTeamsCount = 0, string matchGenerationStrategy = "RoundRobin", string teamSelectionStrategy = "TopByPoints", bool isPlayoff = false)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roundTemplateId, out var id)) return McpJson.Error("roundTemplateId must be a GUID.");
        if (string.IsNullOrWhiteSpace(name) || sequence < 0 || recommendedQualifyingTeamsCount < 0) return McpJson.Error("name is required and counts cannot be negative.");
        if (!Enum.TryParse<MatchGenerationStrategy>(matchGenerationStrategy, true, out var matchStrategy) || !Enum.TryParse<TeamSelectionStrategy>(teamSelectionStrategy, true, out var teamStrategy)) return McpJson.Error("A round strategy is invalid.");
        var round = await _service.GetRoundByIdAsync(id);
        if (round == null) return McpJson.Error("Round template not found.");
        round.Name = name.Trim(); round.Sequence = sequence; round.RecommendedQualifyingTeamsCount = recommendedQualifyingTeamsCount; round.RecommendedMatchGenerationStrategy = matchStrategy; round.RecommendedTeamSelectionStrategy = teamStrategy; round.IsPlayoff = isPlayoff; round.UpdatedBy = CurrentUserId; round.UpdatedAt = DateTime.Now;
        await _service.UpdateRoundAsync(round);
        return McpJson.Success(ToSummary(round));
    }

    private static object ToSummary(RoundTemplate r) => new { r.Id, r.Name, r.Sequence, r.RecommendedQualifyingTeamsCount, r.RecommendedMatchGenerationStrategy, r.RecommendedTeamSelectionStrategy, r.IsPlayoff };
}
