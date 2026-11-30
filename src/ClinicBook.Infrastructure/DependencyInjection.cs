using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Infrastructure.Auditing;
using ClinicBook.Infrastructure.Caching;
using ClinicBook.Infrastructure.Concurrency;
using ClinicBook.Infrastructure.Events;
using ClinicBook.Infrastructure.Identity;
using ClinicBook.Infrastructure.Notifications;
using ClinicBook.Infrastructure.Outbox;
using ClinicBook.Infrastructure.Payments;
using ClinicBook.Infrastructure.Persistence;
using ClinicBook.Infrastructure.Persistence.Repositories;
using ClinicBook.Infrastructure.Reports;
using ClinicBook.Infrastructure.Security;
using ClinicBook.Infrastructure.Storage;
using ClinicBook.Infrastructure.Time;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;

namespace ClinicBook.Infrastructure;

/// <summary>
/// Dependency injection registration for the Infrastructure layer.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Adds Infrastructure layer services.</summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <returns>The service collection.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var useInMemoryDatabase = configuration.GetValue<bool>("UseInMemoryDatabase")
                                  || string.Equals(configuration["UseInMemoryDatabase"], "true", StringComparison.OrdinalIgnoreCase)
                                  || string.Equals(configuration.GetConnectionString("Default"), "InMemory", StringComparison.OrdinalIgnoreCase);

        services.AddDbContext<AppDbContext>(options =>
        {
            if (useInMemoryDatabase)
            {
                var dbName = configuration["InMemoryDatabaseName"];
                if (string.IsNullOrWhiteSpace(dbName))
                {
                    dbName = "ClinicBookTests";
                }

                options.UseInMemoryDatabase(dbName);
                return;
            }

            var connectionString = configuration.GetConnectionString("Default");
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                });
            }
        });

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<AuthCookieOptions>(configuration.GetSection(AuthCookieOptions.SectionName));
        services.AddOptions<SlotEngineOptions>()
            .Bind(configuration.GetSection(SlotEngineOptions.SectionName))
            .Validate(o => o.BufferMinutes >= 0 && o.BufferMinutes <= 240, "Booking:BufferMinutes must be between 0 and 240.")
            .Validate(o => o.MinimumNoticeMinutes >= 0 && o.MinimumNoticeMinutes <= 10080, "Booking:MinimumNoticeMinutes must be between 0 and 10080.")
            .Validate(o => o.MaximumAdvanceDays >= 1 && o.MaximumAdvanceDays <= 365, "Booking:MaximumAdvanceDays must be between 1 and 365.")
            .Validate(o => o.HoldMinutes >= 1 && o.HoldMinutes <= 60, "Booking:HoldMinutes must be between 1 and 60.")
            .Validate(o => o.CancellationWindowMinutes >= 0 && o.CancellationWindowMinutes <= 10080, "Booking:CancellationWindowMinutes must be between 0 and 10080.")
            .Validate(o => o.MaxReschedules >= 0 && o.MaxReschedules <= 10, "Booking:MaxReschedules must be between 0 and 10.")
            .Validate(o => o.FullRefundNoticeMinutes > o.NoRefundNoticeMinutes, "Booking:FullRefundNoticeMinutes must exceed Booking:NoRefundNoticeMinutes.")
            .ValidateOnStart();

        services.AddOptions<PaymentOptions>()
            .Bind(configuration.GetSection(PaymentOptions.SectionName))
            .Validate(o => useInMemoryDatabase || !string.IsNullOrWhiteSpace(o.SecretKey), "Stripe:SecretKey is required outside test environments.")
            .Validate(o => useInMemoryDatabase || !string.IsNullOrWhiteSpace(o.WebhookSecret), "Stripe:WebhookSecret is required outside test environments.")
            .ValidateOnStart();

        services.AddOptions<NotificationOptions>()
            .Bind(configuration.GetSection(NotificationOptions.SectionName))
            .Validate(o => o.OutboxBatchSize is >= 1 and <= 1000, "Notifications:OutboxBatchSize must be between 1 and 1000.")
            .ValidateOnStart();

        services.AddOptions<ReminderOptions>()
            .Bind(configuration.GetSection(ReminderOptions.SectionName))
            .Validate(o => o.WindowToleranceMinutes is >= 1 and <= 60, "Reminders:WindowToleranceMinutes must be between 1 and 60.")
            .Validate(o => o.NoShowGraceMinutes is >= 0 and <= 1440, "Reminders:NoShowGraceMinutes must be between 0 and 1440.")
            .ValidateOnStart();

        services.AddOptions<CleanupOptions>()
            .Bind(configuration.GetSection(CleanupOptions.SectionName))
            .Validate(o => o.AuditLogRetentionDays is >= 1 and <= 3650, "Cleanup:AuditLogRetentionDays must be between 1 and 3650.")
            .Validate(o => o.NotificationRetentionDays is >= 1 and <= 3650, "Cleanup:NotificationRetentionDays must be between 1 and 3650.")
            .Validate(o => o.OutboxRetentionDays is >= 1 and <= 3650, "Cleanup:OutboxRetentionDays must be between 1 and 3650.")
            .ValidateOnStart();

        services.AddOptions<FileStorageOptions>()
            .Bind(configuration.GetSection(FileStorageOptions.SectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Provider), "Storage:Provider is required.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.LocalPath), "Storage:LocalPath is required.")
            .Validate(o => o.MaxFileSizeBytes is > 0 and <= 100_000_000, "Storage:MaxFileSizeBytes must be between 1 and 100000000.")
            .Validate(o => o.AllowedExtensions.Length > 0, "Storage:AllowedExtensions must contain at least one extension.")
            .Validate(o => o.SignedUrlMinutes is >= 1 and <= 1440, "Storage:SignedUrlMinutes must be between 1 and 1440.")
            .ValidateOnStart();

        services.AddOptions<EncryptionOptions>()
            .Bind(configuration.GetSection(EncryptionOptions.SectionName))
            .Validate(o => IsValidBase64Key(o.Key), "Encryption:Key must be a valid base64-encoded 32-byte key.")
            .ValidateOnStart();

        services.AddHttpContextAccessor();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IEmailSender, LoggingEmailSender>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthCookieManager, AuthCookieManager>();
        services.AddScoped<IHostEnvironmentAdapter, HostEnvironmentAdapter>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IAdminUserService, AdminUserService>();
        services.AddScoped<IAdminReportService, AdminReportService>();
        services.AddScoped<IUserContactService, UserContactService>();
        services.AddScoped<ISmsSender, LoggingSmsSender>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<INotificationChannel, EmailNotificationChannel>();
        services.AddScoped<INotificationChannel, SmsNotificationChannel>();
        services.AddScoped<INotificationChannel, InAppNotificationChannel>();
        services.AddScoped<IOutboxPublisher, OutboxPublisher>();
        services.AddScoped<IEncryptionService, AesGcmEncryptionService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IAttachmentUrlSigner, HmacAttachmentUrlSigner>();
        services.AddScoped<IVirusScanner, NoOpVirusScanner>();

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false; // email verification required before first booking (enforced later)

                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredUniqueChars = 4;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        // Harden PBKDF2 iteration count for password hashing (Identity default varies by version; enforce strong baseline).
        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 600_000);

        services.Configure<DataProtectionTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromMinutes(15); // password reset tokens single-use and short-lived
        });

        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOptionsAccessor) =>
            {
                var jwtOptions = jwtOptionsAccessor.Value;
                var signingKey = BuildSigningKey(jwtOptions);

                options.RequireHttpsMetadata = true;
                options.SaveToken = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = System.Security.Claims.ClaimTypes.NameIdentifier,
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var cookieOptions = context.HttpContext.RequestServices
                            .GetRequiredService<Microsoft.Extensions.Options.IOptions<AuthCookieOptions>>().Value;
                        if (context.Request.Cookies.TryGetValue(cookieOptions.AccessTokenName, out var token) &&
                            !string.IsNullOrWhiteSpace(token))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        var redisConnection = configuration.GetSection("Redis")["Connection"];
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "clinicbook:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddSingleton<ICacheService, DistributedCacheService>();
        services.AddScoped<IPaymentGateway, StripePaymentGateway>();

        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var options = ConfigurationOptions.Parse(redisConnection);
                options.AbortOnConnectFail = false;
                return ConnectionMultiplexer.Connect(options);
            });
            services.AddSingleton<ISlotLock, RedisSlotLock>();
        }
        else
        {
            services.AddSingleton<ISlotLock, InMemorySlotLock>();
        }

        return services;
    }

    private static bool IsValidBase64Key(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return false;
        }

        try
        {
            return Convert.FromBase64String(key).Length == 32;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static SymmetricSecurityKey BuildSigningKey(JwtOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.KeyPath) && File.Exists(options.KeyPath))
        {
            var keyText = File.ReadAllText(options.KeyPath).Trim();
            // If PEM contains an RSA/EC key, JwtTokenService currently uses HMAC bytes; for validation we support raw secret bytes as symmetric key here.
            // Production should supply proper asymmetric key material and matching token service logic.
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyText));
        }

        if (!string.IsNullOrWhiteSpace(options.SigningKey))
        {
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        }

        // Fallback for design-time/build scenarios without configuration; runtime should configure a key.
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes("INSECURE_FALLBACK_KEY_CHANGE_ME_32_CHARS_MINIMUM"));
    }
}
