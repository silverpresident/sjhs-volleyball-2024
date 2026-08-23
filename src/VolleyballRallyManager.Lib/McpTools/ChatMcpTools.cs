using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Chat Rooms and Messages.
/// </summary>
public class ChatMcpTools
{
    private readonly IChatService _chatService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<ChatMcpTools> _logger;

    public ChatMcpTools(
        IChatService chatService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<ChatMcpTools> logger)
    {
        _chatService = chatService;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private string GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User?.Identity?.Name;
        return string.IsNullOrEmpty(user) ? "Anonymous" : user;
    }

    [McpServerTool]
    [Description("Retrieves available public chat rooms.")]
    public async Task<string> GetChatRoomsAsync()
    {
        _logger.LogInformation("MCP Tool get_chat_rooms invoked by user {User}", GetCurrentUser());
        var rooms = await _chatService.GetPublicRoomsAsync();
        var result = rooms.Select(r => new
        {
            r.Id,
            r.Name,
            r.Description,
            r.RoomType,
            r.RequiredRole,
            r.IsSystemRoom,
            r.CreatedAt
        });

        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    [McpServerTool]
    [Description("Retrieves recent chat messages from a chat room.")]
    public async Task<string> GetRecentChatMessagesAsync(
        [Description("Chat Room GUID.")] string roomId,
        [Description("Number of messages to retrieve (max 50).")] int count = 50)
    {
        _logger.LogInformation("MCP Tool get_recent_chat_messages invoked for room {RoomId} by user {User}", roomId, GetCurrentUser());

        if (!Guid.TryParse(roomId, out var rGuid))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid chat room GUID format." });
        }

        var messages = await _chatService.GetRecentMessagesAsync(rGuid, count);
        var result = messages.Select(m => new
        {
            m.Id,
            m.ChatRoomId,
            m.SenderId,
            m.SenderName,
            m.Content,
            m.Timestamp,
            m.IsRead
        });

        return System.Text.Json.JsonSerializer.Serialize(result);
    }

    [McpServerTool]
    [Description("Sends a chat message to a chat room on behalf of the authenticated user.")]
    public async Task<string> SendChatMessageAsync(
        [Description("Chat Room GUID.")] string roomId,
        [Description("Message text content.")] string content)
    {
        var currentUser = GetCurrentUser();
        _logger.LogInformation("MCP Tool send_chat_message invoked by user {User} in room {RoomId}", currentUser, roomId);

        if (!Guid.TryParse(roomId, out var rGuid))
        {
            return System.Text.Json.JsonSerializer.Serialize(new { error = "Invalid chat room GUID format." });
        }

        var message = await _chatService.SendMessageAsync(rGuid, currentUser, currentUser, content);
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            success = message != null,
            messageId = message?.Id,
            message = message != null ? "Message sent successfully." : "Failed to send message."
        });
    }
}
