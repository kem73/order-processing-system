using FluentAssertions;
using System.Net.Http.Json;
using OrderProcessing.IntegrationTests.TestSupport;

namespace OrderProcessing.IntegrationTests;

public class HealthCheckIntegrationTests(TestcontainersFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task HealthEndpoint_ReturnsSuccess()
    {
        var response = await Client.GetAsync("/health");
        response.IsSuccessStatusCode.Should().BeTrue();
    }
}

public class AuthFlowIntegrationTests(TestcontainersFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Login_WithSeededCustomer_ReturnsToken()
    {
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "customer@orderprocessing.com",
            password = "Customer@12345"
        });

        response.IsSuccessStatusCode.Should().BeTrue();
        var body = await response.Content.ReadFromJsonAsync<ApiWrapper<LoginResult>>();
        body!.Success.Should().BeTrue();
        body.Data!.AccessToken.Should().NotBeNullOrEmpty();
    }
}
