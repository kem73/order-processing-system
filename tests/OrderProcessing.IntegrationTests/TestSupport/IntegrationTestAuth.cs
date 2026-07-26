using System.Net.Http.Headers;
using System.Net.Http.Json;
using OrderProcessing.IntegrationTests.TestSupport;

namespace OrderProcessing.IntegrationTests;

public static class IntegrationTestAuth
{
    public static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<ApiWrapper<LoginResult>>();
        return body!.Data!.AccessToken;
    }

    public static void SetBearer(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
}
