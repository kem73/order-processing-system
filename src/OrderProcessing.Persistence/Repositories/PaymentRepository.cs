using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Domain.Entities.Payments;

namespace OrderProcessing.Persistence.Repositories;

public sealed class PaymentRepository(ApplicationDbContext context) : IPaymentRepository
{
    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Payments.Include(p => p.History).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Payment?> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await context.Payments.Include(p => p.History)
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
        await context.Payments.AsNoTracking().Include(p => p.History)
            .FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default) =>
        await context.Payments.AddAsync(payment, cancellationToken);

    public async Task<IReadOnlyList<Payment>> GetHistoryByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        await context.Payments.AsNoTracking().Include(p => p.History)
            .Where(p => p.OrderId == orderId).OrderByDescending(p => p.CreatedAt).ToListAsync(cancellationToken);
}
