namespace Invex.Extensions.Hosting.WindowsServices;

/// <summary>
///     Specifies when the Service Control Manager starts a Windows service.
/// </summary>
[PublicAPI]
public enum ServiceStartType
{
    /// <summary>
    ///     The service starts automatically when Windows starts.
    /// </summary>
    Automatic,

    /// <summary>
    ///     The service starts automatically shortly after the other automatic services, which shortens boot time.
    /// </summary>
    AutomaticDelayed,

    /// <summary>
    ///     The service starts only when a user or another program starts it.
    /// </summary>
    Manual,

    /// <summary>
    ///     The service cannot be started until its start type is changed.
    /// </summary>
    Disabled,
}
