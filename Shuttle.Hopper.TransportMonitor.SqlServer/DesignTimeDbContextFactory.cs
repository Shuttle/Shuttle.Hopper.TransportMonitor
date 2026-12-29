using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TransportMonitorDbContext>
{
    public TransportMonitorDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TransportMonitorDbContext>();

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<DesignTimeDbContextFactory>()
            .Build();

        var transportMonitorDbContextOptions = configuration.GetSection(TransportMonitorSqlServerOptions.SectionName).Get<TransportMonitorSqlServerOptions>();

        if (transportMonitorDbContextOptions == null)
        {
            throw new ArgumentException($"Could not find a configuration section for '{TransportMonitorSqlServerOptions.SectionName}'.");
        }

        Console.WriteLine($"[DesignTimeDbContextFactory] : ConnectionString = '{transportMonitorDbContextOptions.ConnectionString}'");
        Console.WriteLine($"[DesignTimeDbContextFactory] : Schema = '{transportMonitorDbContextOptions.Schema}'");

        var connectionString = configuration.GetConnectionString(transportMonitorDbContextOptions.ConnectionString);

        optionsBuilder.UseSqlServer(connectionString, builder => builder.MigrationsHistoryTable("__EFMigrationsHistory", transportMonitorDbContextOptions.Schema));

        return new(optionsBuilder.Options, Options.Create(transportMonitorDbContextOptions));
    }
}