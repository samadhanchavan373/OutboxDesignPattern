using OutboxDesignPattern.EF;
using OutboxDesignPattern.Entities;
using OutboxDesignPattern.Event;
using OutboxDesignPattern.Models;
using OutboxDesignPattern.Request;
using System.Text.Json;

namespace OutboxDesignPattern.Services
{
    public interface IOrderService
    {
        Task<Guid> CreateOrderAsync(string customerEmail, decimal totalAmount);
    }

    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<OrderService> _logger;

        public OrderService(ApplicationDbContext context, ILogger<OrderService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<Guid> CreateOrderAsync(string customerEmail, decimal totalAmount)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // 1. Create the order (business operation)
                var order = new Order
                {
                    Id = Guid.NewGuid(),
                    CustomerEmail = customerEmail,
                    TotalAmount = totalAmount,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Orders.Add(order);

                // 2. Create domain event
                var orderCreatedEvent = new OrderCreatedEvent
                {
                    OrderId = order.Id,
                    CustomerEmail = customerEmail,
                    TotalAmount = totalAmount
                };

                // 3. Store event in outbox (same transaction)
                var outboxEvent = new OutboxEvent
                {
                    EventType = nameof(OrderCreatedEvent),
                    EventData = JsonSerializer.Serialize(orderCreatedEvent)
                };

                _context.OutboxEvents.Add(outboxEvent);

                // 4. Save both order and outbox event atomically
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation($"Order {order.Id} created and event stored in outbox");
                return order.Id;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to create order");
                throw;
            }
        }

        public class OrderCreationException : Exception
        {
            public OrderCreationException(string message) : base(message) { }
            public OrderCreationException(string message, Exception innerException) : base(message, innerException) { }
        }

    }
}
