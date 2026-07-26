using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using OrderProcessing.IntegrationTests.TestSupport;

namespace OrderProcessing.IntegrationTests;

public class RegisterSecurityIntegrationTests(TestcontainersFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Register_AlwaysCreatesCustomerRole()
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            email,
            password = "SecurePass123!",
            firstName = "Test",
            lastName = "User"
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var token = await IntegrationTestAuth.LoginAsync(Client, email, "SecurePass123!");
        IntegrationTestAuth.SetBearer(Client, token);

        var meResponse = await Client.GetAsync("/api/v1/auth/me");
        meResponse.IsSuccessStatusCode.Should().BeTrue();

        var me = await meResponse.Content.ReadFromJsonAsync<ApiWrapper<CurrentUserResult>>();
        me!.Data!.Role.Should().Be("Customer");
    }
}

public class OrderLifecycleIntegrationTests(TestcontainersFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task CustomerOrderFlow_CreateConfirmPay_Succeeds()
    {
        var customerToken = await IntegrationTestAuth.LoginAsync(Client, "customer@orderprocessing.com", "Customer@12345");
        IntegrationTestAuth.SetBearer(Client, customerToken);

        var productsResponse = await Client.GetAsync("/api/v1/products?pageSize=1");
        productsResponse.EnsureSuccessStatusCode();
        var products = await productsResponse.Content.ReadFromJsonAsync<ApiWrapper<PaginatedProducts>>();
        var productId = products!.Data!.Items[0].Id;

        var createOrder = await Client.PostAsJsonAsync("/api/v1/orders", new { });
        createOrder.EnsureSuccessStatusCode();
        var orderBody = await createOrder.Content.ReadFromJsonAsync<ApiWrapper<Guid>>();
        var orderId = orderBody!.Data;

        var addItem = await Client.PostAsJsonAsync($"/api/v1/orders/{orderId}/items", new { productId, quantity = 1 });
        addItem.EnsureSuccessStatusCode();

        (await Client.PostAsync($"/api/v1/orders/{orderId}/submit", null)).EnsureSuccessStatusCode();
        (await Client.PostAsync($"/api/v1/orders/{orderId}/confirm", null)).EnsureSuccessStatusCode();

        var orderDetails = await Client.GetFromJsonAsync<ApiWrapper<OrderDetails>>($"/api/v1/orders/{orderId}");
        orderDetails!.Data!.Status.Should().Be("Confirmed");

        var payment = await Client.PostAsJsonAsync("/api/v1/payments/process", new
        {
            orderId,
            amount = orderDetails.Data.TotalAmount,
            currency = orderDetails.Data.Currency,
            idempotencyKey = $"test-{orderId}"
        });
        payment.EnsureSuccessStatusCode();

        var paidOrder = await Client.GetFromJsonAsync<ApiWrapper<OrderDetails>>($"/api/v1/orders/{orderId}");
        paidOrder!.Data!.Status.Should().Be("Paid");
    }

    private sealed record PaginatedProducts(IReadOnlyList<ProductSummary> Items, int TotalCount, int Page, int PageSize);
    private sealed record ProductSummary(Guid Id, string Name);
    private sealed record OrderDetails(string Status, decimal TotalAmount, string Currency);
}
