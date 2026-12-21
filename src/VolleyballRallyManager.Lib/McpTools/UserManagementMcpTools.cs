using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>Administrator-only MCP operations for Identity users and roles.</summary>
public sealed class UserManagementMcpTools : McpToolBase
{
    private readonly UserManager<IdentityUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly ILogger<UserManagementMcpTools> _logger;

    public UserManagementMcpTools(UserManager<IdentityUser> users, RoleManager<IdentityRole> roles, IHttpContextAccessor accessor, ILogger<UserManagementMcpTools> logger) : base(accessor)
    { _users = users; _roles = roles; _logger = logger; }

    [McpServerTool, Description("Lists users, optionally filtered by email or username.")]
    public async Task<string> ListUsersAsync(string? search = null)
    {
        RequireRole("Administrator");
        var query = _users.Users;
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(u => u.Email!.Contains(search) || u.UserName!.Contains(search));
        var result = new List<object>();
        foreach (var user in query.OrderBy(u => u.UserName).Take(200).ToList())
            result.Add(new { user.Id, user.UserName, user.Email, user.EmailConfirmed, user.LockoutEnd, roles = await _users.GetRolesAsync(user) });
        return McpJson.Success(result);
    }

    [McpServerTool, Description("Gets roles assigned to a user.")]
    public async Task<string> GetUserRolesAsync(string userId)
    {
        RequireRole("Administrator");
        var user = await _users.FindByIdAsync(userId);
        return user == null ? McpJson.Error("User not found.") : McpJson.Success(new { user.Id, user.UserName, user.Email, roles = await _users.GetRolesAsync(user) });
    }

    [McpServerTool, Description("Assigns a role to a user. Validates that the role exists.")]
    public async Task<string> AddUserRoleAsync(string userId, string role)
    {
        RequireRole("Administrator");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return McpJson.Error("User not found.");
        if (!await _roles.RoleExistsAsync(role)) return McpJson.Error("Role not found.");
        var result = await _users.AddToRoleAsync(user, role);
        if (!result.Succeeded) return McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
        _logger.LogInformation("MCP user {ActorId} added role {Role} to user {TargetId}", CurrentUserId, role, userId);
        return McpJson.Success(new { userId, role, added = true });
    }

    [McpServerTool, Description("Removes a role from a user.")]
    public async Task<string> RemoveUserRoleAsync(string userId, string role)
    {
        RequireRole("Administrator");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return McpJson.Error("User not found.");
        var result = await _users.RemoveFromRoleAsync(user, role);
        if (!result.Succeeded) return McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
        return McpJson.Success(new { userId, role, removed = true });
    }

    [McpServerTool, Description("Enables or disables a user's sign-in by changing the account lockout state.")]
    public async Task<string> SetUserEnabledAsync(string userId, bool enabled)
    {
        RequireRole("Administrator");
        if (userId == CurrentUserId && !enabled) return McpJson.Error("You cannot disable your own account through this tool.");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return McpJson.Error("User not found.");
        user.LockoutEnabled = true;
        user.LockoutEnd = enabled ? null : DateTimeOffset.MaxValue;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded) return McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
        return McpJson.Success(new { user.Id, enabled });
    }
}
