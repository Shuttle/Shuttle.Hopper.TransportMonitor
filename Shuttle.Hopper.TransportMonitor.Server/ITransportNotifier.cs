namespace Shuttle.Hopper.TransportMonitor.Server;

public interface ITransportNotifier
{
    Task NotifyAsync(IHandlerContext context, IReadOnlyCollection<string> transportUris, CancellationToken cancellationToken = default);
}
