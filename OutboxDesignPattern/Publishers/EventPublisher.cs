using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OutboxDesignPattern.EF;
using OutboxDesignPattern.Entities;
using OutboxDesignPattern.Event;

namespace OutboxDesignPattern.Publishers
{
    // Event Publisher Interface and Implementation
    public interface IEventPublisher
    {
        Task PublishAsync(IDomainEvent domainEvent);
    }

    public class EventPublisher : IEventPublisher
    {
        private readonly ILogger<EventPublisher> _logger;
        // In real implementation, you'd inject message bus, service bus, etc.

        public EventPublisher(ILogger<EventPublisher> logger)
        {
            _logger = logger;
        }

        public async Task PublishAsync(IDomainEvent domainEvent)
        {
            // Simulate publishing to external message bus
            // In real implementation: await _serviceBus.PublishAsync(domainEvent);

            await Task.Delay(1000); // Simulate network call

            _logger.LogInformation($"Published event {domainEvent.GetType().Name} with ID {domainEvent.Id}");

            // Example: Send to Azure Service Bus, RabbitMQ, etc.
            // await _serviceBusClient.SendAsync(new ServiceBusMessage(JsonSerializer.Serialize(domainEvent)));
        }
    }


}
