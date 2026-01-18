using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OutboxDesignPattern.EF;
using OutboxDesignPattern.Event;
using OutboxDesignPattern.Publishers;
using System.Text.Json;

namespace OutboxDesignPattern.Services
{
    // Background service that processes outbox events
    public class OutboxEventProcessor : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<OutboxEventProcessor> _logger;
        private Timer _timer;
        private const int ProcessingIntervalMs = 5000; // 5 seconds
        private const int MaxRetryAttempts = 3;

        public OutboxEventProcessor(IServiceProvider serviceProvider, ILogger<OutboxEventProcessor> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
           await this.ProcessOutboxEventsAsync(stoppingToken);
                          
        }

        private async Task ProcessOutboxEventsAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Outbox Event Publisher started");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                   
                    var messagePublisher = scope.ServiceProvider.GetRequiredService<IEventPublisher>();

                    // Get unpublished events
                    var unpublishedEvents = await context.OutboxEvents
                        .Where(e => !e.IsProcessed && e.RetryCount < MaxRetryAttempts)
                        .OrderBy(e => e.CreatedAt)
                        .Take(50) // Process in batches
                        .ToListAsync();

                    if (!unpublishedEvents.Any())
                    {
                        _logger.LogInformation("No events found, waiting before next check...");
                        await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); // wait before next poll
                        continue; // keep the loop alive!
                    }


                    _logger.LogInformation("Processing {Count} outbox events", unpublishedEvents.Count);

                    foreach (var eventItem in unpublishedEvents)
                    {
                        try
                        {
                            // Publish the event
                            await messagePublisher.PublishAsync(JsonSerializer.Deserialize<OrderCreatedEvent>(eventItem.EventData));

                            // Mark as published
                            eventItem.ProcessedAt = DateTime.UtcNow;
                            eventItem.IsProcessed = true;
                            _logger.LogInformation("Successfully published event {EventId} of type {EventType}",
                                eventItem.Id, eventItem.EventType);
                        }
                        catch (Exception ex)
                        {
                            // Increment retry count and log error
                            eventItem.RetryCount++;
                            eventItem.ErrorMessage = ex.Message;

                            _logger.LogError(ex, "Failed to publish event {EventId} (attempt {RetryCount})",
                                eventItem.Id, eventItem.RetryCount);

                            if (eventItem.RetryCount >= MaxRetryAttempts)
                            {
                                _logger.LogWarning("Event {EventId} exceeded maximum retry attempts and will be skipped",
                                    eventItem.Id);
                            }
                        }
                    }

                    // Save all changes
                    await context.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred while processing outbox events");
                }

                // Wait before next iteration
                await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);
            }

            _logger.LogInformation("Outbox Event Publisher stopped");
        }
    }
}
