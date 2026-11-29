using System.Threading.RateLimiting;
using ClinicBook.Api.Authorization;
using ClinicBook.Api.Hubs;
using ClinicBook.Api.Middleware;
using ClinicBook.Api.Realtime;
using ClinicBook.Application;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Infrastructure;
using ClinicBook.Infrastructure.Jobs;
using Hangfire;
using Hangfire.PostgreSql;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithThreadId()
    .Enrich.WithCorrelationId()
    .WriteTo.Console(formatProvider: System.Globalization.CultureInfo.InvariantCulture));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var redisConnection = builder.Configuration.GetSection("Redis")["Connection"];
var signalRBuilder = builder.Services.AddSignalR();
if (!string.IsNullOrWhiteSpace(redisConnection))
{
    signalRBuilder.AddStackExchangeRedis(redisConnection);
}

builder.Services.AddScoped<IRealtimeNotifier, SignalRRealtimeNotifier>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCors", policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }
        else
        {
            policy.SetIsOriginAllowed(_ => false);
        }
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    static string PartitionKey(HttpContext context) =>
        context.User?.Identity?.IsAuthenticated == true
            ? $"user:{context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown"}"
            : $"ip:{context.Connection.RemoteIpAddress}";

    options.AddPolicy("auth-strict", context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("auth-refresh", context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("booking", context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("notifications", context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("medical-records", context =>
        RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter($"global:{PartitionKey(context)}", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 120,
            Window = TimeSpan.FromMinutes(1),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "ClinicBook API",
        Version = "v1",
        Description = "Clinic appointment booking platform API"
    });
});

builder.Services.AddProblemDetails();

var useInMemoryDatabase = builder.Configuration.GetValue<bool>("UseInMemoryDatabase")
                           || string.Equals(builder.Configuration["UseInMemoryDatabase"], "true", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(builder.Configuration.GetConnectionString("Default"), "InMemory", StringComparison.OrdinalIgnoreCase);

var healthChecks = builder.Services.AddHealthChecks();
var dbConnection = builder.Configuration.GetConnectionString("Default");
if (!useInMemoryDatabase && !string.IsNullOrWhiteSpace(dbConnection))
{
    healthChecks.AddNpgSql(dbConnection, name: "postgres", tags: ["ready"]);
}

if (!string.IsNullOrWhiteSpace(redisConnection))
{
    healthChecks.AddRedis(redisConnection, name: "redis", tags: ["ready"]);
}

var hangfireEnabled = !useInMemoryDatabase && !string.IsNullOrWhiteSpace(dbConnection);
if (hangfireEnabled)
{
    builder.Services.AddHangfire(config => config.UsePostgreSqlStorage(
        options => options.UseNpgsqlConnection(dbConnection),
        new PostgreSqlStorageOptions { SchemaName = "hangfire" }));
    builder.Services.AddHangfireServer();
}

var app = builder.Build();

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseCors("DefaultCors");
app.UseRateLimiter();
app.UseMiddleware<CsrfProtectionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

if (hangfireEnabled)
{
    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        Authorization = [new HangfireAdminAuthorizationFilter()]
    });

    RecurringJob.AddOrUpdate<ExpireSlotHoldsJob>(
        "expire-slot-holds", job => job.RunAsync(), Cron.Minutely());
    RecurringJob.AddOrUpdate<ProcessOutboxJob>(
        "process-outbox", job => job.RunAsync(), Cron.Minutely());
    RecurringJob.AddOrUpdate<SendAppointmentRemindersJob>(
        "appointment-reminders", job => job.RunAsync(), Cron.Minutely());
    RecurringJob.AddOrUpdate<MarkNoShowsJob>(
        "mark-no-shows", job => job.RunAsync(), Cron.Hourly());
    RecurringJob.AddOrUpdate<CleanupExpiredDataJob>(
        "cleanup-expired-data", job => job.RunAsync(), Cron.Daily());
}

app.MapControllers();
app.MapHub<NotificationsHub>("/api/v1/hubs/notifications");

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
}).AllowAnonymous();

app.Run();

/// <summary>Program entry point marker for integration tests.</summary>
public partial class Program
{
    /// <summary>Protected constructor to satisfy documentation rules.</summary>
    protected Program()
    {
    }
}
