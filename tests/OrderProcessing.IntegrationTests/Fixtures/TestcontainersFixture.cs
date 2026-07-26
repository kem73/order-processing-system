using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Testcontainers.Redis;

namespace OrderProcessing.IntegrationTests;

public sealed class TestcontainersFixture : IAsyncLifetime
{
    public PostgreSqlContainer Postgres { get; } = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("order_processing_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public RedisContainer Redis { get; } = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    public RabbitMqContainer RabbitMq { get; } = new RabbitMqBuilder()
        .WithImage("rabbitmq:3-management-alpine")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(Postgres.StartAsync(), Redis.StartAsync(), RabbitMq.StartAsync());

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", Postgres.GetConnectionString());
            builder.UseSetting("ConnectionStrings:Redis", Redis.GetConnectionString());
            builder.UseSetting("RabbitMq:Host", RabbitMq.Hostname);
            builder.UseSetting("RabbitMq:Port", RabbitMq.GetMappedPublicPort(5672).ToString());
            builder.UseSetting("Seq:Url", "http://localhost:5341");
            builder.UseSetting("PaymentGateway:SuccessRate", "1.0");
            builder.UseSetting("PaymentGateway:SimulatedDelayMs", "0");
            builder.UseSetting("PaymentGateway:Provider", "Deterministic");
            builder.UseSetting("Cors:AllowAnyOrigin", "true");
        });
    }

    public async Task DisposeAsync()
    {
        Factory?.Dispose();
        await Task.WhenAll(Postgres.DisposeAsync(), Redis.DisposeAsync(), RabbitMq.DisposeAsync());
    }
}

public abstract class IntegrationTestBase(TestcontainersFixture fixture) : IClassFixture<TestcontainersFixture>
{
    protected HttpClient Client => fixture.Factory.CreateClient();
}
