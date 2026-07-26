using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Contracts.Requests.Inventory;
using OrderProcessing.Api.Extensions;
using OrderProcessing.Api.Mapping;
using OrderProcessing.Application.Features.Inventory.Queries;

namespace OrderProcessing.Api.Controllers.v1;

[ApiController]
[Route("api/v{version:apiVersion}/inventory")]
[Asp.Versioning.ApiVersion("1.0")]
[Authorize]
public sealed class InventoryController(ISender sender) : ControllerBase
{
    [HttpGet("{productId:guid}")]
    public async Task<IActionResult> GetByProduct(Guid productId, CancellationToken cancellationToken) =>
        (await sender.Send(new GetInventoryQuery(productId), cancellationToken)).ToActionResult(this);

    [HttpGet("{inventoryItemId:guid}/history")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> GetHistory(Guid inventoryItemId, CancellationToken cancellationToken) =>
        (await sender.Send(new GetInventoryHistoryQuery(inventoryItemId), cancellationToken)).ToActionResult(this);

    [HttpPost("adjust")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> Adjust([FromBody] AdjustStockRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken)).ToActionResult(this);

    [HttpPost("reserve")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> Reserve([FromBody] ReserveStockRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken)).ToActionResult(this);

    [HttpPost("release")]
    [Authorize(Policy = "CanManageInventory")]
    public async Task<IActionResult> Release([FromBody] ReleaseStockRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken)).ToActionResult(this);
}
