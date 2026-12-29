using Microsoft.Extensions.DependencyInjection;

namespace Shuttle.Hopper.TransportMonitor;

public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public TransportMonitorBuilder AddTransportMonitor()
        {
            ArgumentNullException.ThrowIfNull(services);

            return new(services);
        }
    }
}