namespace Shuttle.Hopper.TransportMonitor.Messages.v1;

public class TransportNotEmpty
{
    public DateTimeOffset DateDetected { get; set; }
    public string Environment { get; set; } = string.Empty;
    public string TransportUri { get; set; } = string.Empty;
}
