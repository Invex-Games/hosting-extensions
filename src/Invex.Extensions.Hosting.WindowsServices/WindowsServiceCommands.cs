using System.Globalization;
using System.Reflection;
using Invex.Extensions.Hosting.WindowsServices.Native;

namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     Handles the <c>service</c> commands that install and control the app as a Windows service, replacing
///     <c>nssm install</c>, <c>nssm remove</c>, <c>nssm start</c>, <c>nssm stop</c> and <c>nssm status</c>.
/// </summary>
/// <remarks>
///     <para>
///         Call <c>TryRun</c> at the start of <c>Main</c>, after
///         <see cref="WindowsServiceHostingExtensions.AddWindowsServiceIntegration(IHostApplicationBuilder, Action{WindowsServiceOptions})" />
///         and before building the host. When the first argument is <c>service</c>, it runs the command, writes the
///         outcome to the console and returns <see langword="true" /> with the exit code; the app should then exit.
///         Otherwise it returns <see langword="false" /> and the app carries on.
///     </para>
///     <para>Commands (run <c>myapp service help</c> for the full list of options):</para>
///     <list type="table">
///         <listheader>
///             <term>Command</term>
///             <description>What it does</description>
///         </listheader>
///         <item>
///             <term><c>service install [options] [-- arguments]</c></term>
///             <description>
///                 Installs this program as a service, using <see cref="WindowsServiceOptions" /> with any
///                 command-line overrides. Arguments after <c>--</c> are passed to the program when the service starts.
///             </description>
///         </item>
///         <item>
///             <term><c>service uninstall</c></term>
///             <description>Stops the service if it is running, then deletes it.</description>
///         </item>
///         <item>
///             <term><c>service start</c> / <c>service stop</c></term>
///             <description>Starts or stops the service and waits for it.</description>
///         </item>
///         <item>
///             <term><c>service status</c></term>
///             <description>Prints whether the service is installed and its state.</description>
///         </item>
///     </list>
///     <para>
///         Every command takes <c>--name</c> to act on a service installed under a different name. The exit code is 0 on
///         success, 1 when the command failed and 2 for invalid usage. <c>install</c> and <c>uninstall</c> need an
///         elevated prompt.
///     </para>
/// </remarks>
/// <example>
///     <code>
///         myapp service install --account LocalSystem --start delayed
///         myapp service install --name InvexWorker2 --display-name "Invex Worker 2" -- --queue secondary
///         myapp service start
///         myapp service status
///         myapp service uninstall
///     </code>
/// </example>
[PublicAPI]
public static class WindowsServiceCommands
{
    /// <summary>
    ///     The first argument that marks a service command: <c>service</c>.
    /// </summary>
    public const string CommandName = "service";

    private const int Success = 0;
    private const int Failure = 1;
    private const int UsageError = 2;

