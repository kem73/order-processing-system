using OrderProcessing.Domain.Entities.Payments;

namespace OrderProcessing.Application.Common.Interfaces.Repositories;

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Payment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task AddAsync(Payment payment, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Payment>> GetHistoryByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
}
