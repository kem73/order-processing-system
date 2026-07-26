using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Contracts.Requests.Orders;
using OrderProcessing.Api.Extensions;
using OrderProcessing.Api.Mapping;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Orders.Commands.AddOrderItem;
using OrderProcessing.Application.Features.Orders.Commands.CancelOrder;
using OrderProcessing.Application.Features.Orders.Commands.ConfirmOrder;
using OrderProcessing.Application.Features.Orders.Commands.CreateOrder;
using OrderProcessing.Application.Features.Orders.Commands.DeliverOrder;
using OrderProcessing.Application.Features.Orders.Commands.PackOrder;
using OrderProcessing.Application.Features.Orders.Commands.RemoveOrderItem;
using OrderProcessing.Application.Features.Orders.Commands.ShipOrder;
using OrderProcessing.Application.Features.Orders.Commands.SubmitOrder;
using OrderProcessing.Application.Features.Orders.Commands.UpdateOrderQuantity;
using OrderProcessing.Application.Features.Orders.Queries;

namespace OrderProcessing.Api.Controllers.v1;

[ApiController]
[Route("api/v{version:apiVersion}/orders")]
[Asp.Versioning.ApiVersion("1.0")]
[Authorize]
public sealed class OrdersController(ISender sender, ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest? request, CancellationToken cancellationToken)
    {
        var customerId = currentUser.UserId ?? throw new UnauthorizedAccessException();
        var result = await sender.Send(
            new CreateOrderCommand(customerId, ApiCommandMapper.ToAddressDto(request?.ShippingAddress)),
            cancellationToken);
        return result.ToCreatedResult(this, nameof(GetById), new { id = result.IsSuccess ? result.Value : Guid.Empty });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new GetOrderQuery(id), cancellationToken)).ToActionResult(this);

    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] SearchOrdersRequest request, CancellationToken cancellationToken)
    {
        var query = ApiCommandMapper.ToQuery(request);
        if (!currentUser.IsInRole("Admin") && !currentUser.IsInRole("SupportAgent"))
            query = query with { CustomerId = currentUser.UserId };

        return (await sender.Send(query, cancellationToken)).ToActionResult(this);
    }

    [HttpPost("{id:guid}/items")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> AddItem(Guid id, [FromBody] AddItemRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new AddOrderItemCommand(id, request.ProductId, request.Quantity), cancellationToken)).ToActionResult(this);

    [HttpDelete("{id:guid}/items/{productId:guid}")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> RemoveItem(Guid id, Guid productId, CancellationToken cancellationToken) =>
        (await sender.Send(new RemoveOrderItemCommand(id, productId), cancellationToken)).ToActionResult(this);

    [HttpPut("{id:guid}/items/{productId:guid}/quantity")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> UpdateQuantity(Guid id, Guid productId, [FromBody] UpdateQuantityRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new UpdateOrderQuantityCommand(id, productId, request.Quantity), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/submit")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> Submit(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new SubmitOrderCommand(id), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/confirm")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> Confirm(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new ConfirmOrderCommand(id), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelOrderRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new CancelOrderCommand(id, request.Reason), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/pack")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> Pack(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new PackOrderCommand(id), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/ship")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> Ship(Guid id, [FromBody] ShipOrderRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new ShipOrderCommand(id, request.TrackingNumber), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/deliver")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> Deliver(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new DeliverOrderCommand(id), cancellationToken)).ToActionResult(this);
}
