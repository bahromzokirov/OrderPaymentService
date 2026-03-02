using Microsoft.EntityFrameworkCore;
using OrderPaymentService.Payments.Domain.Entities;
using OrderPaymentService.Payments.Domain.Enums;
using OrderPaymentService.Payments.Domain.Repositories;
using OrderPaymentService.Shared.Infrastructure.Persistence;

namespace OrderPaymentService.Payments.Infrastructure.Persistence;

public class PaymentRepository(AppDbContext context) : IPaymentRepository
{
    public async Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Set<Payment>().FindAsync([id], cancellationToken);
    }

    public async Task<Payment?> GetByIdAndUserIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Set<Payment>()
            .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId, cancellationToken);
    }

    public async Task<Payment?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return await context.Set<Payment>()
            .FirstOrDefaultAsync(p => p.IdempotencyKey == idempotencyKey, cancellationToken);
    }

    public async Task<IReadOnlyList<Payment>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await context.Set<Payment>()
            .Where(p => p.OrderId == orderId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> HasSuccessfulPaymentAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        return await context.Set<Payment>()
            .AnyAsync(p => p.OrderId == orderId && p.Status == PaymentStatus.Successful, cancellationToken);
    }

    public async Task AddAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        await context.Set<Payment>().AddAsync(payment, cancellationToken);
    }

    public Task UpdateAsync(Payment payment, CancellationToken cancellationToken = default)
    {
        context.Set<Payment>().Update(payment);
        return Task.CompletedTask;
    }
}

