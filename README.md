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
    })
    .UseTransportPlugins(configuration, options =>
    {
        options.PluginFolder = Environment.GetEnvironmentVariable("TRANSPORTS_FOLDER") ?? TransportPluginOptions.DefaultFolder;
        options.SettingsFolder = configurationFolder;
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
    project also routes `Shuttle.Pigeon.Messages` commands to the Pigeon server via `MessageRoutes`
    (only used when Pigeon is configured).

The set of transports actually being monitored (their URIs) lives in the SQL Server-backed
`MonitoredTransport` table, not in `appsettings.json` — see
[.scripts/monitored-transports.sql](.scripts/monitored-transports.sql) for seeding reference data.

### Transports

The Server does not reference any Hopper transport. Transports are loaded when it starts, using
[Shuttle.Hopper.Plugins](https://github.com/Shuttle/Shuttle.Hopper/blob/master/Shuttle.Hopper.Plugins/README.md).
Each transport requires its binaries and a settings file, whose names are case-sensitive on Linux:

| Location | Contents |
|---|---|
| `{TRANSPORTS_FOLDER}/{transport}` | The binaries of the transport. The `TRANSPORTS_FOLDER` environment variable is optional and defaults to the `transports` folder of the application. |
| `{CONFIGURATION_FOLDER}/Shuttle.Hopper.{transport}.settings.json` | The settings of the transport, next to `appsettings.json`. A transport is only loaded when this file exists, and at least one is required. |

A transport is required for the scheme of every URI that is used: the inbox, the message routes, the
subscribers and every monitored transport. The host of the URI selects the child key of `Options`; for
example, `azuresq://azure/{queue}` uses the following `Shuttle.Hopper.AzureStorageQueues.settings.json`:

```json
{
  "Options": {
    "azure": {
      "ConnectionString": "UseDevelopmentStorage=true"
    }
  }
}
```

Values may be overridden in `appsettings.json`, or the user secrets, using the
`Shuttle:Hopper:Transports:{transport}` section, e.g.
`Shuttle:Hopper:Transports:AzureStorageQueues:Options:azure:ConnectionString`.

### Development

The launch profile uses the `transports` folder in the root of the repository, which is not under source
control. The Azure Storage Queues transport is active by default, and has to be downloaded before the Server
is run, and again when its version changes:

```powershell
./.package/get-transport.ps1 -Package Shuttle.Hopper.AzureStorageQueues -Version 24.0.0-rc.1
```

## Docker images

| Image | Contents |
|---|---|
| `shuttle/transportmonitor-server` | `Shuttle.Hopper.TransportMonitor.Server`. |
| `shuttle/transportmonitor-sqlserver-linux` | Sql Server with a `TransportMonitor` database, for demonstration purposes only. |

The images do not contain any settings, nor any transport. Mount a folder that contains `appsettings.json`,
and the settings file of each transport that is used, and specify it using `CONFIGURATION_FOLDER`.

### Adding a transport

Each transport is available as an image that contains only its binaries, such as
`shuttle/hopper-transport-azurestoragequeues`; see
[Transport images](https://github.com/Shuttle/Shuttle.Hopper/blob/master/Shuttle.Hopper.Plugins/README.md#transport-images)
for all of them. The tag is the version of `Shuttle.Hopper`, and has to have the same major version as that
used by Shuttle.Hopper.TransportMonitor, which is `24` for Shuttle.Hopper.TransportMonitor `1.0.0`.

#### Docker

Copy the transport to a volume:

```powershell
docker run --rm -v transportmonitor-transports:/transports shuttle/hopper-transport-azurestoragequeues:24.0.0-rc.1
```

Then specify the volume, and the settings file of the transport, for the Server:

```powershell
docker run -d --name transportmonitor-server -e "CONFIGURATION_FOLDER=/configuration" -e "TRANSPORTS_FOLDER=/transports" -v "transportmonitor-transports:/transports:ro" -v "{folder}/server-appsettings.json:/configuration/appsettings.json:ro" -v "{folder}/Shuttle.Hopper.AzureStorageQueues.settings.json:/configuration/Shuttle.Hopper.AzureStorageQueues.settings.json:ro" shuttle/transportmonitor-server:{version}
```

More than one transport may be copied to the same volume, since one is required for the scheme of every
monitored transport. Run the transport image again, and restart the container, to use another version of the
transport.

#### Azure Container Apps

An init container copies the transport to a volume that only exists for the replica, and the settings files
are mounted from secrets:

```bicep
template: {
  initContainers: [
    {
      name: 'transport'
      image: transportImage
      volumeMounts: [
        { volumeName: 'transports', mountPath: '/transports' }
      ]
    }
  ]
  containers: [
    {
      name: 'transportmonitor-server'
      image: transportMonitorServerImage
      env: [
        { name: 'CONFIGURATION_FOLDER', value: '/configuration' }
        { name: 'TRANSPORTS_FOLDER', value: '/transports' }
      ]
      volumeMounts: [
        { volumeName: 'transports', mountPath: '/transports' }
        { volumeName: 'configuration', mountPath: '/configuration' }
      ]
    }
  ]
  volumes: [
    { name: 'transports', storageType: 'EmptyDir' }
    {
      name: 'configuration'
      storageType: 'Secret'
      secrets: [
        { secretRef: 'appsettings', path: 'appsettings.json' }
        { secretRef: 'transport-settings', path: 'Shuttle.Hopper.AzureStorageQueues.settings.json' }
      ]
    }
  ]
}
```

#### Custom image

The transport may also be included in an image that is based on that of the Server, in which case
`TRANSPORTS_FOLDER` is not required:

```dockerfile
FROM shuttle/transportmonitor-server:{version}

COPY --from=shuttle/hopper-transport-azurestoragequeues:24.0.0-rc.1 /plugins/ /opt/shuttle.hopper.transportmonitor.server/transports/
```

#### Other transports

A transport that does not have an image is downloaded using the
[`get-transport.ps1`](.package/get-transport.ps1) script, which requires PowerShell, the .NET SDK and access
to the NuGet sources. The folder that it creates may be mounted, or copied to a custom image:

```powershell
./.package/get-transport.ps1 -Package {package} -Version {version} -Runtime linux-x64
```

### Building the images

The following requires Docker, PowerShell and the .NET SDK. It creates the images, tagged with both the
version and `latest`, as well as the migration bundles for Linux and Windows in `.package/deployment`:

```powershell
dotnet msbuild .package/package.msbuild -p:Version={version}
```

The images are pushed using `.package/docker-push.ps1`, which only pushes the `latest` tag for a stable
version.
