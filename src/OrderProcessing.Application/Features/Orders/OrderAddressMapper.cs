using OrderProcessing.Application.Features.Orders.Models;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders;

internal static class OrderAddressMapper
{
    internal static Result<Address> ToDomain(AddressDto dto) =>
        Address.Create(dto.Street, dto.City, dto.State, dto.PostalCode, dto.Country);
}
