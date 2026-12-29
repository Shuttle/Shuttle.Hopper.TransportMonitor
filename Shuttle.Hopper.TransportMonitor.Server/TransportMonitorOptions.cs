namespace Shuttle.Hopper.TransportMonitor.Server;

public class TransportMonitorOptions
{
    public const string SectionName = "Shuttle:Hopper:TransportMonitor";

    public string Environment { get; set; } = "Development";

    public TimeSpan IgnoreDuplicateTimeSpan { get; set; } = TimeSpan.FromDays(1);
}