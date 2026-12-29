using Microsoft.EntityFrameworkCore;

namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public class MonitoredTransportRepository(TransportMonitorDbContext dbContext) : IMonitoredTransportRepository
{
    public async Task<IEnumerable<MonitoredTransport>> AllAsync(CancellationToken cancellationToken = default)
    {
        return (await dbContext.MonitoredTransports.AsNoTracking().ToListAsync(cancellationToken))
            .Select(item => new MonitoredTransport(item.TransportUri, item.IgnoreTill));
    }

    public async Task SaveAsync(MonitoredTransport monitoredTransport, CancellationToken cancellationToken = default)
    {
        var model = await dbContext.MonitoredTransports.FirstOrDefaultAsync(item => item.TransportUri == monitoredTransport.TransportUri, cancellationToken);

        if (model == null)
        {
            return;
        }

        model.IgnoreTill = monitoredTransport.IgnoreTill;

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}