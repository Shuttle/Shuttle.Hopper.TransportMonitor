namespace Shuttle.Hopper.TransportMonitor.Server;

public class ProcessTracker : IProcessTracker
{
    private DateTime _processMessageDate = DateTime.MinValue;

    public bool ShouldProcess => (DateTime.Now - _processMessageDate).TotalMinutes >= 1;

    public void Processed()
    {
        _processMessageDate = DateTime.Now;
    }
}