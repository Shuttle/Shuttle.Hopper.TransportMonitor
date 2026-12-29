using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shuttle.Hopper.Scheduling.Messages.v1;

namespace Shuttle.Hopper.TransportMonitor.Server;

public class ScheduleNotificationHandler(ILogger<ScheduleNotificationHandler> logger, IOptions<TransportMonitorOptions> transportMonitorOptions, IProcessTracker processTracker, ITransportService transportService, IMonitoredTransportRepository monitoredTransportRepository, ITransportNotifier transportNotifier)
    : IContextMessageHandler<ScheduleNotification>
{
    public async Task HandleAsync(IHandlerContext<ScheduleNotification> context, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!context.Message.Name.Equals("TransportMonitor") || !processTracker.ShouldProcess)
            {
                return;
            }

            var transportUrisNotEmpty = new List<string>();

            foreach (var monitoredTransport in (await monitoredTransportRepository.AllAsync(cancellationToken)).Where(item => item.ShouldNotify))
            {
                logger.LogInformation($"[checking] : transport uri '{monitoredTransport}'");

                try
                {
                    var queue = await transportService.GetAsync(monitoredTransport.TransportUri, cancellationToken);

                    if (!await queue.HasPendingAsync(cancellationToken))
                    {
                        logger.LogInformation($"[empty] : transport uri '{monitoredTransport}'");
                        continue;
                    }

                    logger.LogInformation($"[not-empty] : transport uri '{monitoredTransport}'");

                    transportUrisNotEmpty.Add(monitoredTransport.TransportUri);

                    await monitoredTransportRepository.SaveAsync(monitoredTransport.IgnoreFor(transportMonitorOptions.Value.IgnoreDuplicateTimeSpan), cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, $"An error occurred while monitoring the transport uri '{monitoredTransport}'.");
                }
            }

            if (transportUrisNotEmpty.Any())
            {
                await transportNotifier.NotifyAsync(context, transportUrisNotEmpty, cancellationToken);

                logger.LogWarning($"The following '{transportMonitorOptions.Value.Environment}' transports are not empty: {string.Join(", ", transportUrisNotEmpty)}");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while processing the message.");
        }

        processTracker.Processed();
    }
}