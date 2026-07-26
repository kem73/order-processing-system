using OrderProcessing.Application.Common.Models;

namespace OrderProcessing.Application.Common.Interfaces.Repositories;

public interface IOutboxRepository
{
    Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<OutboxMessage>> GetRetryableMessagesAsync(int batchSize, CancellationToken cancellationToken = default);
    Task MarkAsPublishedAsync(Guid id, CancellationToken cancellationToken = default);
    Task MarkAsFailedAsync(Guid id, string error, CancellationToken cancellationToken = default);
    Task ResetForRetryAsync(Guid id, CancellationToken cancellationToken = default);
}
