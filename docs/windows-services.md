# Windows Services

The `Invex.Extensions.Hosting.WindowsServices` package runs a Generic Host app as a Windows service and installs it,
without nssm. This page covers setup, the `service` commands, recovery, logging and moving an existing nssm service
over.

## What it adds

Microsoft's `Microsoft.Extensions.Hosting.WindowsServices` already connects the host to the Service Control Manager on
.NET Framework 4.6.2 and later and on modern .NET. This package builds on it and adds the parts nssm used to provide:

| nssm | This package |
|---|---|
| `nssm install`, `remove`, `start`, `stop`, `status` | `myapp service install`, `uninstall`, `start`, `stop`, `status` |
| AppDirectory | The working directory is set to the program's folder, not `C:\Windows\System32` |
| Restart when the app exits | Windows recovery options, plus a non-zero exit code when the app stops itself because of an error |
| Display name, description, start type, account, dependencies | Set in code, overridable on the command line |
| stdout/stderr to rotating files | Use a file logger such as `Invex.Extensions.Logging.File`; the Windows event log works too |

The same program still runs normally from a console: nothing changes unless Windows started it as a service.

## Setup

```powershell
dotnet add package Invex.Extensions.Hosting.WindowsServices
```

```csharp
using Invex.Extensions.Hosting.WindowsServices;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.AddWindowsServiceIntegration(options =>
{
    options.ServiceName = "InvexWorker";
    options.DisplayName = "Invex Worker";
    options.Description = "Processes the work queue.";
});

// "myapp service ..." runs the command and exits; anything else starts the app.
if (WindowsServiceCommands.TryRun(builder, args, out var exitCode))
    return exitCode;

builder.Services.AddHostedService<Worker>();
var host = builder.Build();

try
{
    await host.RunAsync();
}
catch (Exception)
{
    // The 11.0 hosting packages rethrow the failure that stopped the app, after logging it.
    return Environment.ExitCode != 0 ? Environment.ExitCode : 1;
}

// Keeps an exit code set by IHostControl.StopApplication(code) when run from a console.
return Environment.ExitCode;
```

The `try`/`catch` matters with version 11.0 of the `Microsoft.Extensions.Hosting` packages: when a `BackgroundService`
fails and stops the host, `Run` and `RunAsync` throw that exception (version 10.0 returns normally). As a service the
exit code has already been reported by then, so recovery works either way, but catching it avoids an unhandled
exception and keeps the exit code non-zero when the app runs from a console.

Apps built with `Host.CreateDefaultBuilder` call `UseWindowsServiceIntegration` on the `IHostBuilder` instead, and pass
that builder to `TryRun`.

<xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceHostingExtensions.AddWindowsServiceIntegration*> also
registers <xref:Invex.Extensions.Hosting.Control.IHostControl>, so components can stop the service with an exit code.

## Settings

<xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceOptions> holds the settings, and the install command uses
them as its defaults:

