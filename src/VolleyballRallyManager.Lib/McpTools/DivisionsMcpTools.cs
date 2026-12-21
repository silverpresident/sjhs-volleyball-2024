using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>MCP operations for division administration.</summary>
public sealed class DivisionsMcpTools(IDivisionService service, IHttpContextAccessor accessor, ILogger<DivisionsMcpTools> logger) : McpToolBase(accessor)
{
    [McpServerTool, Description("Lists tournament divisions.")]
    public async Task<string> GetDivisionsAsync()
    {
        RequireAuthenticated();
        return McpJson.Success((await service.GetAllAsync()).Select(d => new { d.Id, d.Name, d.ColorHex }));
    }

    [McpServerTool, Description("Gets a division by GUID.")]
    public async Task<string> GetDivisionAsync(string divisionId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(divisionId, out var id)) return McpJson.Error("divisionId must be a GUID.");
        var d = await service.GetByIdAsync(id);
        return d == null ? McpJson.Error("Division not found.") : McpJson.Success(new { d.Id, d.Name, d.ColorHex });
    }

    [McpServerTool, Description("Creates a division.")]
    public async Task<string> CreateDivisionAsync(string name, string colorHex = "#007bff")
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(colorHex)) return McpJson.Error("name and colorHex are required.");
        var d = await service.CreateAsync(name, colorHex, CurrentUserId);
        logger.LogInformation("MCP user {UserId} created division {DivisionId}", CurrentUserId, d.Id);
        return McpJson.Success(new { d.Id, d.Name, d.ColorHex });
    }

    [McpServerTool, Description("Updates a division.")]
    public async Task<string> UpdateDivisionAsync(string divisionId, string name, string colorHex = "#007bff")
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(divisionId, out var id)) return McpJson.Error("divisionId must be a GUID.");
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(colorHex)) return McpJson.Error("name and colorHex are required.");
        var d = await service.UpdateAsync(id, name, colorHex, CurrentUserId);
        return d == null ? McpJson.Error("Division not found.") : McpJson.Success(new { d.Id, d.Name, d.ColorHex });
    }

    [McpServerTool, Description("Deletes a division if it is not used by a tournament, team, or round.")]
    public async Task<string> DeleteDivisionAsync(string divisionId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(divisionId, out var id)) return McpJson.Error("divisionId must be a GUID.");
        var deleted = await service.DeleteAsync(id);
        return deleted ? McpJson.Success(new { divisionId = id, deleted = true }) : McpJson.Error("Division was not found or is still in use.");
    }
}
