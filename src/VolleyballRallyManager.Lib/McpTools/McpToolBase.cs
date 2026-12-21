using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace VolleyballRallyManager.Lib.McpTools;

/// <summary>Shared authenticated user context for MCP tools.</summary>
public abstract class McpToolBase(IHttpContextAccessor httpContextAccessor)
{
    protected ClaimsPrincipal CurrentPrincipal => httpContextAccessor.HttpContext?.User
        ?? throw new UnauthorizedAccessException("An authenticated user context is required.");

    /// <summary>Gets the stable user identifier used for ownership and audit fields.</summary>
    protected string CurrentUserId => CurrentPrincipal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("The authenticated user has no identifier claim.");

    /// <summary>Gets the display name used in audit messages.</summary>
    protected string CurrentUserName => CurrentPrincipal.Identity?.Name ?? CurrentUserId;

    /// <summary>Requires the caller to have the requested role.</summary>
    protected void RequireRole(params string[] roles)
    {
        if (CurrentPrincipal.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("Authentication is required.");
        if (!roles.Any(CurrentPrincipal.IsInRole))
            throw new UnauthorizedAccessException("The authenticated user is not permitted to perform this operation.");
    }

    /// <summary>Requires an authenticated identity.</summary>
    protected void RequireAuthenticated()
    {
        if (CurrentPrincipal.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAccessException("Authentication is required.");
    }
}
