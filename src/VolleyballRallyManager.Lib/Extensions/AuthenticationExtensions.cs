using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using VolleyballRallyManager.Lib.Configuration;
using VolleyballRallyManager.Lib.Data;

namespace VolleyballRallyManager.Lib.Extensions
{
    public static class AuthenticationExtensions
    {
        public static AuthorizationBuilder AddVolleyballRallyAuthorization(this IServiceCollection services)
        {
            return services.AddAuthorizationBuilder()
                .AddPolicy("AdminArea", policy => policy.RequireAuthenticatedUser())
                .AddPolicy("RequireAdministrator", policy => policy.RequireRole("Administrator"))
                .AddPolicy("RequireJudge", policy => policy.RequireRole("Administrator", "Judge"))
                .AddPolicy("RequireScorekeeper", policy => policy.RequireRole("Administrator", "Judge", "Scorekeeper"))
                .AddPolicy("RequireAnnouncer", policy => policy.RequireRole("Administrator", "Announcer"));
        }

        public static IServiceCollection AddVolleyBallRallyAuthentication(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Configure Entity Framework Identity
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    b => b.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)
                )
            );

            // Add Identity services
            services.AddIdentity<IdentityUser, IdentityRole>(options =>
            {
                // Password settings
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 4;

                // Lockout settings
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = false;

                // User settings
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false; // Disabled for development
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // Register custom claims principal factory to load roles into claims
            services.AddScoped<IUserClaimsPrincipalFactory<IdentityUser>,
                CustomUserClaimsPrincipalFactory>();

            // Configure authentication
            services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.SlidingExpiration = true;
                options.ExpireTimeSpan = TimeSpan.FromHours(12);
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;
                options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
                options.Events.OnRedirectToLogin = context =>
                {
                    if (context.Request.Path.StartsWithSegments("/mcp") || context.Request.Path.StartsWithSegments("/oauth/token") || context.Request.Path.StartsWithSegments("/oauth/register"))
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        var metadata = $"{context.Request.Scheme}://{context.Request.Host}/.well-known/oauth-protected-resource";
                        context.Response.Headers.WWWAuthenticate = $"Bearer resource_metadata=\"{metadata}\", scope=\"mcp\"";
                        return Task.CompletedTask;
                    }
                    context.Response.Redirect(context.RedirectUri);
                    return Task.CompletedTask;
                };
            });

            var jwtSecret = configuration["Jwt:SecretKey"] ?? "SuperSecretKeyForStJagoVolleyballRallyManager2025_MCP_OAuth2TokenKey!";
            var jwtIssuer = configuration["Jwt:Issuer"] ?? "VolleyballRallyManager";
            var jwtAudience = configuration["Jwt:Audience"] ?? "VolleyballRallyManagerClients";

            const string bearerOrCookieScheme = "BearerOrCookie";

            // MVC and API [Authorize] attributes should accept bearer tokens while
            // retaining Identity cookies for the interactive browser application.
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = bearerOrCookieScheme;
                options.DefaultAuthenticateScheme = bearerOrCookieScheme;
                options.DefaultChallengeScheme = bearerOrCookieScheme;
            })
            .AddPolicyScheme(bearerOrCookieScheme, "Bearer token or Identity cookie", options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.Authorization.Any(value =>
                        value?.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) == true)
                        ? JwtBearerDefaults.AuthenticationScheme
                        : IdentityConstants.ApplicationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    RequireExpirationTime = true,
                    ValidIssuer = jwtIssuer,
                    ValidAudience = jwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {

                        var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger("JWT");
                        logger.LogInformation("JWT token validated for user: {0}", context.Principal.Identity.Name);

                        var audiences = (context.SecurityToken as JwtSecurityToken)?.Audiences.ToArray() ?? Array.Empty<string>();
                        var resource = $"{context.Request.Scheme}://{context.Request.Host}/mcp";
                        if (!audiences.Contains(resource, StringComparer.Ordinal) && !audiences.Contains(jwtAudience, StringComparer.Ordinal))
                            context.Fail("The access token audience is invalid.");
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {

                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger("JWT");

                        logger.LogWarning("JWT authentication challenge triggered. Error: {Error}, Description: {Description}",
                            context.Error, context.ErrorDescription);

                        context.HandleResponse();
                        context.Response.StatusCode = 401;
                        var metadata = $"{context.Request.Scheme}://{context.Request.Host}/.well-known/oauth-protected-resource";
                        context.Response.Headers.WWWAuthenticate = $"Bearer resource_metadata=\"{metadata}\", scope=\"mcp\"";
                        return Task.CompletedTask;
                    },
                    OnAuthenticationFailed = (context) =>
                    {
                        var logger = context.HttpContext.RequestServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger("JWT");

                        logger.LogError(context.Exception, "JWT authentication failed");

                        // Optional: return extra info in development
                        /*
                        TODO: get this Environment from services?? 
                        if (builder.Environment.IsDevelopment())
                        {
                            context.Response.StatusCode = 401;
                            context.Response.ContentType = "application/json";
                            return context.Response.WriteAsync(new
                            {
                                error = "Authentication failed",
                                details = context.Exception.Message
                            }.ToString()!);
                        }*/

                        context.Response.StatusCode = 401;
                        return Task.CompletedTask;
                    }
                };
            })
            .AddGoogle(options =>
            {
                var googleAuth = configuration.GetSection("Authentication:Google");
                options.ClientId = googleAuth["ClientId"] ??
                    throw new InvalidOperationException("Google ClientId not configured");
                options.ClientSecret = googleAuth["ClientSecret"] ??
                    throw new InvalidOperationException("Google ClientSecret not configured");

                options.SaveTokens = true;
                options.Events.OnCreatingTicket = async context =>
                {
                    // Extract email from Google profile
                    var email = context.Principal?.FindFirst(c => c.Type == System.Security.Claims.ClaimTypes.Email)?.Value;
                    if (string.IsNullOrEmpty(email))
                    {
                        return;
                    }

                    // Get services from DI container
                    var services = context.HttpContext.RequestServices;
                    var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
                    var loggerFactory = services.GetRequiredService<ILoggerFactory>();
                    var logger = loggerFactory.CreateLogger("GoogleOAuth");

                    try
                    {
                        // Find the user in the database
                        var user = await userManager.FindByEmailAsync(email);
                        if (user == null)
                        {
                            return;
                        }

                        // Get role configuration
                        var adminEmails = configuration.GetSection("VolleyBallRallyManager:DefaultAdminEmails").Get<string[]>();
                        var judgeEmails = configuration.GetSection("VolleyBallRallyManager:DefaultJudgeEmails").Get<string[]>();
                        var scorekeeperEmails = configuration.GetSection("VolleyBallRallyManager:DefaultScorekeeperEmails").Get<string[]>();

                        if (adminEmails?.Contains(email, StringComparer.InvariantCultureIgnoreCase) == true)
                        {
                            if (!await userManager.IsInRoleAsync(user, "Administrator"))
                            {
                                var result = await userManager.AddToRoleAsync(user, "Administrator");
                                if (result.Succeeded)
                                {
                                    logger.LogInformation("Assigned Administrator role to user {Email} during OAuth", email);
                                }
                            }
                        }
                        else if (judgeEmails?.Contains(email, StringComparer.InvariantCultureIgnoreCase) == true)
                        {
                            if (!await userManager.IsInRoleAsync(user, "Judge"))
                            {
                                var result = await userManager.AddToRoleAsync(user, "Judge");
                                if (result.Succeeded)
                                {
                                    logger.LogInformation("Assigned Judge role to user {Email} during OAuth", email);
                                }
                            }
                        }
                        else if (scorekeeperEmails?.Contains(email, StringComparer.InvariantCultureIgnoreCase) == true)
                        {
                            if (!await userManager.IsInRoleAsync(user, "Scorekeeper"))
                            {
                                var result = await userManager.AddToRoleAsync(user, "Scorekeeper");
                                if (result.Succeeded)
                                {
                                    logger.LogInformation("Assigned Scorekeeper role to user {Email} during OAuth", email);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Error assigning roles during Google OAuth for user {Email}", email);
                    }
                };
            });

            // Configure authorization
            services.AddVolleyballRallyAuthorization();

            return services;
        }
    }
}
