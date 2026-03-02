using MediatR;
using OrderPaymentService.Shared.Abstractions;
using OrderPaymentService.Shared.Kernel;

namespace OrderPaymentService.Shared.Infrastructure.Services;

public class InMemoryEventBus(IMediator mediator) : IEventBus
{
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken cancellationToken = default) 
        where TEvent : IDomainEvent
    {
        await mediator.Publish(@event, cancellationToken);
    }
}

