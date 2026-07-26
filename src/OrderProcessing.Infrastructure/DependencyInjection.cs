using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using OrderProcessing.Application.Constants;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Common.Interfaces;
using OrderProcessing.Infrastructure.Caching;
using OrderProcessing.Infrastructure.Events;
using OrderProcessing.Infrastructure.Identity;
using OrderProcessing.Infrastructure.Messaging;
using OrderProcessing.Infrastructure.Messaging.Consumers;
using OrderProcessing.Infrastructure.Payments;
using OrderProcessing.Persistence;
using StackExchange.Redis;
using System.Text;

namespace OrderProcessing.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistence(configuration);

        services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));

        services.AddPaymentGateway(configuration);
        services.AddScoped<IIdempotencyService, RedisIdempotencyService>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddStackExchangeRedisCache(options => options.Configuration = redisConnection);
        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnection));
        services.AddScoped<ICacheService, RedisCacheService>();
        services.AddScoped<ITokenRevocationService, TokenRevocationService>();

        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret))
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var jti = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
                        if (string.IsNullOrEmpty(jti)) return;

                        var revocationService = context.HttpContext.RequestServices.GetRequiredService<ITokenRevocationService>();
                        if (await revocationService.IsTokenRevokedAsync(jti))
                            context.Fail("Token has been revoked.");
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"))
            .AddPolicy("WarehouseManager", policy => policy.RequireRole("Admin", "WarehouseManager"))
            .AddPolicy("SupportAgent", policy => policy.RequireRole("Admin", "SupportAgent"))
            .AddPolicy("Customer", policy => policy.RequireRole("Customer", "Admin"))
            .AddPolicy("CanManageInventory", policy => policy.RequireClaim("permission", Permissions.InventoryManage))
            .AddPolicy("CanProcessRefunds", policy => policy.RequireClaim("permission", Permissions.PaymentsRefund));

        var rabbitSettings = configuration.GetSection(RabbitMqSettings.SectionName).Get<RabbitMqSettings>() ?? new RabbitMqSettings();
        services.AddSingleton<IConnection>(_ => RabbitMqConnectionFactory.CreateConnection(rabbitSettings));
        services.AddSingleton<IMessagePublisher, RabbitMqMessagePublisher>();
        services.AddHostedService<NotificationConsumer>();
        services.AddHostedService<AnalyticsConsumer>();
        services.AddHostedService<AuditConsumer>();

        var connectionString = configuration.GetConnectionString("DefaultConnection")!;
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));
        services.AddHangfireServer();

        services.AddScoped<OutboxPublisherJob>();
        services.AddScoped<BackgroundJobs>();

        services.AddHealthChecks()
            .AddNpgSql(connectionString, name: "postgresql", tags: ["ready"])
            .AddRedis(redisConnection, name: "redis", tags: ["ready"])
            .AddRabbitMQ(options =>
            {
                options.ConnectionFactory = _ =>
                {
                    var factory = new RabbitMQ.Client.ConnectionFactory
                    {
                        HostName = rabbitSettings.Host,
                        Port = rabbitSettings.Port,
                        UserName = rabbitSettings.Username,
                        Password = rabbitSettings.Password
                    };
                    return factory.CreateConnection();
                };
            }, name: "rabbitmq", tags: ["ready"]);

        return services;
    }

    public static void ConfigureRecurringJobs(IConfiguration configuration)
    {
        RecurringJob.AddOrUpdate<OutboxPublisherJob>(
            "publish-outbox-events",
            job => job.PublishPendingEventsAsync(CancellationToken.None),
            "*/30 * * * * *");

        RecurringJob.AddOrUpdate<BackgroundJobs>(
            "retry-failed-messages",
            job => job.RetryFailedMessagesAsync(CancellationToken.None),
            Cron.Hourly);

        RecurringJob.AddOrUpdate<BackgroundJobs>(
            "daily-sales-report",
            job => job.GenerateDailySalesReportAsync(CancellationToken.None),
            Cron.Daily(6));

        RecurringJob.AddOrUpdate<BackgroundJobs>(
            "clean-expired-tokens",
            job => job.CleanExpiredTokensAsync(CancellationToken.None),
            Cron.Weekly);
    }
}
