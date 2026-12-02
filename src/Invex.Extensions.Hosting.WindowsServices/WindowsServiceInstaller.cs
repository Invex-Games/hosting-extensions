using System.Reflection;
using Invex.Extensions.Hosting.WindowsServices.Native;

namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     Installs, uninstalls, starts, stops and queries Windows services, replacing <c>nssm install</c>,
///     <c>nssm remove</c> and friends.
/// </summary>
/// <remarks>
///     <para>
///         The <c>service</c> commands in <see cref="WindowsServiceCommands" /> use this class. Call it directly from
///         setup tools and tests.
///     </para>
///     <para>
///         Installing and uninstalling need administrator rights; without them these methods throw
///         <see cref="UnauthorizedAccessException" />. Every method throws <see cref="PlatformNotSupportedException" />
///         on operating systems other than Windows.
///     </para>
/// </remarks>
[PublicAPI]
#if NET
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
public static class WindowsServiceInstaller
{
    /// <summary>
    ///     The timeout the <c>service</c> commands use when waiting for a service to start or stop: 30 seconds.
    /// </summary>
    public static TimeSpan DefaultTimeout => ServiceValidation.DefaultTimeout;

    /// <summary>
    ///     Installs the current program as a Windows service.
    /// </summary>
    /// <param name="options">
    ///     The service to install. <see cref="WindowsServiceOptions.ServiceName" /> is required; the other settings
    ///     use their defaults when not set.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The service name or display name is missing or invalid.</exception>
    /// <exception cref="InvalidOperationException">A service with the same name is already installed.</exception>
    /// <exception cref="UnauthorizedAccessException">The caller is not running with administrator rights.</exception>
    /// <exception cref="Win32Exception">The Service Control Manager rejected the service.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system is not Windows.</exception>
    /// <remarks>
    ///     <para>
    ///         The service runs the program that is running now: its executable, or <c>dotnet</c> and the entry assembly
    ///         when started with <c>dotnet app.dll</c>, followed by <see cref="WindowsServiceOptions.Arguments" />.
    ///     </para>
    ///     <para>
    ///         Besides creating the service, this sets its description, delayed start and recovery options, and
    ///         registers <see cref="WindowsServiceOptions.EventLogSourceName" /> as an Application event log source if
    ///         it does not exist. If configuring the new service fails, the service is deleted again.
    ///     </para>
    ///     <para>
    ///         When <see cref="WindowsServiceOptions.EventLogSourceName" /> is not set, the entry assembly's name is
    ///         registered, matching the host's default application name that the integration logs under.
    ///     </para>
    /// </remarks>
    public static void Install(WindowsServiceOptions options)
    {
        if (options is null)
            throw new ArgumentNullException(nameof(options));

        Install(WithDefaultEventLogSource(options, Assembly.GetEntryAssembly()?.GetName().Name),
            ServiceCommandLine.CurrentProgram());
    }

    /// <summary>
    ///     A copy of <paramref name="options" /> with <paramref name="applicationName" /> as the event log source when
    ///     none is set, so that the service's account doesn't need rights to create the source when it first logs.
    /// </summary>
    internal static WindowsServiceOptions WithDefaultEventLogSource(WindowsServiceOptions options, string? applicationName)
    {
        if (!string.IsNullOrWhiteSpace(options.EventLogSourceName) || string.IsNullOrWhiteSpace(applicationName))
            return options;

        var copy = options.Clone();
        copy.EventLogSourceName = applicationName;

        return copy;
    }

    /// <summary>
    ///     Installs a program as a Windows service.
    /// </summary>
    /// <param name="options">
    ///     The service to install. <see cref="WindowsServiceOptions.ServiceName" /> is required; the other settings
    ///     use their defaults when not set.
    /// </param>
    /// <param name="executablePath">The full path of the program the service runs.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="options" /> or <paramref name="executablePath" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     The service name or display name is missing or invalid, or <paramref name="executablePath" /> is empty.
    /// </exception>
    /// <exception cref="InvalidOperationException">A service with the same name is already installed.</exception>
    /// <exception cref="UnauthorizedAccessException">The caller is not running with administrator rights.</exception>
    /// <exception cref="Win32Exception">The Service Control Manager rejected the service.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system is not Windows.</exception>
    /// <remarks>
    ///     The program is followed by <see cref="WindowsServiceOptions.Arguments" />. Everything else is as for
    ///     <see cref="Install(WindowsServiceOptions)" />.
    /// </remarks>
    public static void Install(WindowsServiceOptions options, string executablePath)
    {
        if (executablePath is null)
            throw new ArgumentNullException(nameof(executablePath));

        if (executablePath.Length is 0)
            throw new ArgumentException("An executable path is required.", nameof(executablePath));

        Install(options, [executablePath]);
    }

