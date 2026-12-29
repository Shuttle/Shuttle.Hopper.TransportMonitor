using Microsoft.Extensions.Options;

namespace Shuttle.Hopper.TransportMonitor.SqlServer;

public class TransportMonitorSqlServerOptionsValidator : IValidateOptions<TransportMonitorSqlServerOptions>
{
    public ValidateOptionsResult Validate(string? name, TransportMonitorSqlServerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return ValidateOptionsResult.Fail("Options 'ConnectionString' is required.");
        }

        if (string.IsNullOrWhiteSpace(options.Schema))
        {
            return ValidateOptionsResult.Fail("Options 'Schema' is required.");
        }

        return ValidateOptionsResult.Success;
    }
}