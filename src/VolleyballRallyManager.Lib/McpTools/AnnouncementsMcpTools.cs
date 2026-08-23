using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Models;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Announcements.
/// </summary>
public class AnnouncementsMcpTools
{
    private readonly IAnnouncementService _announcementService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AnnouncementsMcpTools> _logger;

    public AnnouncementsMcpTools(
        IAnnouncementService announcementService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AnnouncementsMcpTools> logger)
    {
        _announcementService = announcementService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private string GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        return string.IsNullOrEmpty(user) ? "Anonymous" : user;
    }

    [McpServerTool]
    [Description("Retrieves all pending/queued announcements.")]
    public async Task<string> GetAnnouncementsAsync()
    {
        _logger.LogInformation("MCP Tool get_announcements invoked by user {User}", GetCurrentUser());
        var queue = await _announcementService.GetQueuedAnnouncementsAsync();
        var result = queue.Select(a => new
        {
            a.Id,
            a.Title,
            a.Content,
            a.Priority,
            a.SequencingNumber,
            a.RemainingRepeatCount,
            a.AnnouncedCount,
            a.IsHidden,
            a.Tag
        });

        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    [McpServerTool]
    [Description("Creates a new announcement on behalf of the authenticated user.")]
    public async Task<string> CreateAnnouncementAsync(
        [Description("Title of the announcement.")] string title,
        [Description("Markdown content of the announcement.")] string content,
        [Description("Priority level (Routine, Info, Urgent).")] string priority = "Info",
        [Description("Optional tag.")] string? tag = null,
        [Description("Repeat count.")] int repeatCount = 1)
    {
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool create_announcement invoked by user {User}", currentUser);

        if (!Enum.TryParse<AnnouncementPriority>(priority, true, out var prioEnum))
        {
            prioEnum = AnnouncementPriority.Info;
        }

        var announcement = new Announcement
        {
            Id = Guid.NewGuid(),
            Title = title,
            Content = content,
            Priority = prioEnum,
            Tag = tag,
            RemainingRepeatCount = repeatCount,
            CreatedBy = currentUser,
            CreatedAt = DateTime.Now
        };

        var created = await _announcementService.CreateAnnouncementAsync(announcement);
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            success = created != null,
            announcementId = created?.Id,
            message = created != null ? "Announcement created successfully." : "Failed to create announcement."
        });
    }

    [McpServerTool]
    [Description("Triggers a call for an announcement on behalf of the authenticated user.")]
    public async Task<string> CallAnnouncementAsync(
        [Description("Announcement GUID to call.")] string announcementId)
    {
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool call_announcement invoked by user {User} for {AnnouncementId}", currentUser, announcementId);

        if (!Guid.TryParse(announcementId, out var id))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid announcement GUID format." });
        }

        var result = await _announcementService.CallAnnouncementAsync(id);
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            success = result != null,
            message = result != null ? "Announcement called successfully." : "Failed to call announcement."
        });
    }
}
