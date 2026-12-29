namespace Shuttle.Hopper.TransportMonitor;

public class MonitoredTransport(string transportUri, DateTimeOffset? ignoreTill)
{
    public DateTimeOffset? IgnoreTill { get; private set; } = ignoreTill;

    public bool ShouldNotify => !IgnoreTill.HasValue || IgnoreTill.Value < DateTime.Now;
    public string TransportUri { get; } = !string.IsNullOrWhiteSpace(transportUri) ? transportUri : throw new ArgumentException(nameof(transportUri));

    public MonitoredTransport IgnoreFor(TimeSpan timeSpan)
    {
        IgnoreTill = DateTimeOffset.UtcNow.Add(timeSpan);
        return this;
    }

    public MonitoredTransport WithIgnoreTill(DateTimeOffset ignoreTill)
    {
        IgnoreTill = ignoreTill;
        return this;
    }
}