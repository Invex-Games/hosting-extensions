namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     Platform checks and validation shared by the installer and the commands, usable on every platform.
/// </summary>
internal static class ServiceValidation
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(30);

    public const int MaxServiceNameLength = 80;

    internal static void EnsureWindows()
    {
        if (!IsWindows)
            throw new PlatformNotSupportedException("Windows services are only supported on Windows.");
    }

    internal static bool IsWindows =>
#if NET
        OperatingSystem.IsWindows();
#else
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
#endif

    /// <summary>
    ///     Checks the options the Service Control Manager would otherwise reject with a less helpful error.
    /// </summary>
    internal static void ValidateForInstall(WindowsServiceOptions options)
    {
        ValidateServiceName(options.ServiceName, nameof(options));

        if (options.DisplayName is { Length: > 256 })
            throw new ArgumentException("The display name can't be longer than 256 characters.", nameof(options));

        if (options.Account is null)
            throw new ArgumentException("An account is required.", nameof(options));

        if (options.Recovery is null)
            throw new ArgumentException("Recovery options are required.", nameof(options));
    }

    /// <summary>
    ///     Checks a name used to find an installed service, which may be its key name or its (longer) display name.
    /// </summary>
    internal static void ValidateControlName(string? serviceName, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
            throw new ArgumentException("A service name is required.", parameterName);

        if (serviceName!.Length > 256)
            throw new ArgumentException("The service name can't be longer than 256 characters.", parameterName);
    }

    /// <summary>
    ///     Checks a key name for a service that this package installs or runs.
    /// </summary>
    internal static void ValidateServiceName(string? serviceName, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(serviceName))
            throw new ArgumentException("A service name is required.", parameterName);

        // The Service Control Manager allows 256 characters, but ServiceBase (which runs the service) allows 80.
        if (serviceName!.Length > MaxServiceNameLength)
            throw new ArgumentException($"The service name can't be longer than {MaxServiceNameLength} characters.",
                parameterName);

        if (serviceName.IndexOfAny(['/', '\\']) >= 0)
            throw new ArgumentException("The service name can't contain '/' or '\\'.", parameterName);
    }
}
