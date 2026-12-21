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
public class AnnouncementsMcpTools : McpToolBase
{
    private readonly IAnnouncementService _announcementService;
    private readonly ILogger<AnnouncementsMcpTools> _logger;

    public AnnouncementsMcpTools(
        IAnnouncementService announcementService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AnnouncementsMcpTools> logger) : base(httpContextAccessor)
    {
        _announcementService = announcementService;
        _logger = logger;
    }


    [McpServerTool]
    [Description("Retrieves all pending/queued announcements.")]
    public async Task<string> GetAnnouncementsAsync()
    {
        RequireAuthenticated();
        _logger.LogInformation("MCP Tool get_announcements invoked by user {User}", CurrentUserName);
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

        return McpJson.Success(result);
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
        RequireRole("Administrator", "Announcer");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool create_announcement invoked by user {User}", currentUser);

        if (!Enum.TryParse<AnnouncementPriority>(priority, true, out var prioEnum)) return McpJson.Error("priority must be Routine, Info, or Urgent.");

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
        return McpJson.Success(new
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
        RequireRole("Administrator", "Announcer");
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool call_announcement invoked by user {User} for {AnnouncementId}", currentUser, announcementId);

        if (!Guid.TryParse(announcementId, out var id))
        {
            return McpJson.Error("Invalid announcement GUID format.");
        }

        var result = await _announcementService.CallAnnouncementAsync(id);
        return McpJson.Success(new
        {
            success = result != null,
            message = result != null ? "Announcement called successfully." : "Failed to call announcement."
        });
    }

    [McpServerTool]
    [Description("Hides or restores an announcement in the call queue.")]
    public async Task<string> SetAnnouncementVisibilityAsync(string announcementId, bool isHidden)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(announcementId, out var id)) return McpJson.Error("announcementId must be a GUID.");
        var item = isHidden ? await _announcementService.HideAnnouncementAsync(id) : await _announcementService.UnhideAnnouncementAsync(id);
        return McpJson.Success(new { item.Id, item.IsHidden, item.RemainingRepeatCount });
    }

    [McpServerTool]
    [Description("Moves a queued announcement to the end of the queue.")]
    public async Task<string> DeferAnnouncementAsync(string announcementId)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(announcementId, out var id)) return McpJson.Error("announcementId must be a GUID.");
        var item = await _announcementService.DeferAnnouncementAsync(id);
        return McpJson.Success(new { item.Id, item.SequencingNumber });
    }

    [McpServerTool]
    [Description("Requeues an announcement that was previously called.")]
    public async Task<string> ReannounceAsync(string announcementId)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(announcementId, out var id)) return McpJson.Error("announcementId must be a GUID.");
        var item = await _announcementService.ReannounceAsync(id);
        return McpJson.Success(new { item.Id, item.IsHidden, item.RemainingRepeatCount });
    }

    [McpServerTool]
    [Description("Retrieves call history for an announcement.")]
    public async Task<string> GetAnnouncementHistoryAsync(string announcementId)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(announcementId, out var id)) return McpJson.Error("announcementId must be a GUID.");
        var history = await _announcementService.GetHistoryForAnnouncementAsync(id);
        return McpJson.Success(history.Select(h => new { h.Id, h.AnnouncementId, h.Timestamp, h.CreatedBy }));
    }

    [McpServerTool]
    [Description("Deletes an announcement.")]
    public async Task<string> DeleteAnnouncementAsync(string announcementId)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(announcementId, out var id)) return McpJson.Error("announcementId must be a GUID.");
        return McpJson.Success(new { success = await _announcementService.DeleteAnnouncementAsync(id) });
    }

    [McpServerTool]
    [Description("Updates announcement content and queue settings.")]
    public async Task<string> UpdateAnnouncementAsync(string announcementId, string title, string content, string priority = "Info", string? tag = null, int repeatCount = 1)
    {
        RequireRole("Administrator", "Announcer");
        if (!Guid.TryParse(announcementId, out var id)) return McpJson.Error("announcementId must be a GUID.");
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(content) || repeatCount < 0) return McpJson.Error("title and content are required and repeatCount cannot be negative.");
        if (!Enum.TryParse<AnnouncementPriority>(priority, true, out var parsed)) return McpJson.Error("priority must be Routine, Info, or Urgent.");
        var item = await _announcementService.GetAnnouncementByIdAsync(id);
        if (item == null) return McpJson.Error("Announcement not found.");
        item.Title = title.Trim(); item.Content = content; item.Priority = parsed; item.Tag = tag; item.RemainingRepeatCount = repeatCount; item.UpdatedBy = CurrentUserId; item.UpdatedAt = DateTime.Now;
        var updated = await _announcementService.UpdateAnnouncementAsync(item);
        return McpJson.Success(new { updated.Id, updated.Title, updated.Priority, updated.Tag, updated.RemainingRepeatCount });
    }

    [McpServerTool, Description("Lists announcements, optionally including hidden items. Administrator or announcer access is required.")]
    public async Task<string> GetAllAnnouncementsAsync(bool includeHidden = false)
    {
        RequireRole("Administrator", "Announcer");
        var items = await _announcementService.GetAllAnnouncementsAsync(includeHidden);
        return McpJson.Success(items.Select(a => new { a.Id, a.Title, a.Content, a.Priority, a.Tag, a.IsHidden, a.SequencingNumber, a.RemainingRepeatCount, a.AnnouncedCount }));
    }

    [McpServerTool, Description("Searches announcements by tag.")]
    public async Task<string> GetAnnouncementsByTagAsync(string tag)
    {
        RequireAuthenticated();
        if (string.IsNullOrWhiteSpace(tag)) return McpJson.Error("tag is required.");
        var items = await _announcementService.GetAnnouncementsByTagAsync(tag.Trim());
        return McpJson.Success(items.Select(a => new { a.Id, a.Title, a.Content, a.Priority, a.Tag, a.IsHidden }));
    }

    [McpServerTool, Description("Checks whether an announcement title already exists.")]
    public async Task<string> AnnouncementTitleExistsAsync(string title)
    {
        RequireRole("Administrator", "Announcer");
        if (string.IsNullOrWhiteSpace(title)) return McpJson.Error("title is required.");
        return McpJson.Success(new { title = title.Trim(), exists = await _announcementService.TitleExistsAsync(title.Trim()) });
    }
}
