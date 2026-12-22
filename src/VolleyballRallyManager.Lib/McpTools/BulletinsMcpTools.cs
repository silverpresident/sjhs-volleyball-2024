using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Bulletins.
/// </summary>
public class BulletinsMcpTools : McpToolBase
{
    private readonly IBulletinService _bulletinService;
    private readonly ILogger<BulletinsMcpTools> _logger;

    public BulletinsMcpTools(
        IBulletinService bulletinService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<BulletinsMcpTools> logger) : base(httpContextAccessor)
    {
        _bulletinService = bulletinService;
        _logger = logger;
    }


    [McpServerTool]
    [Description("Retrieves active announcements/bulletins.")]
    public async Task<string> GetBulletinsAsync()
    {
        RequireAuthenticated();
        _logger.LogInformation("MCP Tool get_bulletins invoked by user {User}", CurrentUserName);
        var bulletins = await _bulletinService.GetAllBulletinsAsync(includeHidden: false);
        var result = bulletins.Select(b => new
        {
            b.Id,
            b.Content,
            b.RenderedContent,
            b.Priority,
            b.IsVisible
        });

        return McpJson.Success(result);
    }

    [McpServerTool]
    [Description("Creates a new bulletin notice on behalf of the authenticated user.")]
    public async Task<string> CreateBulletinAsync(
        [Description("Markdown content of the bulletin.")] string content,
        [Description("Priority level (Info, Primary, Secondary, Warning, Danger).")] string priority = "Info")
    {
        RequireRole("Administrator", "Announcer");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool create_bulletin invoked by user {User}", currentUser);

        if (!Enum.TryParse<BulletinPriority>(priority, true, out var prioEnum)) return McpJson.Error("priority is not a supported bulletin priority.");

        var bulletin = new Bulletin
        {
            Id = Guid.NewGuid(),
            Content = content,
            Priority = prioEnum,
            IsVisible = true,
            CreatedAt = DateTime.Now,
            CreatedBy = currentUser
        };

        var created = await _bulletinService.CreateBulletinAsync(bulletin);
        return McpJson.Success(new
        {
            success = created != null,
            bulletinId = created?.Id,
            message = created != null ? "Bulletin created successfully." : "Failed to create bulletin."
        });
    }

    [McpServerTool]
    [Description("Updates an existing bulletin notice on behalf of the authenticated user.")]
    public async Task<string> UpdateBulletinAsync(
        [Description("Bulletin GUID to update.")] string bulletinId,
        [Description("Updated Markdown content.")] string content,
        [Description("Priority level (Info, Primary, Secondary, Warning, Danger).")] string priority = "Info",
        [Description("Whether the bulletin is visible.")] bool isVisible = true)
    {
        RequireRole("Administrator", "Announcer");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool update_bulletin invoked by user {User} for {BulletinId}", currentUser, bulletinId);

        if (!Guid.TryParse(bulletinId, out var id))
        {
            return McpJson.Error("Invalid bulletin GUID format.");
        }

        var bulletin = await _bulletinService.GetBulletinByIdAsync(id);
        if (bulletin == null)
        {
            return McpJson.Error("Bulletin not found.");
        }

        if (!Enum.TryParse<BulletinPriority>(priority, true, out var prioEnum)) return McpJson.Error("priority is not a supported bulletin priority.");
        bulletin.Priority = prioEnum;

        bulletin.Content = content;
        bulletin.IsVisible = isVisible;
        bulletin.UpdatedBy = currentUser;
        bulletin.UpdatedAt = DateTime.Now;

        var updated = await _bulletinService.UpdateBulletinAsync(bulletin);
        return McpJson.Success(new
        {
            success = updated != null,
            message = updated != null ? "Bulletin updated successfully." : "Failed to update bulletin."
        });
    }

    [McpServerTool]
    [Description("Deletes a bulletin notice on behalf of the authenticated user.")]
    public async Task<string> DeleteBulletinAsync(
        [Description("Bulletin GUID to delete.")] string bulletinId)
    {
        RequireRole("Administrator", "Announcer");
        _logger.LogInformation("MCP Tool delete_bulletin invoked by user {User} for {BulletinId}", CurrentUserName, bulletinId);

        if (!Guid.TryParse(bulletinId, out var id))
        {
            return McpJson.Error("Invalid bulletin GUID format.");
        }

        var result = await _bulletinService.DeleteBulletinAsync(id);
        return McpJson.Success(new
        {
            success = result,
            message = result ? "Bulletin deleted successfully." : "Failed to delete bulletin."
        });
    }

    [McpServerTool]
    [Description("Changes the visibility of a bulletin.")]
    public async Task<string> SetBulletinVisibilityAsync(string bulletinId, bool isVisible)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(bulletinId, out var id)) return McpJson.Error("bulletinId must be a GUID.");
        var bulletin = await _bulletinService.UpdateVisibilityAsync(id, isVisible);
        return McpJson.Success(new { bulletin.Id, bulletin.IsVisible });
    }

    [McpServerTool]
    [Description("Gets a bulletin by GUID.")]
    public async Task<string> GetBulletinAsync(string bulletinId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(bulletinId, out var id)) return McpJson.Error("bulletinId must be a GUID.");
        var bulletin = await _bulletinService.GetBulletinByIdAsync(id);
        return bulletin == null ? McpJson.Error("Bulletin not found.") : McpJson.Success(new { bulletin.Id, bulletin.Content, bulletin.RenderedContent, bulletin.Priority, bulletin.IsVisible });
    }

    [McpServerTool]
    [Description("Gets the most recently created bulletins.")]
    public async Task<string> GetRecentBulletinsAsync(int count = 10)
    {
        RequireAuthenticated();
        count = Math.Clamp(count, 1, 50);
        var items = await _bulletinService.GetRecentAsync(count);
        return McpJson.Success(items.Select(b => new { b.Id, b.Content, b.RenderedContent, b.Priority, b.IsVisible, b.CreatedAt }));
    }
}
