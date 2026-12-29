# Shuttle.Hopper.TransportMonitor.SqlServer

EF Core persistence for the TransportMonitor service: an `IMonitoredTransportRepository`
implementation backed by a `TransportMonitorDbContext`, registered via
`TransportMonitorBuilder.UseSqlServer(...)`. Schema: `transportmonitor`.

The persisted `MonitoredTransport` table has a single entity per monitored transport URI:

| Column         | Type              | Notes                                                    |
|----------------|-------------------|-----------------------------------------------------------|
| `TransportUri` | `varchar(512)`    | Primary key.                                              |
| `IgnoreTill`   | `datetimeoffset`  | Nullable; suppresses re-notification until this instant.  |

## Migrations

The database is created, or updated, using the following, or using a migration bundle created when
[building the images](../README.md#building-the-images):

```powershell
dotnet ef database update --project Shuttle.Hopper.TransportMonitor.SqlServer -- --connection "Server=.;Database=TransportMonitor;User ID=<user>;Password=<password>;TrustServerCertificate=True"
```

Without `--connection`, the `Shuttle:Hopper:TransportMonitor:SqlServer` section of the user secrets of the
project is used, where the `ConnectionString` value is the name of an entry in `ConnectionStrings`.
