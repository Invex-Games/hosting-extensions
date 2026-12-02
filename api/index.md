# API Reference

The `Invex.Extensions.Hosting` package exposes four public types, and `Invex.Extensions.Hosting.WindowsServices` adds
seven for running as a Windows service. This reference is generated from their XML documentation, and each package's
public surface is locked by snapshot tests (`PublicApiTests`).

## Invex.Extensions.Hosting

| Type | Kind | Description |
|---|---|---|
| [`ServiceCollectionExtensions`](xref:Invex.Extensions.Hosting.ServiceCollectionExtensions) | static class | `AddSingleton`, `AddScoped` and `AddHostedService` overloads that register one implementation under several service types sharing a single instance. |

## Invex.Extensions.Hosting.Control

| Type | Kind | Description |
|---|---|---|
| [`IHostControl`](xref:Invex.Extensions.Hosting.Control.IHostControl) | interface | Extends `IHostApplicationLifetime` with `StopApplication(int exitCode)`. |
| [`HostControlHostExtensions`](xref:Invex.Extensions.Hosting.Control.HostControlHostExtensions) | static class | `AddHostControl()` registration extension for `IHostControl`. |

## Invex.Extensions.Hosting.Service

| Type | Kind | Description |
|---|---|---|
| [`CycleBackgroundService`](xref:Invex.Extensions.Hosting.Service.CycleBackgroundService) | abstract class | `BackgroundService` base class that runs work on a fixed, drift-free cadence. |

## Invex.Extensions.Hosting.WindowsServices

Separate package: `Invex.Extensions.Hosting.WindowsServices`.

| Type | Kind | Description |
|---|---|---|
| [`WindowsServiceHostingExtensions`](xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceHostingExtensions) | static class | `AddWindowsServiceIntegration` / `UseWindowsServiceIntegration`: run the host as a Windows service, with the working directory and exit codes set up for recovery. |
| [`WindowsServiceCommands`](xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceCommands) | static class | Handles `service install`, `uninstall`, `start`, `stop` and `status` from the program's command line. |
| [`WindowsServiceInstaller`](xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceInstaller) | static class | Installs, uninstalls, starts, stops and queries services from code. |
| [`WindowsServiceOptions`](xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceOptions) | class | Service name, display name, description, start type, account, recovery, dependencies and arguments. |
| [`ServiceAccount`](xref:Invex.Extensions.Hosting.WindowsServices.ServiceAccount) | class | The account a service runs as: Local Service, Network Service, Local System or a user. |
| [`ServiceRecovery`](xref:Invex.Extensions.Hosting.WindowsServices.ServiceRecovery) | class | Restart delays and reset period applied as the service's recovery options. |
| [`ServiceStartType`](xref:Invex.Extensions.Hosting.WindowsServices.ServiceStartType) | enum | Automatic, automatic (delayed), manual or disabled. |

## Typical flow

```csharp
builder.Services.AddHostControl();                              // IHostControl
builder.Services.AddHostedService<IWorkerStatus, Worker>();     // Worker : CycleBackgroundService, IWorkerStatus
```

For task-oriented guides, start with the [Introduction](../docs/introduction.md).
