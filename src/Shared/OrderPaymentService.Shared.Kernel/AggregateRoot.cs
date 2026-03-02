namespace OrderPaymentService.Shared.Kernel;

public abstract class AggregateRoot<TId> : Entity<TId> where TId : notnull
{
}

