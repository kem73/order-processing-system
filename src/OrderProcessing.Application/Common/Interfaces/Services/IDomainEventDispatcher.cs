using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Common.Interfaces.Services;

public interface IDomainEventDispatcher
{
    Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default);
}
