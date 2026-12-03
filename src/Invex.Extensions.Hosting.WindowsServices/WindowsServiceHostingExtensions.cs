using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.EventLog;

namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     Lets a Generic Host app run as a Windows service, with the working directory, exit codes and event log set up
///     the way nssm users expect.
/// </summary>
/// <remarks>
///     <para>
///         These methods call Microsoft's <c>AddWindowsService</c> / <c>UseWindowsService</c>, which do nothing unless
///         the process was started by the Service Control Manager, so the same program still runs normally from a
///         console. When it does run as a service they also:
///     </para>
///     <list type="bullet">
///         <item>
///             set <see cref="Environment.CurrentDirectory" /> to the program's folder
///             (<see cref="AppContext.BaseDirectory" />) instead of <c>C:\Windows\System32</c>, so relative paths
///             work as they did with nssm's AppDirectory;
///         </item>
///         <item>
///             report a non-zero exit code to Windows when the app stops itself with
///             <see cref="IHostControl.StopApplication(int)" /> or because a <see cref="BackgroundService" /> failed,
///             so the service's recovery options (see <see cref="ServiceRecovery" />) restart it.
///         </item>
///     </list>
///     <para>
///         They always register <see cref="IHostControl" /> (unless it is already registered), set the event log
///         source to <see cref="WindowsServiceOptions.EventLogSourceName" />, and store the options for
///         <see cref="WindowsServiceCommands" />.
///     </para>
/// </remarks>
/// <example>
///     <code>
///         var builder = Host.CreateApplicationBuilder(args);
///
///         builder.AddWindowsServiceIntegration(options =&gt;
///         {
///             options.ServiceName = "InvexWorker";
///             options.DisplayName = "Invex Worker";
///             options.Description = "Processes the work queue.";
///         });
///
///         // Handles "service install", "service uninstall" and the other service commands, then exits.
///         if (WindowsServiceCommands.TryRun(builder, args, out var exitCode))
///             return exitCode;
///
///         builder.Services.AddHostedService&lt;Worker&gt;();
///         var host = builder.Build();
///
///         try
///         {
///             await host.RunAsync();
///         }
///         catch (Exception)
///         {
///             // The 11.0 hosting packages rethrow the failure that stopped the app, after logging it.
///             return Environment.ExitCode != 0 ? Environment.ExitCode : 1;
///         }
///
///         return Environment.ExitCode;
///     </code>
/// </example>
[PublicAPI]
public static class WindowsServiceHostingExtensions
{
    internal static readonly object OptionsKey = typeof(WindowsServiceOptions);

    /// <summary>
    ///     Adds Windows service support to a host built with <c>Host.CreateApplicationBuilder</c> or a similar builder.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <param name="configure">Configures the service, or <see langword="null" /> to use the defaults.</param>
    /// <returns><paramref name="builder" />, so further calls can be chained.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     The configured <see cref="WindowsServiceOptions.ServiceName" /> is longer than 80 characters or contains
    ///     <c>/</c> or <c>\</c>.
    /// </exception>
    /// <remarks>
    ///     Unset names default to <see cref="IHostEnvironment.ApplicationName" />. Call this once; a second call
    ///     replaces the options the service commands use.
    /// </remarks>
    public static IHostApplicationBuilder AddWindowsServiceIntegration(
        this IHostApplicationBuilder builder,
        Action<WindowsServiceOptions>? configure = null)
    {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));

        var options = CreateOptions(configure, builder.Environment.ApplicationName);
        builder.Properties[OptionsKey] = options;

        builder.Services.AddWindowsService(lifetimeOptions => lifetimeOptions.ServiceName = options.ServiceName!);
        AddServices(builder.Services, options);

        return builder;
    }

    /// <summary>
    ///     Adds Windows service support to a host built with <c>Host.CreateDefaultBuilder</c> or another
    ///     <see cref="IHostBuilder" />.
    /// </summary>
    /// <param name="hostBuilder">The host builder.</param>
    /// <param name="configure">Configures the service, or <see langword="null" /> to use the defaults.</param>
    /// <returns><paramref name="hostBuilder" />, so further calls can be chained.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="hostBuilder" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    ///     The configured <see cref="WindowsServiceOptions.ServiceName" /> is longer than 80 characters or contains
    ///     <c>/</c> or <c>\</c>.
    /// </exception>
    /// <remarks>
    ///     Unset names default to the entry assembly's name, which is the host's default application name. Call this
    ///     once; a second call replaces the options the service commands use.
    /// </remarks>
    public static IHostBuilder UseWindowsServiceIntegration(
        this IHostBuilder hostBuilder,
        Action<WindowsServiceOptions>? configure = null)
    {
        if (hostBuilder is null)
            throw new ArgumentNullException(nameof(hostBuilder));

        var options = CreateOptions(configure, Assembly.GetEntryAssembly()?.GetName().Name);
        hostBuilder.Properties[OptionsKey] = options;

        hostBuilder
            .UseWindowsService(lifetimeOptions => lifetimeOptions.ServiceName = options.ServiceName!)
            .ConfigureServices(services => AddServices(services, options));

        return hostBuilder;
    }

    private static WindowsServiceOptions CreateOptions(Action<WindowsServiceOptions>? configure, string? applicationName)
    {
        var options = new WindowsServiceOptions();
        configure?.Invoke(options);
        options.ApplyDefaults(applicationName);

        // Fail on every run, not only when Windows starts the service and ServiceBase rejects the name.
        if (!string.IsNullOrWhiteSpace(options.ServiceName))
            ServiceValidation.ValidateServiceName(options.ServiceName, nameof(configure));

        return options;
    }

    private static void AddServices(IServiceCollection services, WindowsServiceOptions options)
    {
        if (!services.Any(descriptor => descriptor.ServiceType == typeof(IHostControl)))
            services.AddHostControl();

        // The event log provider is only added on Windows.
#if NET
        if (OperatingSystem.IsWindows() && !string.IsNullOrWhiteSpace(options.EventLogSourceName))
#else
        if (!string.IsNullOrWhiteSpace(options.EventLogSourceName))
#endif
            ConfigureEventLogSource(services, options.EventLogSourceName!);

        if (!IsWindowsService())
            return;

        Environment.CurrentDirectory = AppContext.BaseDirectory;

#if NET
        // IsWindowsService() is only true on Windows.
        if (OperatingSystem.IsWindows())
#endif
        {
            services.RemoveAll<IHostLifetime>();
            services.AddSingleton<IHostLifetime, ExitCodeWindowsServiceLifetime>();
        }
    }

#if NET
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
#endif
    private static void ConfigureEventLogSource(IServiceCollection services, string sourceName) =>
        services.Configure<EventLogSettings>(settings => settings.SourceName = sourceName);

    /// <summary>
    ///     Whether the process was started by the Service Control Manager. Overridable for tests.
    /// </summary>
    internal static Func<bool> IsWindowsService { get; set; } = WindowsServiceHelpers.IsWindowsService;
}
