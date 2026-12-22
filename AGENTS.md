# ST JAGO Volleyball Rally Manager - AGENTS.md - Instructions for AI Agents & Developers


## Project Overview
This is a .NET 10.0 volleyball tournament management system with three main projects:
- **VolleyballRallyManager.Lib**: Core business logic, models, services, and SignalR hubs
- **VolleyballRallyManager.App**: ASP.NET Core MVC admin application
- **VolleyballRallyManager.Public**: Blazor WebAssembly public display application

## Technology Stack
- .NET 10.0
- ASP.NET Core MVC
- Blazor WebAssembly
- Entity Framework Core
- SQL Server
- SignalR for real-time updates
- Azure (App Services, SQL Database, SignalR Service, Key Vault, Application Insights)
- Terraform for infrastructure

## Code Organization Rules

### Project Structure
- Keep business logic in `VolleyballRallyManager.Lib`
- Admin UI controllers belong in `VolleyballRallyManager.App/Areas/Admin/Controllers`
- Public API controllers belong in `VolleyballRallyManager.App/Controllers` with "ApiController" suffix
- Blazor components go in `VolleyballRallyManager.Public/Components`
- Models should be in appropriate `Models/` directories per project
- Services must have interfaces and implementations (e.g., `IMatchService` and `MatchService`)

### Naming Conventions
- Use PascalCase for classes, methods, properties, and public members
- Use camelCase for private fields and local variables
- Prefix interface names with "I" (e.g., `IMatchService`)
- Use descriptive names for variables and methods
- Controller actions should be named after HTTP verbs or actions (e.g., `Index`, `Create`, `Edit`, `Delete`)

### C# Coding Standards
- Always use `async`/`await` for asynchronous operations
- Use nullable reference types (`#nullable enable`)
- Prefer LINQ for collection operations
- Use dependency injection for all services
- Follow the Repository pattern for data access through DbContext
- Use `var` for local variables when type is obvious
- Always include XML documentation comments for public APIs
- Keep methods focused and under 50 lines when possible
- Do not embed styles in cshtml files, where necessary create a separate css file.
- Do not embed script in cshtml files, where necessary create a separate js file.
- Keep the README.md file updated
- Document the project using *.md files in the docs folder
- **Logging**: Use ASP.NET Core's logging framework for consistent logging throughout the application.

## Logging
- Add ILogger to all services and all controller.
- Log caught exceptions 

### Entity Framework & Database
- Database entities must inherit from `BaseEntity`
- Use Entity Framework Core migrations for schema changes
- Always use parameterized queries to prevent SQL injection
- Database initialization should use the `DatabaseInitialization` class, which automatically runs `MigrateAsync()` on startup to apply EF Core migrations.
- Connection strings must be stored in appsettings.json (never hardcoded)
- Use `ApplicationDbContext` for all database operations
- Apply `.AsNoTracking()` for read-only queries to improve performance
- Use TSQL scripts for migrations and updates

### SignalR Real-Time Updates
- Use `MatchHub` for broadcasting match updates
- Always use `ISignalRNotificationService` for sending notifications
- Notify clients after any match score updates
- Hub methods should be minimal and delegate to services
- Use strongly-typed hub interfaces where possible

### Authentication & Authorization
- Use ASP.NET Core Identity for user management
- Support both Google and Microsoft OAuth providers
- Admin area requires authentication: `[Authorize]` attribute
- Public API endpoints should be anonymous: `[AllowAnonymous]`
- Store OAuth credentials in Azure Key Vault for production
- Never commit credentials to source control

### View Models & DTOs
- Create separate ViewModels for each view (in `Models/` directories)
- Don't expose database entities directly to views
- Use AutoMapper or manual mapping for entity-to-ViewModel conversion
- ViewModels should only contain properties needed for the view
- Include validation attributes on ViewModel properties

### API Design
- API controllers should inherit from `ApiControllerBase`
- Use RESTful conventions for endpoint design
- Return appropriate HTTP status codes (200, 201, 400, 404, 500)
- Use `ActionResult<T>` for typed responses
- Include error handling with try-catch blocks
- Return JSON responses for all API endpoints

### Blazor Components
- Components should inherit from `ComponentBase` when custom logic is needed
- Use `@inject` for dependency injection in Razor components
- Keep component logic minimal; delegate to services
- Use `StateHasChanged()` when updating UI from async operations
- Properly dispose of SignalR connections in component lifecycle
- Use `ApiService` for all HTTP calls from Blazor components

### Configuration Management
- Use appsettings.json for configuration (never hardcode values)
- Provide appsettings.Example.json with dummy values
- Store sensitive data in Azure Key Vault for production
- Use strongly-typed configuration classes (e.g., `DatabaseSettings`)
- Access configuration through dependency injection

### Error Handling
- Use try-catch blocks for all database operations
- Log errors using Application Insights
- Return user-friendly error messages to the UI
- Don't expose internal error details to public endpoints
- Use proper HTTP status codes for API errors

### Testing Guidelines
- Write unit tests for all service layer code
- Use mocking frameworks (e.g., Moq) for dependencies
- Test controllers with integration tests
- Include tests for SignalR hub methods
- Aim for 70%+ code coverage on business logic