    /// <summary>
    ///     Whether the arguments are a service command, that is, whether the first one is <c>service</c>
    ///     (case-insensitive).
    /// </summary>
    /// <param name="args">The program's command-line arguments.</param>
    /// <returns><see langword="true" /> if <c>TryRun</c> would handle these arguments.</returns>
    public static bool IsServiceCommand(IReadOnlyList<string>? args) =>
        args is { Count: > 0 } && string.Equals(args[0], CommandName, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    ///     Runs a service command using the options given to
    ///     <see cref="WindowsServiceHostingExtensions.AddWindowsServiceIntegration(IHostApplicationBuilder, Action{WindowsServiceOptions})" />.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <param name="args">The program's command-line arguments.</param>
    /// <param name="exitCode">The command's exit code, or 0 when the arguments are not a service command.</param>
    /// <returns><see langword="true" /> if the arguments were a service command and it ran; the app should exit.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder" /> or <paramref name="args" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    ///     <see cref="WindowsServiceHostingExtensions.AddWindowsServiceIntegration(IHostApplicationBuilder, Action{WindowsServiceOptions})" />
    ///     was not called on <paramref name="builder" />, and <paramref name="args" /> is a service command.
    /// </exception>
    public static bool TryRun(IHostApplicationBuilder builder, string[] args, out int exitCode)
    {
        if (builder is null)
            throw new ArgumentNullException(nameof(builder));

        if (args is null)
            throw new ArgumentNullException(nameof(args));

        // Other arguments are left to the app, whether or not the integration was added.
        if (!IsServiceCommand(args))
        {
            exitCode = Success;

            return false;
        }

        return TryRun(GetOptions(builder.Properties, nameof(WindowsServiceHostingExtensions.AddWindowsServiceIntegration)),
            args,
            out exitCode);
    }

    /// <summary>
    ///     Runs a service command using the options given to
    ///     <see cref="WindowsServiceHostingExtensions.UseWindowsServiceIntegration(IHostBuilder, Action{WindowsServiceOptions})" />.
    /// </summary>
    /// <param name="hostBuilder">The host builder.</param>
    /// <param name="args">The program's command-line arguments.</param>
    /// <param name="exitCode">The command's exit code, or 0 when the arguments are not a service command.</param>
    /// <returns><see langword="true" /> if the arguments were a service command and it ran; the app should exit.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="hostBuilder" /> or <paramref name="args" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    ///     <see cref="WindowsServiceHostingExtensions.UseWindowsServiceIntegration(IHostBuilder, Action{WindowsServiceOptions})" />
    ///     was not called on <paramref name="hostBuilder" />, and <paramref name="args" /> is a service command.
    /// </exception>
    public static bool TryRun(IHostBuilder hostBuilder, string[] args, out int exitCode)
    {
        if (hostBuilder is null)
            throw new ArgumentNullException(nameof(hostBuilder));

        if (args is null)
            throw new ArgumentNullException(nameof(args));

        // Other arguments are left to the app, whether or not the integration was added.
        if (!IsServiceCommand(args))
        {
            exitCode = Success;

            return false;
        }

        return TryRun(GetOptions(hostBuilder.Properties, nameof(WindowsServiceHostingExtensions.UseWindowsServiceIntegration)),
            args,
            out exitCode);
    }

    /// <summary>
    ///     Runs a service command using the given options, for apps that don't use the host builder extensions.
    /// </summary>
    /// <param name="options">
    ///     The service's settings; command-line options override them without changing this object. When
    ///     <see cref="WindowsServiceOptions.EventLogSourceName" /> is not set, the entry assembly's name is registered.
    /// </param>
    /// <param name="args">The program's command-line arguments.</param>
    /// <param name="exitCode">The command's exit code, or 0 when the arguments are not a service command.</param>
    /// <returns><see langword="true" /> if the arguments were a service command and it ran; the app should exit.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="options" /> or <paramref name="args" /> is <see langword="null" />.</exception>
    public static bool TryRun(WindowsServiceOptions options, string[] args, out int exitCode)
    {
        if (options is null)
            throw new ArgumentNullException(nameof(options));

        if (args is null)
            throw new ArgumentNullException(nameof(args));

        exitCode = Success;

        if (!IsServiceCommand(args))
            return false;

        if (!ServiceValidation.IsWindows)
        {
            Console.Error.WriteLine("error: Windows services are only supported on Windows.");
            exitCode = Failure;

            return true;
        }

#if NET
        // IsWindows above is only true on Windows; the analyzer can't see through the property.
        if (!OperatingSystem.IsWindows())
            return true;
#endif

        // Register the event log source the app will log under, as WindowsServiceInstaller.Install(options) does.
        exitCode = Run(WindowsServiceInstaller.WithDefaultEventLogSource(options, Assembly.GetEntryAssembly()?.GetName().Name),
            args,
            Win32WindowsServiceManager.Instance,
            ServiceCommandLine.CurrentProgram,
            Console.Out,
            Console.Error);

        return true;
    }

    private static WindowsServiceOptions GetOptions(IDictionary<object, object> properties, string methodName) =>
        properties.TryGetValue(WindowsServiceHostingExtensions.OptionsKey, out var value) && value is WindowsServiceOptions options
            ? options
            : throw new InvalidOperationException($"Call {methodName} before running service commands.");

    /// <summary>
    ///     Runs a service command (<paramref name="args" /> starts with <c>service</c>) and returns its exit code.
    /// </summary>
    internal static int Run(
        WindowsServiceOptions configured,
        IReadOnlyList<string> args,
        IWindowsServiceManager manager,
        Func<IReadOnlyList<string>> currentProgram,
        TextWriter output,
        TextWriter error)
    {
        var verb = args.Count > 1
            ? args[1].ToLowerInvariant()
            : "help";

        if (verb is "help" or "-h" or "--help" or "-?" or "/?")
        {
            output.Write(Usage);

            return Success;
        }

        if (verb is not ("install" or "uninstall" or "start" or "stop" or "status"))
        {
            error.WriteLine($"error: unknown service command '{args[1]}'.");
            error.WriteLine("Run with 'service help' for usage.");

            return UsageError;
        }

        ParsedArguments parsed;

        try
        {
            parsed = ParsedArguments.Parse(args.Skip(2).ToList(), verb is "install");
        }
        catch (FormatException ex)
        {
            error.WriteLine($"error: {ex.Message}");
            error.WriteLine("Run with 'service help' for usage.");

            return UsageError;
        }

        WindowsServiceOptions options;

        try
        {
            options = parsed.Apply(configured);

            if (verb is "install")
                ServiceValidation.ValidateForInstall(options);
            else
                ServiceValidation.ValidateControlName(options.ServiceName, "--name");
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            error.WriteLine($"error: {ex.Message}");

            return UsageError;
        }

        var name = options.ServiceName!;
        var timeout = parsed.Timeout ?? ServiceValidation.DefaultTimeout;

        try
        {
            switch (verb)
            {
                case "install":
                    var binaryPath = ServiceCommandLine.Build(currentProgram(), options.Arguments);
                    manager.Install(options, binaryPath);
                    output.WriteLine($"Installed service '{name}' to run {binaryPath} as {options.Account}.");
                    output.WriteLine($"Start it with: service start{NameSuffix(configured, name)}");

                    return Success;

                case "uninstall":
                    manager.Uninstall(name, timeout);
                    output.WriteLine($"Uninstalled service '{name}'.");

                    return Success;

                case "start":
                    manager.Start(name, timeout);
                    output.WriteLine($"Service '{name}' is running.");

                    return Success;

                case "stop":
                    manager.Stop(name, timeout);
                    output.WriteLine($"Service '{name}' is stopped.");

                    return Success;

                case "status":
                    var status = manager.GetStatus(name);

                    output.WriteLine(status is null
                        ? $"Service '{name}' is not installed."
                        : $"Service '{name}' is {status}.");

                    return Success;

                default:
                    throw new InvalidOperationException($"Unhandled service command '{verb}'.");
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException
                                       or UnauthorizedAccessException
                                       or Win32Exception
                                       or System.ServiceProcess.TimeoutException
                                       or System.Security.SecurityException
                                       or ArgumentException)
        {
            error.WriteLine($"error: {ex.Message}");

            return Failure;
        }
    }

    private static string NameSuffix(WindowsServiceOptions configured, string name) =>
        string.Equals(configured.ServiceName, name, StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : $" --name {ServiceCommandLine.Quote(name)}";

    internal const string Usage = """
                                  Usage: <program> service <command> [options]

                                  Commands:
                                    install     Install this program as a Windows service (needs an elevated prompt)
                                    uninstall   Stop the service if it is running, then delete it (needs an elevated prompt)
                                    start       Start the service and wait until it is running
                                    stop        Stop the service and wait until it has stopped
                                    status      Show whether the service is installed and its state
                                    help        Show this help

                                  Options for every command:
                                    --name <name>              The service's key name (default: the configured name)
                                    --timeout <seconds>        How long to wait for start or stop (default: 30)

                                  Options for install:
                                    --display-name <text>      The name shown in the Services console
                                    --description <text>       The description shown in the Services console
                                    --start <type>             automatic, delayed, manual or disabled
                                    --account <account>        LocalService, NetworkService, LocalSystem or DOMAIN\user
                                    --password <password>      The password for a user account
                                    --depends-on <name>        A service that must start first (repeatable)
                                    --recovery <delays>        Restart delays in seconds, such as 60,60; or none or default
                                    --recovery-reset <seconds> Seconds without failures before the failure count resets
                                    --keep-restarting          Repeat the last restart delay for every later failure
                                    -- <arguments>             Arguments passed to the program when the service starts

                                  """;

    /// <summary>
    ///     The options given after the command.
    /// </summary>
    private sealed class ParsedArguments
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _dependencies = [];
        private readonly List<string> _extraArguments = [];
        private bool _keepRestarting;
        private bool _hasExtraArguments;

        public TimeSpan? Timeout { get; private set; }

        private static readonly string[] CommonOptions = ["name", "timeout"];

        private static readonly string[] InstallOptions =
        [
            "display-name", "description", "start", "account", "password", "recovery", "recovery-reset",
        ];

        public static ParsedArguments Parse(IReadOnlyList<string> args, bool install)
        {
            var parsed = new ParsedArguments();

            for (var i = 0; i < args.Count; i++)
            {
                var arg = args[i];

                if (arg == "--")
                {
                    if (!install)
                        throw new FormatException("Only 'install' takes arguments after '--'.");

                    parsed._hasExtraArguments = true;
                    parsed._extraArguments.AddRange(args.Skip(i + 1));

                    break;
                }

                if (!arg.StartsWith("--", StringComparison.Ordinal))
                    throw new FormatException($"Unexpected argument '{arg}'.");

                var key = arg.Substring(2);
                string? inlineValue = null;
                var equals = key.IndexOf('=');

                if (equals >= 0)
                {
                    inlineValue = key.Substring(equals + 1);
                    key = key.Substring(0, equals);
                }

                key = key.ToLowerInvariant();

                if (install && key == "keep-restarting")
                {
                    if (inlineValue is not null)
                        throw new FormatException("'--keep-restarting' does not take a value.");

                    parsed._keepRestarting = true;

                    continue;
                }

                var known = CommonOptions.Contains(key) || (install && (InstallOptions.Contains(key) || key == "depends-on"));

                if (!known)
                    throw new FormatException($"Unknown option '--{key}'.");

                var value = inlineValue ?? (i + 1 < args.Count
                    ? args[++i]
                    : throw new FormatException($"'--{key}' needs a value."));

                if (key == "depends-on")
                    parsed._dependencies.Add(value);
                else if (!parsed._values.ContainsKey(key))
                    parsed._values[key] = value;
                else
                    throw new FormatException($"'--{key}' was given more than once.");
            }

            if (parsed._values.TryGetValue("timeout", out var timeout))
                parsed.Timeout = TimeSpan.FromSeconds(ParseSeconds(timeout, "--timeout"));

            return parsed;
        }

        public WindowsServiceOptions Apply(WindowsServiceOptions configured)
        {
            var options = configured.Clone();

            if (_values.TryGetValue("name", out var name))
                options.ServiceName = name;

            if (_values.TryGetValue("display-name", out var displayName))
                options.DisplayName = displayName;

            if (_values.TryGetValue("description", out var description))
                options.Description = description;

            if (_values.TryGetValue("start", out var start))
                options.StartType = ParseStartType(start);

            _values.TryGetValue("password", out var password);

            if (_values.TryGetValue("account", out var account))
                options.Account = ServiceAccount.Parse(account, password);
            else if (password is not null)
                options.Account = IsBuiltIn(options.Account)
                    ? throw new FormatException("'--password' needs '--account' or a configured user account.")
                    : ServiceAccount.User(options.Account.Name!, password);

            options.Recovery = ApplyRecovery(options.Recovery);

            foreach (var dependency in _dependencies)
                options.Dependencies.Add(dependency);

            if (_hasExtraArguments)
            {
                // Arguments after "--" replace the configured ones, so the command line says exactly what runs.
                options.Arguments.Clear();

                foreach (var argument in _extraArguments)
                    options.Arguments.Add(argument);
            }

            return options;
        }

        private ServiceRecovery ApplyRecovery(ServiceRecovery configured)
        {
            if (!_values.ContainsKey("recovery") && !_values.ContainsKey("recovery-reset") && !_keepRestarting)
                return configured;

            var delays = configured.RestartDelays;
            var reset = configured.ResetPeriod;
            var keepRestarting = configured.KeepRestarting;

            if (_values.TryGetValue("recovery", out var recovery))
            {
                switch (recovery.Trim().ToLowerInvariant())
                {
                    case "none":
                        delays = ServiceRecovery.None.RestartDelays;
                        keepRestarting = false;

                        break;
                    case "default":
                        delays = ServiceRecovery.Default.RestartDelays;
                        reset = ServiceRecovery.Default.ResetPeriod;
                        keepRestarting = ServiceRecovery.Default.KeepRestarting;

                        break;
                    default:
                        delays = recovery
                            .Split(',')
                            .Select(delay => TimeSpan.FromSeconds(ParseSeconds(delay, "--recovery")))
                            .ToArray();

                        break;
                }
            }

            if (_values.TryGetValue("recovery-reset", out var resetValue))
                reset = TimeSpan.FromSeconds(ParseSeconds(resetValue, "--recovery-reset"));

            if (_keepRestarting)
                keepRestarting = true;

            return new(delays, reset, keepRestarting);
        }

        private static bool IsBuiltIn(ServiceAccount account) =>
            account == ServiceAccount.LocalService
            || account == ServiceAccount.NetworkService
            || account == ServiceAccount.LocalSystem
            || account.Name is null;

        private static ServiceStartType ParseStartType(string value) =>
            value.Trim().ToLowerInvariant() switch
            {
                "automatic" or "auto" => ServiceStartType.Automatic,
                "delayed" or "automaticdelayed" or "delayed-auto" => ServiceStartType.AutomaticDelayed,
                "manual" or "demand" => ServiceStartType.Manual,
                "disabled" => ServiceStartType.Disabled,
                _ => throw new FormatException(
                    $"'{value}' is not a start type. Use automatic, delayed, manual or disabled."),
            };

        private static double ParseSeconds(string value, string option) =>
            double.TryParse(value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            && seconds >= 0
            && seconds <= int.MaxValue
                ? seconds
                : throw new FormatException($"'{value}' is not a number of seconds for '{option}'.");
    }
}
