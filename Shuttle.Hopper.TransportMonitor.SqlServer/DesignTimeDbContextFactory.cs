using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TransportMonitorDbContext>
{
    public TransportMonitorDbContext CreateDbContext(string[] args)
    {
        var connectionString = GetConnectionString(args);

        if (connectionString != null)
        {
            return CreateDbContext(connectionString, new() { ConnectionString = connectionString });
        }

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

        return CreateDbContext(configuration.GetConnectionString(transportMonitorDbContextOptions.ConnectionString), transportMonitorDbContextOptions);
    }

    private static TransportMonitorDbContext CreateDbContext(string? connectionString, TransportMonitorSqlServerOptions options)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TransportMonitorDbContext>();

        optionsBuilder.UseSqlServer(connectionString, builder => builder.MigrationsHistoryTable("__EFMigrationsHistory", options.Schema));

        return new(optionsBuilder.Options, Options.Create(options));
    }

    private static string? GetConnectionString(string[] args)
    {
        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], "--connection", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return i + 1 >= args.Length
                ? throw new ArgumentException("Missing value for --connection.")
                : args[i + 1];
        }

        return null;
    }
}