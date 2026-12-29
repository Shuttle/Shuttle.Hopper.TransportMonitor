namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public class TransportMonitorSqlServerOptions
{
    public const string SectionName = "Shuttle:Hopper:TransportMonitor:SqlServer";
    public TimeSpan CommandTimeout { get; set; } = TimeSpan.FromMinutes(1);

    public string ConnectionString { get; set; } = string.Empty;
    public string Schema { get; set; } = "transportmonitor";
}