using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using VolleyballRallyManager.Lib.Services;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>
/// MCP Tools for Managing Chat Rooms and Messages.
/// </summary>
public class ChatMcpTools : McpToolBase
{
    private readonly IChatService _chatService;
    private readonly ILogger<ChatMcpTools> _logger;

    public ChatMcpTools(
        IChatService chatService,
        IHttpContextAccessor httpContextAccessor,
        ILogger<ChatMcpTools> logger) : base(httpContextAccessor)
    {
        _chatService = chatService;
        _logger = logger;
    }


    [McpServerTool]
    [Description("Retrieves available public chat rooms.")]
    public async Task<string> GetChatRoomsAsync()
    {
        RequireAuthenticated();
        _logger.LogInformation("MCP Tool get_chat_rooms invoked by user {User}", CurrentUserName);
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

        return McpJson.Success(result);
    }

    [McpServerTool]
    [Description("Retrieves recent chat messages from a chat room.")]
    public async Task<string> GetRecentChatMessagesAsync(
        [Description("Chat Room GUID.")] string roomId,
        [Description("Number of messages to retrieve (max 50).")] int count = 50)
    {
        _logger.LogInformation("MCP Tool get_recent_chat_messages invoked for room {RoomId} by user {User}", roomId, CurrentUserName);

        if (!Guid.TryParse(roomId, out var rGuid))
        {
            return McpJson.Error("Invalid chat room GUID format.");
        }

        if (!await _chatService.CanUserAccessRoomAsync(rGuid, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value)))
            return McpJson.Error("You do not have access to this chat room.");
        count = Math.Clamp(count, 1, 50);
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

