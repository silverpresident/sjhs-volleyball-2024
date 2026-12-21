using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VolleyballRallyManager.Lib.Configuration;
using VolleyballRallyManager.Lib.Data;
using VolleyballRallyManager.Lib.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Add Volleyball Rally Manager services (includes MCP Server & system tools)
builder.Services.AddVolleyballRallyServices(builder.Configuration);

// Add SignalR with custom configuration
builder.Services.AddVolleyballSignalR();

// Add Logging
builder.Services.AddLogging();

// Add Identity and OAuth JwtBearer authentication
builder.Services.AddVolleyBallRallyAuthentication(builder.Configuration);


// Add CORS for Blazor WebAssembly client
builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorPolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseCors("BlazorPolicy");

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Map MCP Server endpoint - requires authentication via Cookie or OAuth JwtBearer
app.MapMcp("/mcp")
   .RequireAuthorization(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
       .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, IdentityConstants.ApplicationScheme)
       .RequireAuthenticatedUser()
       .Build());

app.MapGet("/.well-known/oauth-protected-resource", (HttpRequest request) => Results.Json(new
{
    resource = $"{request.Scheme}://{request.Host}/mcp",
    authorization_servers = new[] { $"{request.Scheme}://{request.Host}" },
    bearer_methods_supported = new[] { "header" },
    scopes_supported = new[] { "mcp" }
})).AllowAnonymous();

app.MapGet("/.well-known/oauth-protected-resource/mcp", (HttpRequest request) => Results.Json(new
{
    resource = $"{request.Scheme}://{request.Host}/mcp",
    authorization_servers = new[] { $"{request.Scheme}://{request.Host}" },
    bearer_methods_supported = new[] { "header" },
    scopes_supported = new[] { "mcp" }
})).AllowAnonymous();

app.MapGet("/.well-known/oauth-authorization-server", (HttpRequest request) => Results.Json(new
{
    issuer = $"{request.Scheme}://{request.Host}",
    authorization_endpoint = $"{request.Scheme}://{request.Host}/oauth/authorize",
    token_endpoint = $"{request.Scheme}://{request.Host}/oauth/token",
    registration_endpoint = $"{request.Scheme}://{request.Host}/oauth/register",
    response_types_supported = new[] { "code" },
    grant_types_supported = new[] { "authorization_code" },
    code_challenge_methods_supported = new[] { "S256" },
    token_endpoint_auth_methods_supported = new[] { "none" },
    scopes_supported = new[] { "mcp" }
})).AllowAnonymous();

/*
app.MapAreaControllerRoute(
    name: "admin",
    areaName: "Admin",
    pattern: "Admin/{controller=Home}/{action=Index}/{id?}");
*/
app.MapControllerRoute(
    name: "areas",
      pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

// Configure SignalR with custom configuration
app.UseVolleyballSignalR();

// Initialize the database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        await DatabaseInitialization.InitializeDatabaseAsync(services);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while initializing the database.");
        throw;
    }
}

app.Run();
