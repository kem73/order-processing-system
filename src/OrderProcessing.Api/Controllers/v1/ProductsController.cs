using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrderProcessing.Api.Contracts.Requests.Products;
using OrderProcessing.Api.Extensions;
using OrderProcessing.Api.Mapping;
using OrderProcessing.Application.Features.Products.Commands.AddProductImage;
using OrderProcessing.Application.Features.Products.Commands.ArchiveProduct;
using OrderProcessing.Application.Features.Products.Queries;

namespace OrderProcessing.Api.Controllers.v1;

[ApiController]
[Route("api/v{version:apiVersion}/products")]
[Asp.Versioning.ApiVersion("1.0")]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(ApiCommandMapper.ToCommand(request), cancellationToken);
        return result.ToCreatedResult(this, nameof(GetById), new { id = result.IsSuccess ? result.Value : Guid.Empty });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToCommand(id, request), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/archive")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new ArchiveProductCommand(id), cancellationToken)).ToActionResult(this);

    [HttpPost("{id:guid}/images")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> AddImage(Guid id, [FromBody] AddProductImageRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AddProductImageCommand(id, request.Url, request.DisplayOrder), cancellationToken);
        return result.ToActionResult(this);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
        (await sender.Send(new GetProductQuery(id), cancellationToken)).ToActionResult(this);

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Search([FromQuery] SearchProductsRequest request, CancellationToken cancellationToken) =>
        (await sender.Send(ApiCommandMapper.ToQuery(request), cancellationToken)).ToActionResult(this);
}