| Setting | Default | Command-line override |
|---|---|---|
| `ServiceName` | The application name (normally the entry assembly's name); at most 80 characters | `--name` |
| `DisplayName` | `ServiceName` | `--display-name` |
| `Description` | None | `--description` |
| `StartType` | `Automatic` | `--start automatic\|delayed\|manual\|disabled` |
| `Account` | `ServiceAccount.LocalService` | `--account`, `--password` |
| `Recovery` | Restart after 1 minute, twice, then stay stopped; reset after a day | `--recovery`, `--recovery-reset`, `--keep-restarting` |
| `Dependencies` | None | `--depends-on` (repeatable, added to the configured ones) |
| `Arguments` | None | `-- <arguments>` (replaces the configured ones) |
| `EventLogSourceName` | The application name | None |

Only `ServiceName` and `EventLogSourceName` matter while the service runs. A service in its own process doesn't need
its name to match the installed name, so one program can be installed several times with `--name`.

## Commands

Run these from the folder the program is installed in. `install` and `uninstall` need an elevated prompt.

```powershell
myapp service install
myapp service install --account LocalSystem --start delayed
myapp service install --name InvexWorker2 --display-name "Invex Worker 2" -- --queue secondary
myapp service start
myapp service status
myapp service stop
myapp service uninstall
myapp service help
```

`install` registers the program that is running: its executable, or `dotnet` and the app's `.dll` when it was started
with `dotnet app.dll`. Arguments after `--` are passed to the program each time the service starts. `start`, `stop` and
`uninstall` wait up to 30 seconds for the service (`--timeout <seconds>` changes that), and `uninstall` stops a running
service first.

The exit code is 0 on success, 1 when the command failed (for example without administrator rights, or when the
service is already installed) and 2 for invalid usage.

Setup tools and tests can call <xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceInstaller> directly.

## Accounts

New installs run as **Local Service**, the built-in account with the fewest privileges. It cannot write to most
folders, including `Program Files`. If the service writes logs or data next to the program, either grant Local
Service write access to that folder or install with another account:

| Account | `--account` | Notes |
|---|---|---|
| Local Service | `LocalService` | Default. Minimal local rights, anonymous on the network |
| Network Service | `NetworkService` | Minimal local rights, the computer's identity on the network |
| Local System | `LocalSystem` | Full local rights; what nssm uses by default |
| A user | `DOMAIN\user --password <password>` | Needs the "Log on as a service" right, which the installer does not grant |
| A group managed service account | `DOMAIN\name$` | No password |

## Recovery

The Service Control Manager restarts a failed service according to its recovery options
(<xref:Invex.Extensions.Hosting.WindowsServices.ServiceRecovery>). A service counts as failed when its process ends
without reporting that it stopped, or when it stops with a non-zero exit code. The installer turns on the second case
whenever restarts are configured.

When the app stops itself, this package reports a non-zero exit code if:

- something called <xref:Invex.Extensions.Hosting.Control.IHostControl>`.StopApplication(exitCode)` with a non-zero
  code (or otherwise set `Environment.ExitCode`), or
- a `BackgroundService` ended with an exception, including an `OperationCanceledException` such as an HTTP timeout,
  and the host stopped because of it (the default `BackgroundServiceExceptionBehavior`). This covers background
  services registered with `AddHostedService`, which registers them as singletons; one registered as transient is a
  new instance each time it's resolved, so its failure can't be seen, and only an exit code set by the app counts.

Microsoft's own lifetime always reports a clean stop in both cases, so without this the service would not be restarted.
Stopping the service from the Services console or `myapp service stop` reports 0 unless the app set an exit code, so
Windows leaves it stopped.

```powershell
myapp service install --recovery 10,60,300 --keep-restarting   # 10 s, 1 min, then every 5 min
myapp service install --recovery none
```

## Logging

A service has no console, so console output goes nowhere. Two options:

- **Files.** Add a file logger, such as [`Invex.Extensions.Logging.File`](https://www.nuget.org/packages/Invex.Extensions.Logging.File),
  which rolls files over by size and time. Relative paths resolve against the program's folder, because the working
  directory is set there. Make sure the service account can write to the log folder.
- **The event log.** `UseWindowsService` adds the Windows event log provider, which logs warnings and errors to the
  Application log under `EventLogSourceName`. The install command registers that source, since creating it needs
  administrator rights.

## Moving from nssm

1. Add the package and the setup code above, and deploy the new build.
2. From an elevated prompt, remove the nssm service: `nssm stop <name>` then `nssm remove <name> confirm`.
3. Install it again with the same name: `myapp service install --name <name>`, adding `--account` if the app needs
   more than Local Service (nssm used Local System).
4. Point any stdout/stderr log settings at a file logger instead.
5. Start it: `myapp service start`.

## Trimming and Native AOT

On .NET 10 and later the package is marked trim- and AOT-compatible (`IsAotCompatible`), so the trim and AOT
analyzers check it on every build, and publishing with `PublishTrimmed` or `PublishAot` raises no warnings from it.

## Limits

- The program must use this package; unlike nssm it can't wrap an arbitrary executable.
- Windows gives a stopping service about 20 seconds by default before it may kill it. Keep `HostOptions.ShutdownTimeout`
  within that.
- The installer does not grant "Log on as a service" to user accounts, and does not set per-service environment
  variables.

## See also

- [Host Control](host-control.md): stop the app with an exit code.
- [Create a Windows Service using BackgroundService](https://learn.microsoft.com/dotnet/core/extensions/windows-service)
  (Microsoft Learn)
- <xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceHostingExtensions>
- <xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceCommands>
- <xref:Invex.Extensions.Hosting.WindowsServices.WindowsServiceOptions>
