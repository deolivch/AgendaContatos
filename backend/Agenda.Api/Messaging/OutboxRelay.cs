using Microsoft.Extensions.Hosting;
using System.Diagnostics;
using Prometheus;

namespace Agenda.Api.Messaging;

public sealed class OutboxRelay(OutboxStore store, IEventPublisher publisher, ILogger<OutboxRelay> logger) : BackgroundService
{
    public const string ActivitySourceName = "Agenda.Api.Outbox";
    private static readonly ActivitySource ActivitySource = new(ActivitySourceName);
    private static readonly Counter PublishAttempts = Metrics.CreateCounter("agenda_outbox_publish_attempts_total", "Outbox publish attempts.", new CounterConfiguration { LabelNames = new[] { "result" } });
    private static readonly Gauge PendingMessages = Metrics.CreateGauge("agenda_outbox_pending_messages", "Number of unpublished outbox messages.");
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var lastMetricsRefreshUtc = DateTime.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await store.EnsureIndexesAsync(stoppingToken);
                break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Could not initialize Outbox indexes; retrying");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (DateTime.UtcNow - lastMetricsRefreshUtc >= TimeSpan.FromSeconds(10))
                {
                    PendingMessages.Set(await store.CountPendingAsync(stoppingToken));
                    lastMetricsRefreshUtc = DateTime.UtcNow;
                }
                var message = await store.ClaimNextAsync(stoppingToken);
                if (message is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }

                try
                {
                    using var activity = ActivitySource.StartActivity("outbox.publish");
                    activity?.SetTag("messaging.message.id", message.Id);
                    activity?.SetTag("messaging.destination", message.EventType);
                    await publisher.PublishAsync(message, stoppingToken);
                    await store.MarkPublishedAsync(message.Id, stoppingToken);
                    PublishAttempts.WithLabels("success").Inc();
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    PublishAttempts.WithLabels("failure").Inc();
                    logger.LogError(ex, "Could not publish outbox event {EventId}; retry scheduled", message.Id);
                    try { await store.ScheduleRetryAsync(message, ex, stoppingToken); }
                    catch (Exception storeError) { logger.LogError(storeError, "Could not schedule retry for outbox event {EventId}; its lease will expire", message.Id); }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { throw; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox relay failed while reading pending events; retrying");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }
}
