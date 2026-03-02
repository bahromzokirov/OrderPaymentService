using Microsoft.EntityFrameworkCore;
using OrderPaymentService.Orders.Domain.Entities;
using OrderPaymentService.Orders.Domain.Repositories;
using OrderPaymentService.Shared.Infrastructure.Persistence;

namespace OrderPaymentService.Orders.Infrastructure.Persistence;

public class OrderRepository(AppDbContext context) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Set<Order>().FindAsync([id], cancellationToken);
    }
    
    public async Task<Order?> GetByIdForUpdateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Set<Order>()
            .FromSqlRaw("SELECT * FROM orders.orders WHERE id = {0} FOR UPDATE", id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Order?> GetByIdAndUserIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Set<Order>()
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await context.Set<Order>()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await context.Set<Order>().AddAsync(order, cancellationToken);
    }

    public Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        context.Set<Order>().Update(order);
        return Task.CompletedTask;
    }
}

