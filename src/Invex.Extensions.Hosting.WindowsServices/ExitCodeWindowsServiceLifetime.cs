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
///     after a <see cref="BackgroundService" /> ended with an exception (including an
///     <see cref="OperationCanceledException" />) before shutdown began, with the host's default
///     <see cref="BackgroundServiceExceptionBehavior.StopHost" /> behavior.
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
    private readonly HostOptions _hostOptions = hostOptions.Value;
    private volatile bool _backgroundServiceFailed;
    private CancellationTokenRegistration _startedRegistration;
    private CancellationTokenRegistration _stoppingRegistration;

    protected override void OnStart(string[] args)
    {
        // Background services still running when shutdown begins are healthy; any that already ended with an
        // exception are what stopped the host. Cancellation callbacks run newest first, so registering once the app
        // has started puts this check ahead of the ApplicationStopping callbacks the services registered while
        // starting, before any of them can end a task as canceled.
        _startedRegistration = _applicationLifetime.ApplicationStarted.Register(() =>
            _stoppingRegistration = _applicationLifetime.ApplicationStopping.Register(() =>
                _backgroundServiceFailed = ServiceExitCode.BackgroundServiceStoppedHost(_hostOptions,
                    serviceProvider.GetServices<IHostedService>())));

        base.OnStart(args);
    }

    protected override void OnStop()
    {
        // Stopping already requested means the app stopped itself; otherwise Windows asked the service to stop.
        var selfInitiated = _applicationLifetime.ApplicationStopping.IsCancellationRequested;

        // Waits for the host to shut down.
        base.OnStop();

        // ServiceBase reports this once OnStop returns.
        ExitCode = ServiceExitCode.Resolve(Environment.ExitCode, selfInitiated, _backgroundServiceFailed);

        if (ExitCode != 0 && Environment.ExitCode == 0)
            Environment.ExitCode = ExitCode;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _startedRegistration.Dispose();
            _stoppingRegistration.Dispose();
        }

        base.Dispose(disposing);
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

    public static int Resolve(int environmentExitCode, bool selfInitiated, bool backgroundServiceFailed)
    {
        if (environmentExitCode != 0)
            return environmentExitCode;

        return selfInitiated && backgroundServiceFailed
            ? BackgroundServiceFailed
            : 0;
    }

    /// <summary>
    ///     Whether a failed background service is what stopped the host: only possible with
    ///     <see cref="BackgroundServiceExceptionBehavior.StopHost" />. With
    ///     <see cref="BackgroundServiceExceptionBehavior.Ignore" /> the app keeps running after a failure, so a later
    ///     stop is not caused by it.
    /// </summary>
    public static bool BackgroundServiceStoppedHost(HostOptions hostOptions, IEnumerable<IHostedService> hostedServices) =>
        hostOptions.BackgroundServiceExceptionBehavior == BackgroundServiceExceptionBehavior.StopHost
        && AnyBackgroundServiceFailed(hostedServices);

    /// <summary>
    ///     Whether any background service has already ended with an exception. The host treats an
    ///     <see cref="OperationCanceledException" /> before shutdown as a failure too, so canceled tasks count.
    /// </summary>
    /// <remarks>
    ///     The host doesn't expose the instances it started, so this resolves them again. That finds the same instances
    ///     for singleton registrations (what <c>AddHostedService</c> registers), but not for transient ones.
    /// </remarks>
    public static bool AnyBackgroundServiceFailed(IEnumerable<IHostedService> hostedServices) =>
        hostedServices
            .OfType<BackgroundService>()
            .Any(service => service.ExecuteTask is { IsFaulted: true } or { IsCanceled: true });
}
