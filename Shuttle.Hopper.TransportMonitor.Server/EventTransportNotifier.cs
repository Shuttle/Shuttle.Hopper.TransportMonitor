using Microsoft.Extensions.Options;
using Shuttle.Contract;
using Shuttle.Hopper.TransportMonitor.Messages.v1;

namespace Shuttle.Hopper.TransportMonitor.Server;

public class EventTransportNotifier(IOptions<TransportMonitorOptions> transportMonitorOptions) : ITransportNotifier
{
    public async Task NotifyAsync(IHandlerContext context, IReadOnlyCollection<string> transportUris, CancellationToken cancellationToken = default)
    {
        Guard.AgainstNull(context);
        Guard.AgainstNull(transportUris);

        var dateDetected = DateTimeOffset.UtcNow;

        foreach (var transportUri in transportUris)
        {
            await context.PublishAsync(new TransportNotEmpty
            {
                DateDetected = dateDetected,
                Environment = transportMonitorOptions.Value.Environment,
                TransportUri = transportUri
            }, cancellationToken: cancellationToken);
        }
    }
}
