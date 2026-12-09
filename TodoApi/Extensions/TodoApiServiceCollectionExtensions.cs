using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using TodoApi.Data;
using TodoApi.Infrastructure;
using TodoApi.Services.Todos.Archive;
using TodoApi.Services.Todos.Completion;
using TodoApi.Services.Todos.Commands;
using TodoApi.Services.Todos.Queries;
using TodoApi.Services.Attachments;
using TodoApi.Services.Auth;
using TodoApi.Services.RecurringTasks;
using TodoApi.Services.TodoGroups;
using TodoApi.Services.Todos.History;
using TodoApi.Services.Todos.Recurrence;
using TodoApi.Services.Todos.Subtasks;

namespace TodoApi.Extensions;

public static class TodoApiServiceCollectionExtensions
{
    public static IServiceCollection AddTodoApiServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var passwordPepper = configuration["Security:PasswordPepper"];
        if (string.IsNullOrWhiteSpace(passwordPepper) ||
            Encoding.UTF8.GetByteCount(passwordPepper) < 32)
        {
            throw new InvalidOperationException(
                "Security:PasswordPepper must be configured with at least 32 UTF-8 bytes.");
        }

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=todos.db";

        var timeZoneId = configuration["Scheduling:TimeZoneId"]
            ?? throw new InvalidOperationException(
                "Missing Scheduling:TimeZoneId configuration.");
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

        services.AddDbContext<TodoDb>(options => options.UseSqlite(connectionString));
        services.AddSingleton<TimeProvider>(
            new ZonedTimeProvider(TimeProvider.System, timeZone));

        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection("Email"))
            .Validate(options => options.IsValidConfiguration,
                "Email SMTP settings must either be omitted or configured completely and validly.")
            .ValidateOnStart();
        services.AddSingleton<InvitationEmailQueue>();
        services.AddSingleton<PasswordResetEmailQueue>();
        services.AddSingleton<IPasswordResetEmailQueue>(provider =>
            provider.GetRequiredService<PasswordResetEmailQueue>());
        services.AddSingleton<IInvitationEmailQueue>(provider =>
            provider.GetRequiredService<InvitationEmailQueue>());
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddScoped<IInvitationService, InvitationService>();
        services.AddScoped<IPasswordResetService, PasswordResetService>();
        services.AddHostedService<InvitationEmailWorker>();
        services.AddHostedService<PasswordResetEmailWorker>();
        services.AddScoped<ITodoQueryService, TodoQueryService>();
        services.AddScoped<ITodoCommandService, TodoCommandService>();
        services.AddScoped<ITodoArchiveService, TodoArchiveService>();
        services.AddScoped<ITodoCompletionService, TodoCompletionService>();
        services.AddScoped<ITodoSubtaskService, TodoSubtaskService>();
        services.AddScoped<ITodoRecurrenceService, TodoRecurrenceService>();
        services.AddScoped<ITaskOutcomeService, TaskOutcomeService>();
        services.AddScoped<ITaskOutcomeCompactionService, TaskOutcomeCompactionService>();
        services.AddScoped<ITaskStatsService, TaskStatsService>();
        services.AddSingleton<IAttachmentStorage, LocalAttachmentStorage>();
        services.AddScoped<IAttachmentService, AttachmentService>();
        services.AddScoped<ITodoGroupService, TodoGroupService>();
        services.AddScoped<IRecurringTaskService, RecurringTaskService>();
        services.AddHostedService<RecurringTaskWorker>();

        AddAuthentication(services, configuration);
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = AuthCookie.AntiforgeryName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.Path = "/";
        });
        AddRateLimiting(services);
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
                context.ProblemDetails.Extensions.TryAdd(
                    "traceId",
                    context.HttpContext.TraceIdentifier);
            };
        });
        services.AddAuthorization(options =>
            options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin")));
        services.AddOpenApi();

        return services;
    }

    private static void AddAuthentication(
        IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtKey = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Missing Jwt:Key configuration.");
        if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key must be configured with at least 32 UTF-8 bytes.");
        }
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "TodoApi";
        var jwtAudience = configuration["Jwt:Audience"] ?? "TodoApiUsers";

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtIssuer,
                    ValidAudience = jwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ClockSkew = TimeSpan.FromSeconds(15)
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        var userIdValue = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        var tokenVersionValue = principal?.FindFirstValue(JwtTokenService.TokenVersionClaim);
                        if (!int.TryParse(userIdValue, out var userId) ||
                            !int.TryParse(tokenVersionValue, out var tokenVersion))
                        {
                            context.Fail("Invalid session token.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<TodoDb>();
                        var currentUser = await db.Users
                            .Where(user => user.Id == userId)
                            .Select(user => new { user.TokenVersion, user.Role })
                            .SingleOrDefaultAsync(context.HttpContext.RequestAborted);

                        var tokenRole = principal?.FindFirstValue(ClaimTypes.Role);
                        if (currentUser is null || currentUser.TokenVersion != tokenVersion ||
                            !string.Equals(tokenRole, currentUser.Role.ToString(), StringComparison.Ordinal))
                            context.Fail("Session has been revoked.");
                    },
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Cookies.TryGetValue(AuthCookie.Name, out var token))
                            context.Token = token;

                        return Task.CompletedTask;
                    }
                };
            });
    }

    private static void AddRateLimiting(IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, _) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                var problemDetailsService = context.HttpContext.RequestServices
                    .GetRequiredService<IProblemDetailsService>();
                await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "Too Many Requests",
                        Detail = "Rate limit exceeded. Please try again later."
                    }
                });
            };

            options.AddPolicy("auth", httpContext =>
            {
                var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: clientKey,
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });
        });
    }
}
