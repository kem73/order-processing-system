using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Contracts.Requests.Payments;
using OrderProcessing.Api.Extensions;
using OrderProcessing.Api.Mapping;
using OrderProcessing.Application.Features.Payments.Commands.RefundPayment;
using OrderProcessing.Application.Features.Payments.Queries;

namespace OrderProcessing.Api.Controllers.v1;

[ApiController]
[Route("api/v{version:apiVersion}/payments")]
[Asp.Versioning.ApiVersion("1.0")]
[Authorize]
public sealed class PaymentsController(ISender sender) : ControllerBase
{
    [HttpPost("process")]
    [Authorize(Policy = "Customer")]
    public async Task<IActionResult> Process([FromBody] ProcessPaymentRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken)).ToActionResult(this);

    [HttpPost("refund")]
    [Authorize(Policy = "CanProcessRefunds")]
    public async Task<IActionResult> Refund([FromBody] RefundPaymentRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(new RefundPaymentCommand(request.OrderId, request.Reason), cancellationToken)).ToActionResult(this);

    [HttpGet("order/{orderId:guid}")]
    public async Task<IActionResult> GetByOrder(Guid orderId, CancellationToken cancellationToken) =>
        (await sender.Send(new GetPaymentByOrderQuery(orderId), cancellationToken)).ToActionResult(this);

    [HttpGet("order/{orderId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid orderId, CancellationToken cancellationToken) =>
        (await sender.Send(new GetPaymentHistoryQuery(orderId), cancellationToken)).ToActionResult(this);
}
