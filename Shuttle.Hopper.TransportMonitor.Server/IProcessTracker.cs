namespace Shuttle.Hopper.TransportMonitor.Server;

public interface IProcessTracker
{
    bool ShouldProcess { get; }
    void Processed();
}