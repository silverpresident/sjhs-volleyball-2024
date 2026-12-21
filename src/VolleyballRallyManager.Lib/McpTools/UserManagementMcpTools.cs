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

    [McpServerTool, Description("Creates an Identity account for external sign-in. No password is set by this tool.")]
    public async Task<string> CreateUserAsync(string email, List<string>? roles = null)
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)) return McpJson.Error("A valid email is required.");
        email = email.Trim();
        if (await _users.FindByEmailAsync(email) != null) return McpJson.Error("A user with this email already exists.");
        roles ??= new List<string>();
        foreach (var role in roles)
            if (!await _roles.RoleExistsAsync(role)) return McpJson.Error($"Role '{role}' does not exist.");
        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = false };
        var created = await _users.CreateAsync(user);
        if (!created.Succeeded) return McpJson.Error(string.Join("; ", created.Errors.Select(e => e.Description)));
        if (roles.Count > 0)
        {
            var assigned = await _users.AddToRolesAsync(user, roles.Distinct(StringComparer.OrdinalIgnoreCase));
            if (!assigned.Succeeded) return McpJson.Error($"Account created, but role assignment failed: {string.Join("; ", assigned.Errors.Select(e => e.Description))}");
        }
        _logger.LogInformation("MCP administrator {ActorId} created external-sign-in user {UserId}", CurrentUserId, user.Id);
        return McpJson.Success(new { user.Id, user.Email, user.EmailConfirmed, roles });
    }

    [McpServerTool, Description("Updates user email, confirmation, enabled state, and assigned roles.")]
    public async Task<string> UpdateUserAsync(string userId, string email, bool emailConfirmed, bool enabled, List<string> roles)
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)) return McpJson.Error("A valid email is required.");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return McpJson.Error("User not found.");
        foreach (var role in roles)
            if (!await _roles.RoleExistsAsync(role)) return McpJson.Error($"Role '{role}' does not exist.");
        email = email.Trim();
        var duplicate = await _users.FindByEmailAsync(email);
        if (duplicate != null && duplicate.Id != user.Id) return McpJson.Error("Another user already has that email.");
        user.Email = email; user.UserName = email; user.EmailConfirmed = emailConfirmed; user.LockoutEnabled = true; user.LockoutEnd = enabled ? null : DateTimeOffset.MaxValue;
        var updated = await _users.UpdateAsync(user);
        if (!updated.Succeeded) return McpJson.Error(string.Join("; ", updated.Errors.Select(e => e.Description)));
        var currentRoles = await _users.GetRolesAsync(user);
        var remove = currentRoles.Except(roles, StringComparer.OrdinalIgnoreCase).ToArray();
        var add = roles.Except(currentRoles, StringComparer.OrdinalIgnoreCase).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (remove.Length > 0)
        {
            var result = await _users.RemoveFromRolesAsync(user, remove);
            if (!result.Succeeded) return McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        if (add.Length > 0)
        {
            var result = await _users.AddToRolesAsync(user, add);
            if (!result.Succeeded) return McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
        }
        _logger.LogInformation("MCP administrator {ActorId} updated user {TargetId}", CurrentUserId, user.Id);
        return McpJson.Success(new { user.Id, user.Email, user.EmailConfirmed, enabled, roles });
    }

    [McpServerTool, Description("Gets claims attached to a user.")]
    public async Task<string> GetUserClaimsAsync(string userId)
    {
        RequireRole("Administrator");
        var user = await _users.FindByIdAsync(userId);
        return user == null ? McpJson.Error("User not found.") : McpJson.Success((await _users.GetClaimsAsync(user)).Select(c => new { c.Type, c.Value }));
    }

    [McpServerTool, Description("Adds a claim to a user.")]
    public async Task<string> AddUserClaimAsync(string userId, string type, string value)
    {
        RequireRole("Administrator");
        if (string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(value)) return McpJson.Error("Claim type and value are required.");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return McpJson.Error("User not found.");
        var result = await _users.AddClaimAsync(user, new System.Security.Claims.Claim(type, value));
        return result.Succeeded ? McpJson.Success(new { userId, type, value }) : McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    [McpServerTool, Description("Removes a claim from a user.")]
    public async Task<string> RemoveUserClaimAsync(string userId, string type, string value)
    {
        RequireRole("Administrator");
        var user = await _users.FindByIdAsync(userId);
        if (user == null) return McpJson.Error("User not found.");
        var result = await _users.RemoveClaimAsync(user, new System.Security.Claims.Claim(type, value));
        return result.Succeeded ? McpJson.Success(new { userId, type, value, removed = true }) : McpJson.Error(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