        return McpJson.Success(result);
    }

    [McpServerTool]
    [Description("Sends a chat message to a chat room on behalf of the authenticated user.")]
    public async Task<string> SendChatMessageAsync(
        [Description("Chat Room GUID.")] string roomId,
        [Description("Message text content.")] string content)
    {
        var currentUser = CurrentUserId;
        _logger.LogInformation("MCP Tool send_chat_message invoked by user {User} in room {RoomId}", currentUser, roomId);

        if (!Guid.TryParse(roomId, out var rGuid))
        {
            return McpJson.Error("Invalid chat room GUID format.");
        }

        if (!await _chatService.CanUserAccessRoomAsync(rGuid, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value)))
            return McpJson.Error("You do not have access to this chat room.");
        var message = await _chatService.SendMessageAsync(rGuid, CurrentUserId, CurrentUserName, content);
        return McpJson.Success(new
        {
            success = message != null,
            messageId = message?.Id,
            message = message != null ? "Message sent successfully." : "Failed to send message."
        });
    }

    [McpServerTool]
    [Description("Gets the current user's chat rooms.")]
    public async Task<string> GetMyChatRoomsAsync()
    {
        RequireAuthenticated();
        var rooms = await _chatService.GetUserRoomsAsync(CurrentUserId);
        return McpJson.Success(rooms.Select(r => new { r.Id, r.Name, r.Description, r.RoomType, r.RequiredRole, r.IsSystemRoom }));
    }

    [McpServerTool]
    [Description("Marks the current user's messages in a room as read.")]
    public async Task<string> MarkChatRoomReadAsync(string roomId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        if (!await _chatService.CanUserAccessRoomAsync(id, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value)))
            return McpJson.Error("You do not have access to this chat room.");
        await _chatService.UpdateLastReadAtAsync(id, CurrentUserId);
        return McpJson.Success(new { roomId = id, read = true });
    }

    [McpServerTool]
    [Description("Gets the current user's unread message count for a room.")]
    public async Task<string> GetUnreadChatCountAsync(string roomId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        if (!await _chatService.CanUserAccessRoomAsync(id, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value)))
            return McpJson.Error("You do not have access to this chat room.");
        return McpJson.Success(new { roomId = id, count = await _chatService.GetUnreadCountAsync(id, CurrentUserId) });
    }

    [McpServerTool]
    [Description("Retrieves older messages from an accessible chat room.")]
    public async Task<string> GetOlderChatMessagesAsync(string roomId, DateTime beforeTimestamp, int count = 50)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        if (!await _chatService.CanUserAccessRoomAsync(id, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value))) return McpJson.Error("You do not have access to this chat room.");
        count = Math.Clamp(count, 1, 50);
        var messages = await _chatService.GetMessagesPaginatedAsync(id, beforeTimestamp, count);
        return McpJson.Success(messages.Select(m => new { m.Id, m.ChatRoomId, m.SenderId, m.SenderName, m.Content, m.Timestamp }));
    }

    [McpServerTool]
    [Description("Creates a chat room owned by the authenticated user.")]
    public async Task<string> CreateChatRoomAsync(string name, string? description = null, string roomType = "Public", string? requiredRole = null)
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(name)) return McpJson.Error("name is required.");
        if (!Enum.TryParse<VolleyballRallyManager.Lib.Models.ChatRoomType>(roomType, true, out var type)) return McpJson.Error("roomType is invalid.");
        var room = await _chatService.CreateRoomAsync(name.Trim(), description, type, requiredRole, CurrentUserId);
        return McpJson.Success(new { room.Id, room.Name, room.RoomType });
    }

    [McpServerTool]
    [Description("Adds a user to a chat room. Administrator access is required.")]
    public async Task<string> AddChatRoomMemberAsync(string roomId, string userId, bool isRoomAdmin = false)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        var added = await _chatService.AddUserToRoomAsync(id, userId, isRoomAdmin);
        return McpJson.Success(new { roomId = id, userId, added });
    }

    [McpServerTool]
    [Description("Removes a user from a chat room. Administrator access is required.")]
    public async Task<string> RemoveChatRoomMemberAsync(string roomId, string userId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        var removed = await _chatService.RemoveUserFromRoomAsync(id, userId);
        return McpJson.Success(new { roomId = id, userId, removed });
    }

    [McpServerTool, Description("Gets details for a room the current user can access.")]
    public async Task<string> GetChatRoomAsync(string roomId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        if (!await _chatService.CanUserAccessRoomAsync(id, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value))) return McpJson.Error("You do not have access to this chat room.");
        var room = await _chatService.GetRoomByIdAsync(id);
        return room == null ? McpJson.Error("Chat room not found.") : McpJson.Success(new { room.Id, room.Name, room.Description, room.RoomType, room.RequiredRole, room.IsSystemRoom });
    }

    [McpServerTool, Description("Gets a chat message if the caller can access its room.")]
    public async Task<string> GetChatMessageAsync(string messageId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(messageId, out var id)) return McpJson.Error("messageId must be a GUID.");
        var message = await _chatService.GetMessageByIdAsync(id);
        if (message == null) return McpJson.Error("Message not found.");
        if (!await _chatService.CanUserAccessRoomAsync(message.ChatRoomId, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value))) return McpJson.Error("You do not have access to this message.");
        return McpJson.Success(new { message.Id, message.ChatRoomId, message.SenderId, message.SenderName, message.Content, message.Timestamp });
    }

    [McpServerTool, Description("Creates or retrieves a direct message room with another user.")]
    public async Task<string> GetOrCreateDirectChatRoomAsync(string otherUserId)
    {
        RequireAuthenticated();
        if (string.IsNullOrWhiteSpace(otherUserId) || otherUserId == CurrentUserId) return McpJson.Error("otherUserId must identify another user.");
        var room = await _chatService.GetOrCreateDirectRoomAsync(CurrentUserId, otherUserId);
        return room == null ? McpJson.Error("Could not create or retrieve the direct room.") : McpJson.Success(new { room.Id, room.Name, room.RoomType });
    }

    [McpServerTool, Description("Mutes or unmutes a room for the current user.")]
    public async Task<string> ToggleChatRoomMuteAsync(string roomId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        if (!await _chatService.CanUserAccessRoomAsync(id, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value))) return McpJson.Error("You do not have access to this chat room.");
        var changed = await _chatService.ToggleMuteRoomAsync(id, CurrentUserId);
        var membership = await _chatService.GetMembershipAsync(id, CurrentUserId);
        return McpJson.Success(new { roomId = id, changed, isMuted = membership?.IsMuted });
    }

    [McpServerTool, Description("Deletes a non-system room. Administrator access is required.")]
    public async Task<string> DeleteChatRoomAsync(string roomId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        return McpJson.Success(new { roomId = id, deleted = await _chatService.DeleteRoom(id) });
    }

    [McpServerTool, Description("Lists member IDs in a room. Administrator access is required.")]
    public async Task<string> GetChatRoomMembersAsync(string roomId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        return McpJson.Success(await _chatService.GetRoomMemberIdsAsync(id));
    }

    [McpServerTool, Description("Gets the current user's membership settings for an accessible room.")]
    public async Task<string> GetMyChatMembershipAsync(string roomId)
    {
        RequireAuthenticated();
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        if (!await _chatService.CanUserAccessRoomAsync(id, CurrentUserId, CurrentPrincipal.Claims.Where(c => c.Type == System.Security.Claims.ClaimTypes.Role).Select(c => c.Value))) return McpJson.Error("You do not have access to this chat room.");
        var membership = await _chatService.GetMembershipAsync(id, CurrentUserId);
        return membership == null ? McpJson.Error("Membership not found.") : McpJson.Success(new { membership.ChatRoomId, membership.UserId, membership.IsRoomAdmin, membership.IsMuted, membership.JoinedAt, membership.LastReadAt });
    }

    [McpServerTool, Description("Checks whether a specified user is a member of a room. Administrator access is required.")]
    public async Task<string> IsChatRoomMemberAsync(string roomId, string userId)
    {
        RequireRole("Administrator");
        if (!Guid.TryParse(roomId, out var id)) return McpJson.Error("roomId must be a GUID.");
        return McpJson.Success(new { roomId = id, userId, isMember = await _chatService.IsUserInRoomAsync(id, userId) });
    }
}
