namespace Shuttle.Hopper.TransportMonitor;

public interface IMonitoredTransportRepository
{
    Task<IEnumerable<MonitoredTransport>> AllAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(MonitoredTransport monitoredTransport, CancellationToken cancellationToken = default);
}