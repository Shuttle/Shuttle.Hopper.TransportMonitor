# Shuttle.Hopper.TransportMonitor.Messages

```
PM> Install-Package Shuttle.Hopper.TransportMonitor.Messages
```

Reference this package in any endpoint that should react to notifications from the `Shuttle.Hopper.TransportMonitor.Server` endpoint.

## `TransportNotEmpty` (`v1`)

Published by `Shuttle.Hopper.TransportMonitor.Server` for each monitored transport found to contain pending messages, when no `Pigeon` configuration is present.

```csharp
namespace Shuttle.Hopper.TransportMonitor.Messages.v1;

public class TransportNotEmpty
{
    public DateTimeOffset DateDetected { get; set; }
    public string Environment { get; set; } = string.Empty;
    public string TransportUri { get; set; } = string.Empty;
}
```

| Property       | Description                                                          |
|----------------|----------------------------------------------------------------------|
| `DateDetected` | When the monitor found the transport to be not empty.                |
| `Environment`  | The `Environment` value configured on the monitor (e.g. `Production`). |
| `TransportUri` | The URI of the transport that contains pending messages.             |

A subscriber registers for the event in the usual way, e.g.:

```csharp
services
    .AddHopper(options => configuration.GetSection(HopperOptions.SectionName).Bind(options))
    .AddSubscription<TransportNotEmpty>();
```

`Shuttle.Hopper.TransportMonitor.Server` resolves subscribers from a SQL Server subscription store (`Shuttle.Hopper.SqlServer.Subscription`). A subscriber must register its subscription in that same store (same database and schema) by calling `UseSqlServerSubscription(...)`. Otherwise the publisher finds no subscribers and the event goes nowhere.
