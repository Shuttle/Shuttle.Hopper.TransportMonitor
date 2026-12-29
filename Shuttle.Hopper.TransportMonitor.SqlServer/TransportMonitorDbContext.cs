using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public class TransportMonitorDbContext : DbContext
{
    private readonly TransportMonitorSqlServerOptions _transportMonitorSqlServerOptions;

    public TransportMonitorDbContext(DbContextOptions<TransportMonitorDbContext> options, IOptions<TransportMonitorSqlServerOptions> transportMonitorDbContextOptions) : base(options)
    {
        ArgumentNullException.ThrowIfNull(transportMonitorDbContextOptions);

        _transportMonitorSqlServerOptions = transportMonitorDbContextOptions.Value;
    }

    public DbSet<Models.MonitoredTransport> MonitoredTransports { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(_transportMonitorSqlServerOptions.Schema);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            entityType.SetTableName(entityType.DisplayName());
        }
    }
}