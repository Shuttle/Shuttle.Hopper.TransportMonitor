namespace Shuttle.Hopper.TransportMonitor.Server;

public class PigeonOptions
{
    public const string SectionName = "Shuttle:Hopper:TransportMonitor:Pigeon";

    public string Channel { get; set; } = "email";
    public List<string> Recipients { get; set; } = [];
    public string Sender { get; set; } = string.Empty;
}
