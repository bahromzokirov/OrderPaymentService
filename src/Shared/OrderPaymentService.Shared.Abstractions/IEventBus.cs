using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Shared.Abstractions;

public interface IEventBus
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) 
        where TEvent : IDomainEvent;
}

