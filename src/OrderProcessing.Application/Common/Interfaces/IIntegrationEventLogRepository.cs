using OrderProcessing.Application.Common.Models;

namespace OrderProcessing.Application.Common.Interfaces;

public interface IIntegrationEventLogRepository
{
    Task AddAsync(string consumerName, string routingKey, string eventType, string payload, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<IntegrationEventLogEntry>> GetRecentAsync(int count, CancellationToken cancellationToken = default);
}
