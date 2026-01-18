using IventoryService.Event;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace IventoryService.Service
{
    public interface IInventoryService
    {
        Task ReserveInventoryAsync(Guid productId, int quantity, Guid orderId);
        Task ReleaseInventoryAsync(Guid productId, int quantity, Guid orderId);
    }

    public class InventoryService : IInventoryService
    {
        private readonly InventoryDbContext _context;
        private readonly ILogger<InventoryService> _logger;

        public InventoryService(InventoryDbContext context, ILogger<InventoryService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task ReserveInventoryAsync(Guid productId, int quantity, Guid orderId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                // Step 1: Find and update inventory
                var inventory = await _context.Inventories
                    .FirstOrDefaultAsync(i => i.ProductId == productId);

                if (inventory == null)
                    throw new ProductNotFoundException($"Product {productId} not found");

                if (inventory.AvailableQuantity < quantity)
                    throw new InsufficientInventoryException($"Insufficient inventory for product {productId}");

                inventory.ReserveQuantity(quantity);
                await _context.SaveChangesAsync();

                // Step 2: Create outbox event for inventory reservation
                var outboxEvent = CreateInventoryReservedEvent(productId, quantity, orderId);
                _context.OutboxEvents.Add(outboxEvent);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation("Reserved {Quantity} units of product {ProductId} for order {OrderId}",
                    quantity, productId, orderId);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Failed to reserve inventory for order {OrderId}", orderId);
                throw;
            }
        }

        public async Task ReleaseInventoryAsync(Guid productId, int quantity, Guid orderId)
        {
            // Similar implementation for releasing inventory
            // This would be called when an order is cancelled
            var inventory = await _context.Inventories
                .FirstOrDefaultAsync(i => i.ProductId == productId);

            if (inventory != null)
            {
                inventory.ReleaseQuantity(quantity);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Released {Quantity} units of product {ProductId} for order {OrderId}",
                    quantity, productId, orderId);
            }
        }

        private OutboxEvent CreateInventoryReservedEvent(Guid productId, int quantity, Guid orderId)
        {
            var eventData = new
            {
                OrderId = orderId,
                ProductId = productId,
                ReservedQuantity = quantity,
                ReservedAt = DateTime.UtcNow
            };

            return new OutboxEvent
            {
                Id = Guid.NewGuid(),
                AggregateId = orderId,
                EventType = "InventoryReserved",
                EventData = JsonSerializer.Serialize(eventData),
                CreatedAt = DateTime.UtcNow,
                Version = 1
            };
        }
    }

}
