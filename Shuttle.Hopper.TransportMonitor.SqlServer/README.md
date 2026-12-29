# Shuttle.Hopper.TransportMonitor.SqlServer

EF Core persistence for the TransportMonitor service: an `IMonitoredTransportRepository`
implementation backed by a `TransportMonitorDbContext`, registered via
`TransportMonitorBuilder.UseSqlServer(...)`. Schema: `transportmonitor`.

The persisted `MonitoredTransport` table has a single entity per monitored transport URI:

| Column         | Type              | Notes                                                    |
|----------------|-------------------|-----------------------------------------------------------|
| `TransportUri` | `varchar(512)`    | Primary key.                                              |
| `IgnoreTill`   | `datetimeoffset`  | Nullable; suppresses re-notification until this instant.  |