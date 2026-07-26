using Mapster;
using MapsterMapper;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Models;
using OrderProcessing.Application.Features.Orders.Models;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Queries;

public sealed record GetOrderQuery(Guid Id) : IRequest<Result<OrderDto>>;

public sealed class GetOrderQueryHandler(IOrderRepository orderRepository, IMapper mapper)
    : IRequestHandler<GetOrderQuery, Result<OrderDto>>
{
    public async Task<Result<OrderDto>> Handle(GetOrderQuery request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.Id, cancellationToken);
        if (order is null)
            return Result.Failure<OrderDto>(Error.NotFound("Order.NotFound", "Order not found."));

        return Result.Success(mapper.Map<OrderDto>(order));
    }
}

public sealed record SearchOrdersQuery(
    Guid? CustomerId, string? Status, string? SearchTerm, int Page = 1, int PageSize = 20,
    string SortBy = "createdAt", bool SortDescending = true)
    : IRequest<Result<PaginatedList<OrderDto>>>;

public sealed class SearchOrdersQueryHandler(IOrderRepository orderRepository, IMapper mapper)
    : IRequestHandler<SearchOrdersQuery, Result<PaginatedList<OrderDto>>>
{
    public async Task<Result<PaginatedList<OrderDto>>> Handle(SearchOrdersQuery request, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await orderRepository.SearchAsync(
            request.CustomerId, request.Status, request.SearchTerm,
            request.Page, request.PageSize, request.SortBy, request.SortDescending, cancellationToken);

        var dtos = items.Adapt<List<OrderDto>>(mapper.Config);
        return Result.Success(PaginatedList<OrderDto>.Create(dtos, totalCount, request.Page, request.PageSize));
    }
}
