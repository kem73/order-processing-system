using OrderProcessing.Api.Contracts.Requests.Payments;
using OrderProcessing.Api.Contracts.Requests.Auth;
using OrderProcessing.Api.Contracts.Requests.Inventory;
using OrderProcessing.Api.Contracts.Requests.Orders;
using OrderProcessing.Api.Contracts.Requests.Products;
using OrderProcessing.Application.Features.Auth.Commands.CreateUser;
using OrderProcessing.Application.Features.Auth.Commands.Login;
using OrderProcessing.Application.Features.Auth.Commands.Register;
using OrderProcessing.Application.Features.Inventory.Commands.AdjustStock;
using OrderProcessing.Application.Features.Inventory.Commands.ReleaseStock;
using OrderProcessing.Application.Features.Inventory.Commands.ReserveStock;
using OrderProcessing.Application.Features.Orders.Models;
using OrderProcessing.Application.Features.Orders.Queries;
using OrderProcessing.Application.Features.Payments.Commands.ProcessPayment;
using OrderProcessing.Application.Features.Products.Commands.CreateProduct;
using OrderProcessing.Application.Features.Products.Commands.UpdateProduct;
using OrderProcessing.Application.Features.Products.Queries;

namespace OrderProcessing.Api.Mapping;

public static class ApiCommandMapper
{
    public static RegisterCommand ToCommand(RegisterRequest request) =>
        new(request.Email, request.Password, request.FirstName, request.LastName);

    public static CreateUserCommand ToCommand(CreateUserRequest request) =>
        new(request.Email, request.Password, request.FirstName, request.LastName, request.Role);

    public static LoginCommand ToCommand(LoginRequest request, string? ipAddress) =>
        new(request.Email, request.Password, ipAddress);

    public static CreateProductCommand ToCommand(CreateProductRequest request) =>
        new(request.Name, request.Description, request.Sku, request.Price, request.Currency);

    public static UpdateProductCommand ToCommand(Guid id, UpdateProductRequest request) =>
        new(id, request.Name, request.Description, request.Price, request.Currency);

    public static AdjustStockCommand ToCommand(AdjustStockRequest request) =>
        new(request.ProductId, request.NewQuantity, request.Reason);

    public static ReserveStockCommand ToCommand(ReserveStockRequest request) =>
        new(request.ProductId, request.Quantity, request.OrderId);

    public static ReleaseStockCommand ToCommand(ReleaseStockRequest request) =>
        new(request.ProductId, request.Quantity, request.OrderId);

    public static ProcessPaymentCommand ToCommand(ProcessPaymentRequest request) =>
        new(request.OrderId, request.Amount, request.Currency, request.IdempotencyKey);

    public static SearchOrdersQuery ToQuery(SearchOrdersRequest request) =>
        new(request.CustomerId, request.Status, request.SearchTerm, request.Page, request.PageSize, request.SortBy, request.SortDescending);

    public static SearchProductsQuery ToQuery(SearchProductsRequest request) =>
        new(request.SearchTerm, request.Status, request.Page, request.PageSize, request.SortBy, request.SortDescending);

    public static AddressDto? ToAddressDto(AddressRequest? request) =>
        request is null ? null : new AddressDto(
            request.Street, request.City, request.State, request.PostalCode, request.Country);
}
