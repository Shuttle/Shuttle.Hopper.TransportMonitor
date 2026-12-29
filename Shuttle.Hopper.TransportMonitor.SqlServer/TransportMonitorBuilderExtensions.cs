using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public static class TransportMonitorBuilderExtensions
{
    extension(TransportMonitorBuilder transportMonitorBuilder)
    {
        public TransportMonitorBuilder UseSqlServer(Action<TransportMonitorSqlServerOptions> configureOptions)
        {
            ArgumentNullException.ThrowIfNull(transportMonitorBuilder);

            transportMonitorBuilder.Services.AddOptions<TransportMonitorSqlServerOptions>().Configure(configureOptions);
            transportMonitorBuilder.Services.AddSingleton<IValidateOptions<TransportMonitorSqlServerOptions>, TransportMonitorSqlServerOptionsValidator>();

            transportMonitorBuilder.Services.AddScoped<IMonitoredTransportRepository, MonitoredTransportRepository>();

            transportMonitorBuilder.Services.AddDbContext<TransportMonitorDbContext>((serviceProvider, options) =>
            {
                var transportMonitorDbContextOptions = serviceProvider.GetRequiredService<IOptions<TransportMonitorSqlServerOptions>>();

                options.UseSqlServer(transportMonitorDbContextOptions.Value.ConnectionString, sqlServerOptions =>
                {
                    sqlServerOptions.CommandTimeout((int)transportMonitorDbContextOptions.Value.CommandTimeout.TotalSeconds);
                });
            });

            return transportMonitorBuilder;
        }
    }
}