    /// <summary>
    ///     Stops a Windows service if it is running, then deletes it.
    /// </summary>
    /// <param name="serviceName">The service's key name or display name.</param>
    /// <param name="timeout">How long to wait for the service to stop; <see langword="null" /> for <see cref="DefaultTimeout" />.</param>
    /// <exception cref="ArgumentException"><paramref name="serviceName" /> is missing or invalid.</exception>
    /// <exception cref="InvalidOperationException">No service with that name is installed.</exception>
    /// <exception cref="System.ServiceProcess.TimeoutException">The service did not stop within the timeout.</exception>
    /// <exception cref="UnauthorizedAccessException">The caller is not running with administrator rights.</exception>
    /// <exception cref="Win32Exception">The Service Control Manager could not delete the service.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system is not Windows.</exception>
    /// <remarks>
    ///     Windows removes the service once every open handle to it is closed, so it can stay listed (for example in an
    ///     open Services console) for a moment. The event log source is left registered, since other installs of the
    ///     same program may share it.
    /// </remarks>
    public static void Uninstall(string serviceName, TimeSpan? timeout = null)
    {
        ServiceValidation.ValidateControlName(serviceName, nameof(serviceName));
        Manager.Uninstall(serviceName, timeout ?? DefaultTimeout);
    }

    /// <summary>
    ///     Starts a Windows service and waits until it is running. Does nothing if it is already running.
    /// </summary>
    /// <param name="serviceName">The service's key name or display name.</param>
    /// <param name="timeout">How long to wait; <see langword="null" /> for <see cref="DefaultTimeout" />.</param>
    /// <exception cref="ArgumentException"><paramref name="serviceName" /> is missing or invalid.</exception>
    /// <exception cref="InvalidOperationException">
    ///     No service with that name is installed, the service could not be started, or it stopped while starting.
    /// </exception>
    /// <exception cref="System.ServiceProcess.TimeoutException">The service did not start within the timeout.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system is not Windows.</exception>
    public static void Start(string serviceName, TimeSpan? timeout = null)
    {
        ServiceValidation.ValidateControlName(serviceName, nameof(serviceName));
        Manager.Start(serviceName, timeout ?? DefaultTimeout);
    }

    /// <summary>
    ///     Stops a Windows service and waits until it has stopped. Does nothing if it is already stopped.
    /// </summary>
    /// <param name="serviceName">The service's key name or display name.</param>
    /// <param name="timeout">How long to wait; <see langword="null" /> for <see cref="DefaultTimeout" />.</param>
    /// <exception cref="ArgumentException"><paramref name="serviceName" /> is missing or invalid.</exception>
    /// <exception cref="InvalidOperationException">
    ///     No service with that name is installed, or the service could not be stopped.
    /// </exception>
    /// <exception cref="System.ServiceProcess.TimeoutException">The service did not stop within the timeout.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system is not Windows.</exception>
    public static void Stop(string serviceName, TimeSpan? timeout = null)
    {
        ServiceValidation.ValidateControlName(serviceName, nameof(serviceName));
        Manager.Stop(serviceName, timeout ?? DefaultTimeout);
    }

    /// <summary>
    ///     Gets a Windows service's current state.
    /// </summary>
    /// <param name="serviceName">The service's key name or display name.</param>
    /// <returns>The service's state, or <see langword="null" /> if no service with that name is installed.</returns>
    /// <exception cref="ArgumentException"><paramref name="serviceName" /> is missing or invalid.</exception>
    /// <exception cref="PlatformNotSupportedException">The operating system is not Windows.</exception>
    public static ServiceControllerStatus? GetStatus(string serviceName)
    {
        ServiceValidation.ValidateControlName(serviceName, nameof(serviceName));

        return Manager.GetStatus(serviceName);
    }

    private static IWindowsServiceManager Manager
    {
        get
        {
            ServiceValidation.EnsureWindows();

            return Win32WindowsServiceManager.Instance;
        }
    }

    private static void Install(WindowsServiceOptions options, IReadOnlyList<string> program)
    {
        if (options is null)
            throw new ArgumentNullException(nameof(options));

        ServiceValidation.ValidateForInstall(options);
        Manager.Install(options, ServiceCommandLine.Build(program, options.Arguments));
    }
}
