using FluentAssertions;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using OrderProcessing.IntegrationTests.TestSupport;

namespace OrderProcessing.IntegrationTests;

public class AuthMeIntegrationTests(TestcontainersFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task GetCurrentUser_AfterLogin_ReturnsProfile()
    {
        var loginResponse = await Client.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = "customer@orderprocessing.com",
            password = "Customer@12345"
        });

        loginResponse.IsSuccessStatusCode.Should().BeTrue();
        var loginBody = await loginResponse.Content.ReadFromJsonAsync<ApiWrapper<LoginResult>>();
        loginBody!.Data!.AccessToken.Should().NotBeNullOrEmpty();

        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.Data.AccessToken);

        var meResponse = await Client.SendAsync(request);
        meResponse.IsSuccessStatusCode.Should().BeTrue();

        var meBody = await meResponse.Content.ReadFromJsonAsync<ApiWrapper<CurrentUserResult>>();
        meBody!.Success.Should().BeTrue();
        meBody.Data!.Email.Should().Be("customer@orderprocessing.com");
        meBody.Data.Role.Should().Be("Customer");
    }
}
