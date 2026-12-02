using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     A <see cref="WindowsServiceLifetime" /> that reports a failure exit code to the Service Control Manager, so that
///     the service's recovery options restart it.
/// </summary>
/// <remarks>
///     <see cref="WindowsServiceLifetime" /> always reports a clean stop, even when the app stopped itself because of an
///     error, so Windows never runs the recovery actions. This lifetime reports <see cref="Environment.ExitCode" />
///     when it is non-zero (as set by <see cref="IHostControl.StopApplication(int)" />), or 1 when the app stopped itself
///     and a <see cref="BackgroundService" /> failed.
/// </remarks>
#if NET
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
internal sealed class ExitCodeWindowsServiceLifetime(
    IHostEnvironment environment,
    IHostApplicationLifetime applicationLifetime,
    ILoggerFactory loggerFactory,
    IOptions<HostOptions> hostOptions,
    IOptions<WindowsServiceLifetimeOptions> windowsServiceOptions,
    IServiceProvider serviceProvider)
    : WindowsServiceLifetime(environment, applicationLifetime, loggerFactory, hostOptions, windowsServiceOptions)
{
    private readonly IHostApplicationLifetime _applicationLifetime = applicationLifetime;

    protected override void OnStop()
    {
        // Stopping already requested means the app stopped itself; otherwise Windows asked the service to stop.
        var selfInitiated = _applicationLifetime.ApplicationStopping.IsCancellationRequested;

        // Waits for the host to shut down.
        base.OnStop();

        // Read after shutdown, so failures during shutdown count. ServiceBase reports this once OnStop returns.
        ExitCode = ServiceExitCode.Resolve(Environment.ExitCode,
            selfInitiated,
            serviceProvider.GetServices<IHostedService>());

        if (ExitCode != 0 && Environment.ExitCode == 0)
            Environment.ExitCode = ExitCode;
    }
}

/// <summary>
///     Works out the exit code a stopping service reports.
/// </summary>
internal static class ServiceExitCode
{
    /// <summary>
    ///     The code reported when the app stopped itself because a background service failed, and nothing set a more
    ///     specific code.
    /// </summary>
    public const int BackgroundServiceFailed = 1;

    public static int Resolve(int environmentExitCode, bool selfInitiated, IEnumerable<IHostedService> hostedServices)
    {
        if (environmentExitCode != 0)
            return environmentExitCode;

        if (selfInitiated && hostedServices.OfType<BackgroundService>().Any(service => service.ExecuteTask is { IsFaulted: true }))
            return BackgroundServiceFailed;

        return 0;
    }
}
