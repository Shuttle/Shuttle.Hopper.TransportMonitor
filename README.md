# Shuttle.Hopper.TransportMonitor

Shuttle.Hopper.TransportMonitor periodically checks a configured set of [Shuttle.Hopper](https://github.com/Shuttle/Shuttle.Hopper)
transports (queues) for pending messages and reports any that are not empty. It either publishes a
`TransportNotEmpty` event for each one, or, when [Shuttle.Pigeon](https://github.com/Shuttle/Shuttle.Pigeon)
is configured, sends a single email via Pigeon listing them.

It is built as four projects:

*   **Shuttle.Hopper.TransportMonitor** — core abstractions: the `MonitoredTransport` domain type and
    `IMonitoredTransportRepository`, plus the `AddTransportMonitor()` builder used to register the
    feature with a service collection.
*   **Shuttle.Hopper.TransportMonitor.SqlServer** — an EF Core implementation of
    `IMonitoredTransportRepository` that persists monitored transports to SQL Server.
*   **Shuttle.Hopper.TransportMonitor.Messages** — the `TransportNotEmpty` (`v1`) event published by
    the server; see [its README](Shuttle.Hopper.TransportMonitor.Messages/README.md).
*   **Shuttle.Hopper.TransportMonitor.Server** — a .NET generic host that wires the above into a
    running Shuttle.Hopper bus and reacts to schedule notifications.

## How it works

`Shuttle.Hopper.TransportMonitor.Server` hosts a Shuttle.Hopper bus (`AddHopper`) and registers
`ScheduleNotificationHandler`, an `IContextMessageHandler<ScheduleNotification>`. An external
scheduler publishes `ScheduleNotification` messages onto the bus's inbox; when one arrives with
`Name == "TransportMonitor"`, the handler runs (rate-limited to at most once a minute via
`IProcessTracker`):

1.  Loads the monitored transports from `IMonitoredTransportRepository` whose `IgnoreTill` has
    elapsed (`MonitoredTransport.ShouldNotify`).
2.  For each one, asks the bus's `ITransportService` whether the transport currently has pending
    messages.
3.  Any transport that is not empty is added to a notification list, and its `IgnoreTill` is pushed
    forward by `IgnoreDuplicateTimeSpan` (via `IMonitoredTransportRepository.SaveAsync`) so the same
    transport isn't reported again until that window elapses.
4.  If any transports were found not empty, the registered `ITransportNotifier` reports them:
    *   **Pigeon configured** (`Shuttle:Hopper:TransportMonitor:Pigeon` section present) —
        `PigeonTransportNotifier` sends one HTML `Shuttle.Pigeon.Messages.v1.SendMessage` command listing
        them to the configured `Recipients`. A message route must send `Shuttle.Pigeon.Messages` to the
        Pigeon server's inbox.
    *   **Pigeon not configured** — `EventTransportNotifier` publishes one
        `Shuttle.Hopper.TransportMonitor.Messages.v1.TransportNotEmpty` event per transport. Subscribers
        are resolved from the SQL Server subscription store (`Shuttle.Hopper.SqlServer.Subscription`),
        so subscribing endpoints must register their subscriptions in the same store.

## Registration

```csharp
services
    .AddTransportMonitor()
    .UseSqlServer(options =>
    {
        configuration.GetSection(TransportMonitorSqlServerOptions.SectionName).Bind(options);
        options.ConnectionString = configuration.GetConnectionString("Automation");
    })
    .Services
    .AddHopper(options => configuration.GetSection(HopperOptions.SectionName).Bind(options))
    .AddMessageHandlersFrom(typeof(Program).Assembly)
    .UseSqlServerSubscription(options =>
    {
        configuration.GetSection(SqlServerSubscriptionOptions.SectionName).Bind(options);

        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            options.ConnectionString = configuration.GetConnectionString("Automation")!;
        }
    });
```

The subscription store is chosen in the Server project, which is the composition root. The
`Shuttle.Hopper.TransportMonitor` and `.Messages` projects do not reference any subscription
implementation. Swapping to another store only means changing the `UseSqlServerSubscription` call
(and its package reference) in the Server.

`AddTransportMonitor()` returns a `TransportMonitorBuilder`; `UseSqlServer` (from the `.SqlServer`
project) configures EF Core persistence and registers `IMonitoredTransportRepository`.

## Configuration

```json
{
  "Shuttle": {
    "Hopper": {
      "TransportMonitor": {
        "Environment": "Production",
        "IgnoreDuplicateTimeSpan": "00:15:00",
        "SqlServer": {
          "Schema": "transportmonitor",
          "CommandTimeout": "00:01:00"
        },
        "Pigeon": {
          "Channel": "email",
          "Sender": "noreply@example.com",
          "Recipients": ["ops@example.com"]
        }
      },
      "Inbox": {
        "WorkTransportUri": "azuresq://azure/transportmonitor-server-work",
        "DeferredTransportUri": "azuresq://azure/transportmonitor-server-deferred",
        "ErrorTransportUri": "azuresq://azure/transportmonitor-server-error",
        "ThreadCount": 1
      }
    },
    "SqlServer": {
      "Subscription": {
        "Schema": "dbo",
        "ConfigureDatabase": true
      }
    }
  },
  "ConnectionStrings": {
    "Automation": "..."
  }
}
```

*   `Environment` — included in the notification email subject/body and in the `TransportNotEmpty`
    event.
*   `Pigeon` (optional) — when present, notifications are sent via Pigeon instead of published as
    events. `Sender` and at least one `Recipients` entry are required (startup fails otherwise);
    `Channel` defaults to `email`. Omit the section entirely to publish `TransportNotEmpty` events.
*   `IgnoreDuplicateTimeSpan` — how long a transport is suppressed from re-notification after being
    reported not-empty.
*   `SqlServer:ConnectionString` (bound separately from the `ConnectionStrings:Automation` value) /
    `Schema` / `CommandTimeout` — EF Core persistence settings; see
    [Shuttle.Hopper.TransportMonitor.SqlServer/README.md](Shuttle.Hopper.TransportMonitor.SqlServer/README.md)
    for schema and migration details.
*   `Shuttle:Hopper:SqlServer:Subscription` (optional) — subscription store settings for published events.
    `ConnectionString` defaults to `ConnectionStrings:Automation`; `Schema` defaults to `dbo`; with
    `ConfigureDatabase` (default `true`) the subscription table is created if missing.
*   `Inbox` / other `Shuttle:Hopper` settings — standard Shuttle.Hopper bus configuration; the Server
    project also configures Azure Storage Queues as its transport and routes `Shuttle.Pigeon.Messages`
    commands to the Pigeon server via `MessageRoutes` (only used when Pigeon is configured).

The set of transports actually being monitored (their URIs) lives in the SQL Server-backed
`MonitoredTransport` table, not in `appsettings.json` — see
[.scripts/monitored-transports.sql](.scripts/monitored-transports.sql) for seeding reference data.

## Deployment

`.package/` and `.pipelines/` contain the container packaging (Dockerfile, Kubernetes manifests,
`package.msbuild`) and Azure Pipelines definitions used to build and deploy
`Shuttle.Hopper.TransportMonitor.Server` as a container.
