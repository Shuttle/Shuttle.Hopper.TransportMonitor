using Microsoft.Extensions.DependencyInjection;

namespace Shuttle.Hopper.TransportMonitor;

public class TransportMonitorBuilder(IServiceCollection services)
{
    public IServiceCollection Services { get; } = services;
}