namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     Describes a Windows service: its name, how it starts, the account it runs as and how it recovers from failures.
/// </summary>
/// <remarks>
///     <para>
///         Configure these once with
///         <see cref="WindowsServiceHostingExtensions.AddWindowsServiceIntegration(IHostApplicationBuilder, Action{WindowsServiceOptions})" />.
///         The <c>service install</c> command (see <see cref="WindowsServiceCommands" />) uses them as its defaults, and
///         command-line options override them for a single install.
///     </para>
///     <para>
///         Only <see cref="ServiceName" /> and <see cref="EventLogSourceName" /> matter while the service runs; the
///         rest are applied when the service is installed. A service that runs in its own process does not need its
///         name to match the installed name, so one program can be installed several times under different names.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class WindowsServiceOptions
{
    /// <summary>
    ///     The service's key name, used by <c>sc.exe</c>, <c>net start</c> and the install commands. Defaults to the
    ///     host's application name (normally the entry assembly's name). At most 80 characters, without <c>/</c> or
    ///     <c>\</c>.
    /// </summary>
    public string? ServiceName { get; set; }

    /// <summary>
    ///     The name shown in the Services console. Defaults to <see cref="ServiceName" />.
    /// </summary>
    public string? DisplayName { get; set; }

    /// <summary>
    ///     The description shown in the Services console, or <see langword="null" /> for none.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///     When the service starts. Defaults to <see cref="ServiceStartType.Automatic" />.
    /// </summary>
    public ServiceStartType StartType { get; set; } = ServiceStartType.Automatic;

    /// <summary>
    ///     The account the service runs as. Defaults to <see cref="ServiceAccount.LocalService" />.
    /// </summary>
    public ServiceAccount Account { get; set; } = ServiceAccount.LocalService;

    /// <summary>
    ///     What to do when the service fails. Defaults to <see cref="ServiceRecovery.Default" />.
    /// </summary>
    public ServiceRecovery Recovery { get; set; } = ServiceRecovery.Default;

    /// <summary>
    ///     The key names of services that must be running before this service starts. Empty by default.
    /// </summary>
    public IList<string> Dependencies { get; } = new List<string>();

    /// <summary>
    ///     Extra command-line arguments the Service Control Manager passes to the program when it starts the service.
    ///     Empty by default.
    /// </summary>
    public IList<string> Arguments { get; } = new List<string>();

    /// <summary>
    ///     The Windows Event Log source the service logs under. Defaults to the host's application name, which is
    ///     what <c>UseWindowsService</c> uses. The install command registers the source, because creating it needs
    ///     administrator rights the service account usually lacks.
    /// </summary>
    public string? EventLogSourceName { get; set; }

    /// <summary>
    ///     Copies every setting into a new instance, so command-line overrides do not change the configured options.
    /// </summary>
    internal WindowsServiceOptions Clone()
    {
        var clone = new WindowsServiceOptions
        {
            ServiceName = ServiceName,
            DisplayName = DisplayName,
            Description = Description,
            StartType = StartType,
            Account = Account,
            Recovery = Recovery,
            EventLogSourceName = EventLogSourceName,
        };

        foreach (var dependency in Dependencies)
            clone.Dependencies.Add(dependency);

        foreach (var argument in Arguments)
            clone.Arguments.Add(argument);

        return clone;
    }

    /// <summary>
    ///     Fills unset names from the application name.
    /// </summary>
    internal void ApplyDefaults(string? applicationName)
    {
        if (string.IsNullOrWhiteSpace(ServiceName))
            ServiceName = applicationName;

        if (string.IsNullOrWhiteSpace(EventLogSourceName))
            EventLogSourceName = applicationName;
    }
}