## Azure Deployment

### Infrastructure as Code
- All Azure resources must be defined in Terraform
- Use `terraform/` directory for all infrastructure code
- Always run `terraform plan` before `terraform apply`
- Store Terraform state in Azure Storage backend
- Tag all resources with environment and project metadata

### Deployment Process
- Build in Release configuration for deployments
- Use `dotnet publish` for creating deployment packages
- Deploy Admin app and Public app to separate App Services
- Ensure connection strings are configured in Azure App Service settings
- Enable Application Insights for all deployed apps
- Use deployment slots for zero-downtime deployments

### Security Best Practices
- Enable HTTPS for all applications
- Store all secrets in Azure Key Vault
- Use Managed Identity for Azure resource access
- Enable Azure SQL firewall rules
- Keep all packages updated for security patches
- Use Azure AD B2C for production authentication
- Where appropriate POST action **must** be protected using the **Anti-Forgery Token** (`[ValidateAntiForgeryToken]`)

## File Organization

### When Creating New Files
- Controllers go in appropriate Areas/Controllers directories
- Views must match controller structure in Areas/Views
- Service interfaces go in `Services/I*.cs`
- Service implementations go in `Services/*Service.cs`
- Models go in `Models/*.cs`
- Database entities go in `Lib/Models/*.cs`
- Background and Hosted Service implementations go in `Workers/*Worker.cs`
- Hubs go in `Hubs/*Hub.cs`

### When Modifying Files
- Always read the entire file before making changes
- Maintain consistent formatting with existing code
- Update related files (e.g., if you modify a service, update its interface)
- Keep ViewModels synchronized with their corresponding views
- Update migrations when modifying entity models

## Common Patterns

### Service Pattern
```csharp
public interface IMatchService
{
    Task<IEnumerable<Match>> GetAllMatchesAsync();
    Task<Match?> GetMatchByIdAsync(int id);
    Task CreateMatchAsync(Match match);
    Task UpdateMatchAsync(Match match);
}
```

### Controller Pattern
```csharp
[Authorize]
[Area("Admin")]
public class MatchesController : Controller
{
    private readonly IMatchService _matchService;
    
    public MatchesController(IMatchService matchService)
    {
        _matchService = matchService;
    }
    
    public async Task<IActionResult> Index()
    {
        var matches = await _matchService.GetAllMatchesAsync();
        return View(matches);
    }
}
```

### SignalR Notification Pattern
```csharp
// After updating a match
await _signalRService.SendMatchUpdateAsync(matchId, "Score updated");
```

## Testing Commands
- Run all tests: `dotnet test`
- Build solution: `dotnet build`
- Run migrations: `dotnet ef database update --project src/VolleyballRallyManager.Lib --startup-project src/VolleyballRallyManager.App`
- Start Admin app: `cd src/VolleyballRallyManager.App && dotnet run`
- Start Public app: `cd src/VolleyballRallyManager.Public && dotnet run`

## Important Notes
- Database setup script is in `database/setup.sql`
- Cleanup script is in `database/cleanup.sql`
- Never modify migrations after they've been applied
- Always test SignalR updates in both Admin and Public apps
- Keep API contracts consistent between Admin and Public apps
- The Public app refreshes automatically every 2 minutes
- Match updates should trigger immediate SignalR notifications
- The theme colour of the project is green and gold.
- Use DateTime.Now instead of DateTime.UtcNow
- First round match generation uses the Berger/Circle algorithm to prevent back-to-back matches for teams.
- Match numbers can be resequenced chronologically by scheduled time using `ResequenceByTimeAsync` or batch-edited in `/Admin/Matches/BatchEdit`.
- Update the docs and memory as necessary as the end of each task

## Memory File Rules
- Maintain cross-project knowledge in root `MEMORY.md`.
- Maintain project-specific knowledge in the project folder
- Write knowledge to the most specific memory file possible.
- Keep memory entries short, factual, and reusable.
- Remove stale or duplicate memory entries.
- At the start of each task read the appropriate memory files.

## MCP Server & System Tools Directive

This repository uses Model Context Protocol (MCP) tools for AI agents to interact with all system functions.

- **Requirement**: All core system functions (Teams, Matches, Tournament Rounds, Bulletins, Announcements, Chat, User Management) **MUST** have corresponding MCP tools.
- **Location**: MCP tool classes are stored in `src/VolleyballRallyManager.Lib/McpTools/`.
- **Grouping**: Keep related tools grouped into separate classes and files (e.g. `TeamsMcpTools.cs`, `MatchesMcpTools.cs`, `TournamentRoundsMcpTools.cs`, `AnnouncementsMcpTools.cs`, `BulletinsMcpTools.cs`, `ChatMcpTools.cs`).
- **User Context & Security**: All tool calls **MUST** execute actions on behalf of the authenticated user. Ensure `IHttpContextAccessor` / user claims are checked so user permissions and ownership are respected.
- **Updates**: When introducing or modifying business logic or endpoints, corresponding MCP tools **MUST** be updated or added accordingly.
